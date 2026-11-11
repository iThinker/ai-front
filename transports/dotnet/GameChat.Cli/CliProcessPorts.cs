using System.Diagnostics;

namespace GameChat.Cli;

/// <summary>Exact executable, argument vector, working directory and isolated environment for a provider child process.</summary>
public sealed record CliProcessStart(string Executable, IReadOnlyList<string> Arguments, string WorkingDirectory, IReadOnlyDictionary<string, string> Environment);

/// <summary>Starts a provider child without shell expansion or implicit environment inheritance.</summary>
public interface ICliProcessLauncher
{
    ICliProcess Start(CliProcessStart start);
}

/// <summary>Owns a provider child and its redirected UTF-8 streams. Kill terminates its owned process tree and unblocks pending stream operations.</summary>
public interface ICliProcess : IDisposable
{
    StreamReader StandardOutput { get; }
    StreamReader StandardError { get; }
    StreamWriter StandardInput { get; }
    bool HasExited { get; }
    int ExitCode { get; }
    Task WaitForExitAsync(CancellationToken cancellationToken = default);
    void Kill();
}

sealed class SystemCliProcessLauncher : ICliProcessLauncher
{
    internal static readonly ICliProcessLauncher Instance = new SystemCliProcessLauncher();

    public ICliProcess Start(CliProcessStart start)
    {
        var info = new ProcessStartInfo(start.Executable)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = start.WorkingDirectory,
            CreateNoWindow = true
        };
        foreach (var argument in start.Arguments) info.ArgumentList.Add(argument);
        info.Environment.Clear();
        foreach (var entry in start.Environment) info.Environment[entry.Key] = entry.Value;
        return new SystemCliProcess(Process.Start(info) ?? throw new InvalidOperationException());
    }
}

sealed class SystemCliProcess(Process process) : ICliProcess
{
    public StreamReader StandardOutput => process.StandardOutput;
    public StreamReader StandardError => process.StandardError;
    public StreamWriter StandardInput => process.StandardInput;
    public bool HasExited => process.HasExited;
    public int ExitCode => process.ExitCode;
    public Task WaitForExitAsync(CancellationToken cancellationToken = default) => process.WaitForExitAsync(cancellationToken);
    public void Kill() => ProcessCompatibility.KillTree(process);
    public void Dispose() => process.Dispose();
}
