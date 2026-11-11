using System.Diagnostics;

namespace AIFront.Desktop;

public interface ISystemBrowserLauncher
{
    Task OpenAsync(Uri address, CancellationToken cancellationToken = default);
}

public sealed class SystemBrowserLauncher : ISystemBrowserLauncher
{
    readonly Func<ProcessStartInfo, CancellationToken, Task> start;
    readonly string platform;

    public SystemBrowserLauncher() : this(StartAsync,
        OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux") { }

    public SystemBrowserLauncher(Func<ProcessStartInfo, CancellationToken, Task> start, string platform)
    {
        this.start = start;
        this.platform = platform;
    }

    public async Task OpenAsync(Uri address, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!address.IsAbsoluteUri || !string.IsNullOrEmpty(address.UserInfo)
            || !(address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp && address.IsLoopback))
            throw new ArgumentException("A secure provider address or local callback is required.", nameof(address));

        var process = platform switch
        {
            "windows" => new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true },
            "macos" => Command("/usr/bin/open", address),
            "linux" => Command("xdg-open", address),
            _ => throw new PlatformNotSupportedException("System browser launching is unavailable.")
        };
        try { await start(process, cancellationToken); }
        catch (OperationCanceledException) { throw; }
        catch { throw new InvalidOperationException("The default browser could not be opened. Try connecting again."); }
    }

    static ProcessStartInfo Command(string command, Uri address)
    {
        var process = new ProcessStartInfo(command) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        process.ArgumentList.Add(address.AbsoluteUri);
        return process;
    }

    static async Task StartAsync(ProcessStartInfo info, CancellationToken cancellationToken)
    {
        using var process = Process.Start(info)
            ?? throw new InvalidOperationException("The browser launcher did not start.");
        if (info.UseShellExecute) return;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(output, error);
        if (process.ExitCode != 0) throw new InvalidOperationException("The browser launcher failed.");
    }
}
