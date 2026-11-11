using AIFront.Desktop;
using System.Diagnostics;

var address = new Uri("https://poe.com/oauth/authorize?state=a%26b&hint=%24%28echo%20secret%29");
foreach (var platform in new[] { "windows", "macos", "linux" })
{
    ProcessStartInfo? captured = null;
    var launcher = new SystemBrowserLauncher((info, _) => { captured = info; return Task.CompletedTask; }, platform);
    await launcher.OpenAsync(address);
    Check(captured is not null, "launch requested");
    Check(platform == "windows"
        ? captured!.UseShellExecute && captured.FileName == address.AbsoluteUri
        : !captured!.UseShellExecute && captured.ArgumentList.SequenceEqual(new[] { address.AbsoluteUri }), "structured default-handler invocation");
    foreach (var unsafeAddress in new[] { "javascript:alert(1)", "file:///tmp/a", "data:text/plain,a", "https://user:secret@example.com", "/relative" })
    {
        captured = null;
        try { await launcher.OpenAsync(new Uri(unsafeAddress, UriKind.RelativeOrAbsolute)); throw new Exception("Unsafe address accepted"); }
        catch (ArgumentException) { Check(captured is null, "unsafe address rejected before launch"); }
    }
    await launcher.OpenAsync(new Uri("http://127.0.0.1:5191/callback"));
    await launcher.OpenAsync(new Uri("http://example.com/help"));
}
var failed = new SystemBrowserLauncher((_, _) => throw new Exception("private OAuth hint"), "macos");
try { await failed.OpenAsync(address); throw new Exception("Failure ignored"); }
catch (InvalidOperationException error) { Check(!error.ToString().Contains("private OAuth hint"), "safe launch error"); }
using var cancelled = new CancellationTokenSource();
cancelled.Cancel();
try { await failed.OpenAsync(address, cancelled.Token); throw new Exception("Cancellation ignored"); }
catch (OperationCanceledException) { }
var stalled = new SystemBrowserLauncher(async (_, cancellation) => await Task.Delay(Timeout.Infinite, cancellation),
    "linux", TimeSpan.FromMilliseconds(20));
try { await stalled.OpenAsync(address); throw new Exception("Launch deadline ignored"); }
catch (InvalidOperationException error) { Check(!error.ToString().Contains("OperationCanceledException"), "safe launch timeout"); }
Console.WriteLine("PASS default browser launch: structured Windows/macOS/Linux invocation, URL boundary, safe errors, cancellation, bounded timeout.");
static void Check(bool value, string name) { if (!value) throw new Exception(name); }
