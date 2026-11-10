using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace AIFront.Providers.ChatGpt;

public interface IChatGptCredentialStore
{
    ValueTask<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default) => CredentialStoreLease.AcquireAsync(this, cancellationToken);
    Task<string?> ReadAsync(CancellationToken cancellationToken = default);
    Task WriteAsync(string value, CancellationToken cancellationToken = default);
}

public sealed class NativeCredentialStore : IChatGptCredentialStore
{
    readonly string service;
    readonly string windowsPath;
    public NativeCredentialStore(string applicationId = "AI-front")
    {
        if (string.IsNullOrWhiteSpace(applicationId)) throw new ArgumentException("An application ID is required.", nameof(applicationId));
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(applicationId)));
        service = "AI-front.ChatGPT." + id;
        windowsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AI-front", "ChatGPT", id + ".dat");
    }
    const string Account = "personal-registration";

    public async ValueTask<IAsyncDisposable> AcquireAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(windowsPath)!);
        var path = windowsPath + ".lock";
        var deadline = DateTimeOffset.UtcNow.AddSeconds(10);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (DateTimeOffset.UtcNow < deadline) { await Task.Delay(100, cancellationToken); }
        }
    }

    public Task<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (OperatingSystem.IsMacOS())
        {
            var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)Account.Length, Account, out var length, out var data, out var item);
            if (status == -25300) return Task.FromResult<string?>(null);
            Check(status);
            try { return Task.FromResult<string?>(Marshal.PtrToStringUTF8(data, (int)length)); }
            finally { SecKeychainItemFreeContent(IntPtr.Zero, data); if (item != IntPtr.Zero) CFRelease(item); }
        }
        if (OperatingSystem.IsWindows())
        {
            if (!File.Exists(windowsPath)) return Task.FromResult<string?>(null);
            if (new FileInfo(windowsPath).Length > 8_388_608) throw new InvalidOperationException("Protected credential storage exceeds the supported size.");
            var bytes = Protect(File.ReadAllBytes(windowsPath), false);
            try { return Task.FromResult<string?>(Encoding.UTF8.GetString(bytes)); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
        throw new PlatformNotSupportedException("ChatGPT sign-in requires protected macOS or Windows credential storage.");
    }

    public Task WriteAsync(string value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (OperatingSystem.IsMacOS())
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            try
            {
                var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)Account.Length, Account, out _, out var data, out var item);
                if (status == 0)
                {
                    SecKeychainItemFreeContent(IntPtr.Zero, data);
                    try { Check(SecKeychainItemModifyAttributesAndData(item, IntPtr.Zero, (uint)bytes.Length, bytes)); }
                    finally { CFRelease(item); }
                }
                else if (status == -25300)
                    Check(SecKeychainAddGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)Account.Length, Account, (uint)bytes.Length, bytes, IntPtr.Zero));
                else Check(status);
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
            return Task.CompletedTask;
        }
        if (OperatingSystem.IsWindows())
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            try
            {
                var encrypted = Protect(bytes, true);
                var directory = Path.GetDirectoryName(windowsPath)!;
                Directory.CreateDirectory(directory);
                var temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    File.WriteAllBytes(temp, encrypted);
                    cancellationToken.ThrowIfCancellationRequested();
                    File.Move(temp, windowsPath, true);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
            return Task.CompletedTask;
        }
        throw new PlatformNotSupportedException("ChatGPT sign-in requires protected macOS or Windows credential storage.");
    }

    static void Check(int status) { if (status != 0) throw new InvalidOperationException("macOS Keychain could not access the ChatGPT registration."); }
    public Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (OperatingSystem.IsWindows()) { File.Delete(windowsPath); return Task.CompletedTask; }
        if (OperatingSystem.IsMacOS())
        {
            var status = SecKeychainFindGenericPassword(IntPtr.Zero, (uint)service.Length, service, (uint)Account.Length, Account, out _, out var data, out var item);
            if (status == -25300) return Task.CompletedTask;
            Check(status);
            try { Check(SecKeychainItemDelete(item)); }
            finally { SecKeychainItemFreeContent(IntPtr.Zero, data); CFRelease(item); }
            return Task.CompletedTask;
        }
        throw new PlatformNotSupportedException("ChatGPT sign-in requires protected macOS or Windows credential storage.");
    }

    static byte[] Protect(byte[] input, bool encrypt)
    {
        var source = new DataBlob { Size = input.Length, Data = Marshal.AllocHGlobal(input.Length) };
        Marshal.Copy(input, 0, source.Data, input.Length);
        DataBlob result = default;
        try
        {
            var ok = encrypt ? CryptProtectData(ref source, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result)
                             : CryptUnprotectData(ref source, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out result);
            if (!ok) throw new InvalidOperationException("Windows protected storage is unavailable.");
            var output = new byte[result.Size];
            Marshal.Copy(result.Data, output, 0, output.Length);
            return output;
        }
        finally
        {
            for (var i = 0; i < source.Size; i++) Marshal.WriteByte(source.Data, i, 0);
            Marshal.FreeHGlobal(source.Data);
            if (result.Data != IntPtr.Zero)
            {
                for (var i = 0; i < result.Size; i++) Marshal.WriteByte(result.Data, i, 0);
                LocalFree(result.Data);
            }
        }
    }
    [StructLayout(LayoutKind.Sequential)]
    struct DataBlob { public int Size; public IntPtr Data; }
    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CryptProtectData(ref DataBlob input, string? description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out DataBlob output);
    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CryptUnprotectData(ref DataBlob input, IntPtr description, IntPtr entropy, IntPtr reserved, IntPtr prompt, int flags, out DataBlob output);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr memory);
    [DllImport("/System/Library/Frameworks/Security.framework/Security")] static extern int SecKeychainItemDelete(IntPtr item);
    [DllImport("/System/Library/Frameworks/Security.framework/Security")] static extern int SecKeychainFindGenericPassword(IntPtr keychain, uint serviceLength, string service, uint accountLength, string account, out uint length, out IntPtr data, out IntPtr item);
    [DllImport("/System/Library/Frameworks/Security.framework/Security")] static extern int SecKeychainAddGenericPassword(IntPtr keychain, uint serviceLength, string service, uint accountLength, string account, uint length, byte[] data, IntPtr item);
    [DllImport("/System/Library/Frameworks/Security.framework/Security")] static extern int SecKeychainItemModifyAttributesAndData(IntPtr item, IntPtr attributes, uint length, byte[] data);
    [DllImport("/System/Library/Frameworks/Security.framework/Security")] static extern int SecKeychainItemFreeContent(IntPtr attributes, IntPtr data);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")] static extern void CFRelease(IntPtr value);
}

static class CredentialStoreLease
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IChatGptCredentialStore, SemaphoreSlim> gates = new();
    public static async ValueTask<IAsyncDisposable> AcquireAsync(IChatGptCredentialStore store, CancellationToken ct)
    {
        var gate = gates.GetValue(store, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        return new Lease(gate);
    }
    sealed class Lease(SemaphoreSlim gate) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() { gate.Release(); return ValueTask.CompletedTask; }
    }
}
