using System.Runtime.InteropServices;
using AIFront.Core;

namespace AIFront.Providers.Cli;

static class CliSetupCatalog
{
    public static IReadOnlyList<ProviderDescriptor> Providers { get; } = CreateProviders();

    static IReadOnlyList<ProviderDescriptor> CreateProviders()
    {
        var windows = OperatingSystem.IsWindows();
        var platform = windows ? "Windows PowerShell" : OperatingSystem.IsMacOS() ? "macOS Terminal" : "Linux terminal";
        ProviderDescriptor Describe(string id, string name, string command, string install, string account, IReadOnlyList<string> loginArguments, string loginHelp, params ProviderLink[] links) =>
            new(id, name, id, account, links, Setup: new(platform, new ProviderSetupStep[]
            {
                new("Install the official CLI", $"Open {platform} and run this command. Skip this step if {name} CLI is already installed. After installation, open a new terminal so changes to PATH take effect.", install),
                new("Sign in with your account", loginHelp, string.Join(" ", new[] { command }.Concat(loginArguments)), loginArguments),
                new("Return to AI-front", "Keep the detected path or enter the full executable path below, then choose Check and continue. Checking setup does not send a chat message.")
            }, windows ? $"(Get-Command {command}.exe -CommandType Application).Source" : $"command -v {command}",
            "Already installed elsewhere? Run the command below in a new terminal and paste its full path. Select the CLI executable, not the desktop app or its folder. If the command is not found, use the install step or check your installer's chosen location."));
        return new[]
        {
            Describe("codex", "Codex", "codex",
                windows ? "irm https://chatgpt.com/codex/install.ps1 | iex" : "curl -fsSL https://chatgpt.com/codex/install.sh | sh",
                "Use your own ChatGPT account with Codex access.", new[] { "login" },
                "Run this command and complete the browser sign-in with ChatGPT. AI-front checks for ChatGPT login; API-key login is not accepted.",
                new("Installation", "https://learn.chatgpt.com/docs/cli"), new("Sign-in help", "https://learn.chatgpt.com/docs/auth?surface=cli")),
            Describe("antigravity", "Antigravity", "agy",
                windows ? "irm https://antigravity.google/cli/install.ps1 | iex" : "curl -fsSL https://antigravity.google/cli/install.sh | bash",
                "Use your own Google account with Antigravity CLI access.", Array.Empty<string>(),
                "Launch agy from a trusted empty folder and finish its initial setup. It uses an existing local sign-in or opens your browser to sign in. Exit the CLI when finished. AI-front cannot verify its login or entitlement.",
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
        if (OperatingSystem.IsWindows())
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
        var brew = OperatingSystem.IsMacOS() && RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "/opt/homebrew/bin" : "/usr/local/bin";
        return new[] { Path.Combine(home, ".local", "bin", command), Path.Combine(brew, command), Path.Combine("/usr/local/bin", command), Path.Combine("/usr/bin", command) }.Distinct().ToArray();
    }
}
