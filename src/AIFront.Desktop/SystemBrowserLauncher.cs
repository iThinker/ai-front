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
    readonly TimeSpan launchTimeout;

    public SystemBrowserLauncher() : this(StartAsync,
        OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux") { }

    public SystemBrowserLauncher(Func<ProcessStartInfo, CancellationToken, Task> start, string platform, TimeSpan? launchTimeout = null)
    {
        this.start = start;
        this.platform = platform;
        this.launchTimeout = launchTimeout ?? TimeSpan.FromSeconds(10);
    }

    public async Task OpenAsync(Uri address, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsSupportedAddress(address))
            throw new ArgumentException("An HTTP or HTTPS address without embedded credentials is required.", nameof(address));

        var process = platform switch
        {
            "windows" => new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true },
            "macos" => Command("/usr/bin/open", address),
            "linux" => Command("xdg-open", address),
            _ => throw new PlatformNotSupportedException("System browser launching is unavailable.")
        };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(launchTimeout);
        try { await start(process, timeout.Token).WaitAsync(timeout.Token); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch { throw new InvalidOperationException("The default browser could not be opened. Try the link again, or copy its address into your browser."); }
    }

    public static bool IsSupportedAddress(Uri address) =>
        address.IsAbsoluteUri && !string.IsNullOrEmpty(address.Host) && string.IsNullOrEmpty(address.UserInfo)
        && address.Scheme is "https" or "http";

    static ProcessStartInfo Command(string command, Uri address)
    {
        var process = new ProcessStartInfo(command) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        process.ArgumentList.Add(address.AbsoluteUri);
        return process;
    }

    static async Task StartAsync(ProcessStartInfo info, CancellationToken cancellationToken)
    {
        using var process = Process.Start(info);
        if (info.UseShellExecute) return;
        if (process is null) throw new InvalidOperationException("The browser launcher did not start.");
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        await Task.WhenAll(output, error);
        if (process.ExitCode != 0) throw new InvalidOperationException("The browser launcher failed.");
    }
}
