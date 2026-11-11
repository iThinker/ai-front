class_name AIFrontSetupGuide
extends RefCounted

## Provider setup metadata mirrors the approved shared CLI setup catalog.
static func codex(windows: bool = OS.get_name() == "Windows") -> Dictionary:
	return {
		"platform": "Windows PowerShell" if windows else "macOS Terminal" if OS.get_name() == "macOS" else "Linux terminal",
		"terminalHelp": "Open the Start menu, type PowerShell, then open Windows PowerShell." if windows else "Press Command + Space, type Terminal, then press Return to open it." if OS.get_name() == "macOS" else "Open your application menu, search for Terminal, then open it.",
		"steps": [
			{"title": "Install Codex’s command-line client", "text": "This installs the small program AI-front connects to. Already installed this client? Skip this step and go to sign-in.", "command": "irm https://chatgpt.com/codex/install.ps1 | iex" if windows else "curl -fsSL https://chatgpt.com/codex/install.sh | sh", "afterCommand": "Wait for installation to finish. Close this terminal window and open a new one using the directions above, so it can find the newly installed program."},
			{"title": "Sign in with your account", "text": "Run the command below, then sign in with ChatGPT in the browser that opens. AI-front checks for ChatGPT login; API-key login is not accepted.", "executableArguments": ["login"], "afterCommand": "Finish any instructions shown in the terminal or browser. When sign-in is complete, return here."},
			{"title": "Connect the client to AI-front", "text": "Choose Find installation again after installing. Keep the detected Client file location and choose Check and continue. Checking setup does not send an AI message."}
		],
		"findPathCommand": "(Get-Command codex.exe -CommandType Application).Source" if windows else "command -v codex",
		"pathHelp": "Use this only if automatic discovery missed an installed client. Run the command in your new terminal. Copy the whole file location it prints into Client file location, without the terminal prompt. If nothing is found, finish installation and reopen the terminal. A custom installation needs the executable file shown by its installer, not its folder or desktop app."
	}

static func display_path(path: String, home: String = "", windows: bool = OS.get_name() == "Windows") -> String:
	if home.is_empty():
		home = OS.get_environment("USERPROFILE" if windows else "HOME")
	var normalized := path.replace("\\", "/")
	var normalized_home := home.replace("\\", "/").trim_suffix("/")
	var comparison := normalized.to_lower() if windows else normalized
	var home_comparison := normalized_home.to_lower() if windows else normalized_home
	if not normalized_home.is_empty() and (comparison == home_comparison or comparison.begins_with(home_comparison + "/")):
		path = "~" + normalized.substr(normalized_home.length())
	return path.replace("/", "\\") if windows else path

static func expand_path(path: String) -> String:
	if path == "~" or path.begins_with("~/") or path.begins_with("~\\"):
		return OS.get_environment("USERPROFILE" if OS.get_name() == "Windows" else "HOME") + path.substr(1)
	return path

## Builds display/copy text only; it never executes a command.
static func command(step: Dictionary, path: String, windows: bool, home: String = "") -> String:
	if not step.get("executableArguments") is Array:
		return str(step.get("command", ""))
	path = display_path(path.strip_edges(), home, windows)
	if path.is_empty():
		return ""
	var home_relative := path.begins_with("~/") or path.begins_with("~\\")
	if not home_relative and not path.is_absolute_path():
		return ""
	var executable: String
	if home_relative:
		executable = "($HOME + " + _quote(path.substr(1), true) + ")" if windows else "~/" + _quote(path.substr(2), false)
	else:
		executable = _quote(path, windows)
	var parts := PackedStringArray([("& " if windows else "") + executable])
	for argument in step.executableArguments:
		parts.append(_quote(str(argument), windows))
	return " ".join(parts)

static func _quote(value: String, windows: bool) -> String:
	return "'" + value.replace("'", "''" if windows else "'\\''") + "'"
