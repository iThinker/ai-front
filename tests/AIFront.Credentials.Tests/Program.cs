using AIFront.Credentials;
using System.Diagnostics;

if (args is ["--lease-child", var childId])
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(400));
    try
    {
        await using var unexpected = await new NativeCredentialStore("Synthetic", childId).AcquireAsync(timeout.Token);
        return 1;
    }
    catch (OperationCanceledException) { return 0; }
}

var id = "AI-front.synthetic." + Guid.NewGuid();
var store = new NativeCredentialStore("Synthetic", id);
var otherNamespace = new NativeCredentialStore("SyntheticOther", id);
try
{
    var value = new string('x', 16000) + "é🔐";
    await store.WriteAsync(value);
    Assert(await store.ReadAsync() == value, "large UTF-8 roundtrip");
    Assert(await otherNamespace.ReadAsync() == null, "namespace isolation");
    await store.WriteAsync(value + "replacement");
    Assert(await store.ReadAsync() == value + "replacement", "overwrite");

    await using (await store.AcquireAsync())
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet")
            start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.ArgumentList.Add("--lease-child");
        start.ArgumentList.Add(id);
        using var child = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await child.WaitForExitAsync(timeout.Token);
        Assert(child.ExitCode == 0, "cross-process lease exclusion and cancellation");
    }
    await using (await new NativeCredentialStore("Synthetic", id).AcquireAsync()) { }
    await store.DeleteAsync();
    await store.DeleteAsync();
    Assert(await store.ReadAsync() == null, "idempotent deletion");
    Console.WriteLine("PASS isolated native storage: UTF-8 >12KiB, overwrite, namespace isolation, cross-process lease/cancellation/release, deletion.");
    return 0;
}
finally
{
    await store.DeleteAsync();
    await otherNamespace.DeleteAsync();
}

static void Assert(bool condition, string name)
{
    if (!condition) throw new Exception(name);
}
