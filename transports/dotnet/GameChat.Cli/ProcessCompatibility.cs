using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GameChat.Cli;

static class ProcessCompatibility
{
#if NETSTANDARD2_1
    public static async Task WaitForExitAsync(this Process process, CancellationToken token)
    {
        while (!process.HasExited)
            await Task.Delay(20, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
    }
#endif

    internal static void KillTree(Process process)
    {
        try
        {
            if (process.HasExited) return;
#if NETSTANDARD2_1
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                using var killer = Process.Start(new ProcessStartInfo("taskkill.exe", "/PID " + process.Id + " /T /F")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
                });
                if (killer != null && !killer.WaitForExit(3000)) killer.Kill();
                if (!process.HasExited) process.Kill();
            }
            else
            {
                KillUnixTree(process.Id);
            }
#else
            process.Kill(true);
#endif
        }
        catch { }
    }

#if NETSTANDARD2_1
    static void KillUnixTree(int root)
    {
        var descendants = new HashSet<int> { root };
        try
        {
            for (var pass = 0; pass < 4; pass++)
            {
                using var listing = Process.Start(new ProcessStartInfo("/bin/ps", "-A -o pid= -o ppid=")
                {
                    UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
                });
                if (listing is null) break;
                var rows = new List<(int Pid, int Parent)>();
                var output = listing.StandardOutput.ReadToEndAsync();
                var errors = listing.StandardError.ReadToEndAsync();
                if (!listing.WaitForExit(3000)) { listing.Kill(); break; }
                if (!output.Wait(1000) || !errors.Wait(1000)) break;
                var text = output.Result;
                foreach (var row in text.Split('\n'))
                {
                    var fields = row.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                    if (fields.Length == 2 && int.TryParse(fields[0], out var pid) && int.TryParse(fields[1], out var parent)) rows.Add((pid, parent));
                }
                var added = false;
                bool expanded;
                do
                {
                    expanded = false;
                    foreach (var row in rows)
                        if (descendants.Contains(row.Parent) && descendants.Add(row.Pid))
                        {
                            expanded = added = true;
                        }
                } while (expanded);
                if (!added) break;
            }
        }
        finally
        {
            foreach (var pid in descendants.Where(pid => pid != root)) NativeKill(pid, 9);
            NativeKill(root, 9);
        }
    }

    [DllImport("libc", EntryPoint = "kill", SetLastError = true)]
    static extern int NativeKill(int process, int signal);
#endif
}
