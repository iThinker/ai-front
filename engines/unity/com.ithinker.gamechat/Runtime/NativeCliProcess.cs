using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameChat.Cli;

namespace IThinker.GameChat
{
    /// <summary>macOS native process transport for Unity backends without managed process APIs.</summary>
    public sealed class NativeCliProcessLauncher : ICliProcessLauncher
    {
        public ICliProcess Start(CliProcessStart start)
        {
            if (start == null) throw new ArgumentNullException(nameof(start));
            Validate(start.Executable); Validate(start.WorkingDirectory);
            var arguments = new List<string> { start.Executable };
            foreach (var argument in start.Arguments) { Validate(argument); arguments.Add(argument); }
            var environment = new List<string>();
            foreach (var entry in start.Environment)
            {
                Validate(entry.Key); Validate(entry.Value);
                if (entry.Key.Length == 0 || entry.Key.Contains("=")) throw new ArgumentException("Invalid environment key.");
                environment.Add(entry.Key + "=" + entry.Value);
            }
            using (var argv = new Utf8Array(arguments))
            using (var env = new Utf8Array(environment))
            {
                int input, output, error;
                int pid = Native.Spawn(start.Executable, argv.Pointer, env.Pointer, start.WorkingDirectory, out input, out output, out error);
                if (pid <= 1) throw new IOException("The native provider process could not start (" + -pid + ").");
                return new NativeProcess(pid, input, output, error);
            }
        }
        private static void Validate(string value)
        {
            if (value == null || value.IndexOf('\0') >= 0) throw new ArgumentException("Process values must not contain NUL characters.");
        }
        private sealed class Utf8Array : IDisposable
        {
            public IntPtr Pointer { get; }
            private readonly List<IntPtr> strings = new List<IntPtr>();
            public Utf8Array(IReadOnlyList<string> values)
            {
                Pointer = Marshal.AllocHGlobal((values.Count + 1) * IntPtr.Size);
                for (int i = 0; i < values.Count; i++)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(values[i] + "\0");
                    var address = Marshal.AllocHGlobal(bytes.Length); strings.Add(address);
                    Marshal.Copy(bytes, 0, address, bytes.Length); Marshal.WriteIntPtr(Pointer, i * IntPtr.Size, address);
                }
                Marshal.WriteIntPtr(Pointer, values.Count * IntPtr.Size, IntPtr.Zero);
            }
            public void Dispose() { foreach (var address in strings) Marshal.FreeHGlobal(address); Marshal.FreeHGlobal(Pointer); }
        }
        private sealed class NativeProcess : ICliProcess
        {
            private readonly int pid;
            private readonly object gate = new object();
            private bool exited, disposed, killed;
            private int exitCode;
            public StreamReader StandardOutput { get; }
            public StreamReader StandardError { get; }
            public StreamWriter StandardInput { get; }
            public NativeProcess(int pid, int input, int output, int error)
            {
                this.pid = pid;
                StandardInput = new StreamWriter(new PipeStream(input, false), new UTF8Encoding(false));
                StandardOutput = new StreamReader(new PipeStream(output, true), Encoding.UTF8);
                StandardError = new StreamReader(new PipeStream(error, true), Encoding.UTF8);
            }
            public bool HasExited
            {
                get
                {
                    lock (gate)
                    {
                        if (exited) return true;
                        if (disposed) throw new ObjectDisposedException(nameof(NativeProcess));
                        int result = Native.Poll(pid, out int code);
                        if (result < 0) throw new IOException("Native process status is unavailable.");
                        if (result == 1) { exited = true; exitCode = code; }
                        return exited;
                    }
                }
            }
            public int ExitCode { get { if (!HasExited) throw new InvalidOperationException("Provider process is still running."); return exitCode; } }
            public async Task WaitForExitAsync(CancellationToken cancellationToken = default)
            {
                while (!HasExited) await Task.Delay(20, cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
            }
            public void Kill() { lock (gate) KillGroup(); }
            private void KillGroup()
            {
                if (disposed || killed) return;
                Native.KillGroup(pid);
                killed = true;
            }
            public void Dispose()
            {
                lock (gate)
                {
                    if (disposed) return;
                    KillGroup();
                    try { StandardInput.Dispose(); } catch (IOException) { }
                    StandardOutput.Dispose(); StandardError.Dispose();
                    for (int attempt = 0; !exited && attempt < 200; attempt++)
                    {
                        int result = Native.Poll(pid, out exitCode);
                        if (result != 0) exited = true;
                        else Thread.Sleep(10);
                    }
                    disposed = true;
                }
            }
        }
        private sealed class PipeStream : Stream
        {
            private int descriptor;
            private readonly bool reading;
            private readonly object gate = new object();
            public PipeStream(int descriptor, bool reading) { this.descriptor = descriptor; this.reading = reading; }
            public override bool CanRead => reading && descriptor >= 0;
            public override bool CanWrite => !reading && descriptor >= 0;
            public override bool CanSeek => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override int Read(byte[] buffer, int offset, int count) => Read(buffer, offset, count, CancellationToken.None);
            private int Read(byte[] buffer, int offset, int count, CancellationToken token)
            {
                Check(buffer, offset, count);
                if (!reading) throw new NotSupportedException();
                if (count == 0) return 0;
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    int result;
                    lock (gate)
                    {
                        if (descriptor < 0) throw new ObjectDisposedException(nameof(PipeStream));
                        result = Native.Read(descriptor, buffer, offset, count);
                    }
                    if (result == -35 || result == -4) continue;
                    if (result < 0) throw new IOException("Provider output pipe failed (" + -result + ").");
                    return result;
                }
            }
            public override void Write(byte[] buffer, int offset, int count) => Write(buffer, offset, count, CancellationToken.None);
            private void Write(byte[] buffer, int offset, int count, CancellationToken token)
            {
                Check(buffer, offset, count);
                if (reading) throw new NotSupportedException();
                while (count > 0)
                {
                    token.ThrowIfCancellationRequested();
                    int result;
                    lock (gate)
                    {
                        if (descriptor < 0) throw new ObjectDisposedException(nameof(PipeStream));
                        result = Native.Write(descriptor, buffer, offset, count);
                    }
                    if (result == -35 || result == -4) continue;
                    if (result <= 0) throw new IOException("Provider input pipe failed (" + -result + ").");
                    offset += result; count -= result;
                }
            }
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Task.Run(() => Read(buffer, offset, count, cancellationToken), cancellationToken);
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => Task.Run(() => Write(buffer, offset, count, cancellationToken), cancellationToken);
            protected override void Dispose(bool disposing) { lock (gate) { if (descriptor >= 0) { Native.Close(descriptor); descriptor = -1; } } base.Dispose(disposing); }
            private static void Check(byte[] buffer, int offset, int count)
            {
                if (buffer == null) throw new ArgumentNullException(nameof(buffer));
                if (offset < 0 || count < 0 || offset > buffer.Length - count) throw new ArgumentOutOfRangeException();
            }
        }
        private static class Native
        {
            private const string Library = "aifront_process";
            [DllImport(Library, EntryPoint = "af_spawn", CallingConvention = CallingConvention.Cdecl)] internal static extern int Spawn([MarshalAs(UnmanagedType.LPUTF8Str)] string executable, IntPtr argv, IntPtr environment, [MarshalAs(UnmanagedType.LPUTF8Str)] string directory, out int input, out int output, out int error);
            [DllImport(Library, EntryPoint = "af_read", CallingConvention = CallingConvention.Cdecl)] internal static extern int Read(int descriptor, [Out] byte[] buffer, int offset, int count);
            [DllImport(Library, EntryPoint = "af_write", CallingConvention = CallingConvention.Cdecl)] internal static extern int Write(int descriptor, [In] byte[] buffer, int offset, int count);
            [DllImport(Library, EntryPoint = "af_close", CallingConvention = CallingConvention.Cdecl)] internal static extern int Close(int descriptor);
            [DllImport(Library, EntryPoint = "af_poll", CallingConvention = CallingConvention.Cdecl)] internal static extern int Poll(int pid, out int exitCode);
            [DllImport(Library, EntryPoint = "af_kill_group", CallingConvention = CallingConvention.Cdecl)] internal static extern int KillGroup(int pid);
        }
    }
}
