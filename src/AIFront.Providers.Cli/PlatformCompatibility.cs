using System.Runtime.InteropServices;

namespace AIFront.Providers.Cli;

static class PlatformCompatibility
{
    internal static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    internal static bool IsMacOS => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    internal static bool IsExecutable(string path)
    {
#if NETSTANDARD2_1
        return Access(path, 1) == 0;
#else
        if (OperatingSystem.IsWindows()) return false;
        return (File.GetUnixFileMode(path) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
#endif
    }

#if NETSTANDARD2_1
    [DllImport("libc", EntryPoint = "access", SetLastError = true)]
    static extern int Access(string path, int mode);
#endif
}
