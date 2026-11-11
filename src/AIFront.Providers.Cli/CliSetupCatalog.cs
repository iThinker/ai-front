using System.Runtime.InteropServices;
using AIFront.Core;

namespace AIFront.Providers.Cli;

static class CliSetupCatalog
{
    public static IReadOnlyList<ProviderDescriptor> Providers { get; } = CreateProviders();

    static IReadOnlyList<ProviderDescriptor> CreateProviders()
    {
        var windows = PlatformCompatibility.IsWindows;
        var platform = windows ? "Windows PowerShell" : PlatformCompatibility.IsMacOS ? "macOS Terminal" : "Linux terminal";
        var terminalHelp = windows
            ? "Open the Start menu, type PowerShell, then open Windows PowerShell."
            : PlatformCompatibility.IsMacOS
                ? "Press Command + Space, type Terminal, then press Return to open it."
                : "Open your application menu, search for Terminal, then open it.";
        ProviderDescriptor Describe(string id, string name, string command, string install, string account, IReadOnlyList<string> loginArguments, string loginHelp, params ProviderLink[] links) =>
            new(id, name, id, account, links, Setup: new(platform, new ProviderSetupStep[]
            {
                new($"Install {name}’s command-line client", $"This installs the small program AI-front connects to. Already installed this client? Skip this step and go to sign-in.", install,
                    AfterCommand: "Wait for installation to finish. Close this terminal window and open a new one using the directions above, so it can find the newly installed program."),
                new("Sign in with your account", loginHelp, string.Join(" ", new[] { command }.Concat(loginArguments)), loginArguments,
                    "Finish any instructions shown in the terminal or browser. When sign-in is complete, return here. If the terminal says the program cannot be found, finish installation first or use the optional location step below."),
                new("Connect the client to AI-front", "Choose Find installation again after installing. AI-front fills in a location when it finds the client. Keep it and choose Check and continue. If no client is found, follow the optional location step above. Checking setup does not send an AI message.")
            }, windows ? $"(Get-Command {command}.exe -CommandType Application).Source" : $"command -v {command}",
            "Use this only if automatic discovery missed an installed client. Run the command in your new terminal. It should print one file location, ending with the client’s name (or .exe on Windows). Select and copy that whole line, then paste it into Client file location. Do not paste the terminal prompt. If it prints nothing or reports that the program cannot be found, finish installation, reopen the terminal and try again. For a custom installation, use the file location shown by its installer; choose the client file, not its folder or desktop app.",
            terminalHelp));
        return new[]
        {
            Describe("codex", "Codex", "codex",
                windows ? "irm https://chatgpt.com/codex/install.ps1 | iex" : "curl -fsSL https://chatgpt.com/codex/install.sh | sh",
                "Use your own ChatGPT account with Codex access.", new[] { "login" },
                "Run the command below, then sign in with ChatGPT in the browser that opens. AI-front checks for ChatGPT login; API-key login is not accepted.",
                new("Installation", "https://learn.chatgpt.com/docs/cli"), new("Sign-in help", "https://learn.chatgpt.com/docs/auth?surface=cli")),
            Describe("antigravity", "Antigravity", "agy",
                windows ? "irm https://antigravity.google/cli/install.ps1 | iex" : "curl -fsSL https://antigravity.google/cli/install.sh | bash",
                "Use your own Google account with Antigravity CLI access.", Array.Empty<string>(),
                "Open a trusted empty folder in your terminal, then run the command below to begin setup. It uses an existing Google sign-in or opens your browser to sign in. Exit the client when finished. AI-front cannot verify its login or entitlement.",
                new("Installation", "https://antigravity.google/docs/getting-started?tab=cli"), new("Sign-in help", "https://antigravity.google/docs/install/")),
            Describe("copilot", "Copilot", "copilot",
                windows ? "winget install GitHub.Copilot" : "curl -fsSL https://gh.io/copilot-install | bash",
                "Use your own GitHub account with Copilot access; organization policy may restrict the CLI.", new[] { "login", "--web-flow" },
                "Run this command and authorize GitHub Copilot CLI in your browser. AI-front can check the executable but cannot verify its login or entitlement.",
                new("Installation", "https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/install-copilot-cli"), new("Sign-in help", "https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli")),
            Describe("claude", "Claude", "claude",
                windows ? "irm https://claude.ai/install.ps1 | iex" : "curl -fsSL https://claude.ai/install.sh | bash",
                "Requires your existing Claude Pro, Max, Ultra, Team or Enterprise account with Claude Code access. A free Claude account is not eligible; choose another provider if you do not have access. Claude Desktop installation alone does not install this CLI.", new[] { "auth", "login" },
                "Run this command, choose your Claude subscription account and complete browser sign-in. AI-front checks the reported claude.ai login; Console or API billing is not accepted.",
                new("Installation", "https://code.claude.com/docs/en/setup"), new("Sign-in help", "https://code.claude.com/docs/en/authentication"), new("Account requirements", "https://claude.com/pricing"))
        };
    }

    internal static string Command(string providerId) => providerId == "antigravity" ? "agy" : providerId;

    internal static IReadOnlyList<string> DefaultPaths(string providerId, string home, string localAppData)
    {
        var command = Command(providerId);
        if (PlatformCompatibility.IsWindows)
        {
            var name = command + ".exe";
            return providerId switch
            {
                "codex" => new[] { Path.Combine(localAppData, "Programs", "OpenAI", "Codex", "bin", name) },
                "antigravity" => new[] { Path.Combine(localAppData, "agy", "bin", name) },
                "copilot" => new[] { Path.Combine(localAppData, "Microsoft", "WinGet", "Links", name), Path.Combine(home, ".local", "bin", name) },
                _ => new[] { Path.Combine(home, ".local", "bin", name) }
            };
        }
        var brew = PlatformCompatibility.IsMacOS && RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "/opt/homebrew/bin" : "/usr/local/bin";
        var paths = new[] { Path.Combine(home, ".local", "bin", command), Path.Combine(brew, command), Path.Combine("/usr/local/bin", command), Path.Combine("/usr/bin", command) };
        if (PlatformCompatibility.IsMacOS && providerId == "codex")
            return paths.Concat(new[]
            {
                "/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex",
                Path.Combine(home, "Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex"),
                "/Applications/Codex.app/Contents/Resources/codex"
            }).Distinct().ToArray();
        return paths.Distinct().ToArray();
    }
}
