@tool
class_name GameChat
extends Control

## Native AI-front view. The host supplies read-only context and optional provider ports.
@export var application_id := ""
@export var application_name := ""
@export var settings_path := "user://aifront-settings.json"

var context_source: Callable
var state: Dictionary = {}
var presenter: AIFrontPresenter
var provider_ports: Array[AIFrontProviderPort] = []
var _body: VBoxContainer
var _root: VBoxContainer
var _header_close: Button
var _opened := false
var _query := ""
var _chosen_model := ""
var _last_candidate := ""
var _rendering := false
var _guide_open := false
var _guide_candidate := ""

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	process_mode = Node.PROCESS_MODE_ALWAYS
	var background := ColorRect.new()
	background.color = Color("18212d")
	background.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(background)
	var margin := MarginContainer.new()
	margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for side in ["left", "top", "right", "bottom"]:
		margin.add_theme_constant_override("margin_" + side, 16)
	add_child(margin)
	_root = VBoxContainer.new()
	_root.add_theme_constant_override("separation", 10)
	margin.add_child(_root)
	var header := HBoxContainer.new()
	_root.add_child(header)
	var title := Label.new()
	title.text = "AI-front"
	title.add_theme_font_size_override("font_size", 24)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(title)
	_header_close = Button.new()
	_header_close.text = "Close"
	_header_close.tooltip_text = "Close AI-front (Escape)"
	_header_close.custom_minimum_size.y = 38
	_header_close.pressed.connect(close_chat)
	header.add_child(_header_close)
	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_root.add_child(scroll)
	_body = VBoxContainer.new()
	_body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_body.add_theme_constant_override("separation", 10)
	scroll.add_child(_body)
	if Engine.is_editor_hint():
		_label("AI-front — native game overlay")
		_label("Supply bounded read-only host context and configure a qualified provider port.")
	else:
		_render()
		hide()

## Opens the provider/setup/chat flow without sending an inference request.
func open_chat() -> void:
	show()
	_opened = true
	if presenter == null or not presenter.is_running:
		if presenter != null:
			presenter.queue_free()
		presenter = AIFrontPresenter.new()
		presenter.context_source = context_source
		presenter.settings_path = ProjectSettings.globalize_path(settings_path)
		if provider_ports.is_empty():
			if ClassDB.class_exists("AIFrontCredentialStore") and OS.get_name() == "macOS" and not application_id.is_empty() and not application_name.is_empty():
				var direct := AIFrontChatGptProvider.new()
				direct.application_id = application_id
				direct.application_name = application_name
				presenter.ports.append(direct)
			presenter.ports.append(AIFrontCodexProvider.new())
		else:
			presenter.ports.assign(provider_ports)
		presenter.state_changed.connect(_on_state)
		add_child(presenter)
	_send("open")

## Closes the overlay and cancels active work while retaining the draft and transcript.
func close_chat() -> void:
	_opened = false
	_send("close")
	hide()

func _send(action: String, fields: Dictionary = {}) -> void:
	if presenter != null:
		presenter.command(action, fields)

func _on_state(value: Dictionary) -> void:
	var prior := state.duplicate(true)
	state = value
	prior.erase("draft")
	var comparison := state.duplicate(true)
	comparison.erase("draft")
	if prior == comparison:
		return
	_render()

func _label(text: String) -> Label:
	var label := Label.new()
	label.text = text
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_body.add_child(label)
	return label

func _button(text: String, action: Callable, key: String = "") -> Button:
	var button := Button.new()
	button.text = text
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.custom_minimum_size.y = 38
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	button.set_meta("focus_key", key if not key.is_empty() else text)
	button.pressed.connect(action)
	button.disabled = state.get("isCheckingSetup", false) and text not in ["Back", "Cancel setup", "Cancel sign-in"]
	_body.add_child(button)
	return button

func _field(text: String, placeholder: String, key: String) -> LineEdit:
	var input := LineEdit.new()
	input.text = text
	input.placeholder_text = placeholder
	input.editable = not state.get("isCheckingSetup", false)
	input.set_meta("focus_key", key)
	input.custom_minimum_size.y = 38
	_body.add_child(input)
	return input

func _render() -> void:
	if _body == null:
		return
	var focused := get_viewport().gui_get_focus_owner()
	var focus_key: String = str(focused.get_meta("focus_key", "")) if focused != null else ""
	var caret: int = focused.caret_column if focused is LineEdit else focused.get_caret_column() if focused is TextEdit else 0
	var caret_line: int = focused.get_caret_line() if focused is TextEdit else 0
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_rendering = true
	var screen: String = state.get("screen", "launcher")
	_header_close.visible = screen != "launcher"
	if screen == "launcher":
		_label("Ask about your current game using your own AI account.")
		_button("Open AI-front", open_chat)
	elif screen == "providers":
		_label("Choose your provider")
		for provider in state.get("providers", []):
			_button(str(provider.name), func(): _send("select", {"providerId": provider.id}))
		_error()
		_button("Back", func(): _send("back"))
	elif screen == "setup":
		_render_setup()
	elif screen == "settings":
		_render_settings()
	elif screen == "chat":
		_render_chat()
	_rendering = false
	for child in _body.get_children():
		if child.get_meta("focus_key", "") == focus_key and not focus_key.is_empty():
			child.grab_focus()
			if child is LineEdit:
				child.caret_column = caret
			elif child is TextEdit:
				child.set_caret_line(caret_line)
				child.set_caret_column(caret)
			break

func _render_setup() -> void:
	var candidate: Dictionary = state.get("candidate") if state.get("candidate") is Dictionary else {}
	_label("Set up " + str(candidate.get("name", "provider")))
	_label(str(candidate.get("instructions", "Use your own provider account. Credentials stay with the approved provider client.")))
	if candidate.get("setupKind", "executable") == "account":
		for account in state.get("accounts", []) if state.get("accounts") is Array else []:
			_label(str(account.label))
			if account.get("connected", false):
				_button("Open chat", func(): _send("continue-account", {"accountId": account.id}), "open-account-" + str(account.id))
			_button("Reconnect", func(): _send("sign-in", {"accountId": account.id}), "reconnect-account-" + str(account.id))
		_button("Continue with ChatGPT" if candidate.get("id") == "chatgpt" and state.get("accounts", []).is_empty() else "Use another account", func(): _send("sign-in"))
	else:
		var setup: Dictionary = candidate.get("setup") if candidate.get("setup") is Dictionary else {}
		_label(str(state.get("candidatePathSource", "")))
		_label("Client file location")
		var path := _field(AIFrontSetupGuide.display_path(str(state.get("candidatePath", ""))), "Choose the installed client executable", "path")
		path.text_changed.connect(func(value): _send("path", {"path": value}))
		var check := _button("Check and continue", func(): _send("confirm", {"path": path.text}))
		check.disabled = check.disabled or path.text.is_empty()
		_button("Find installation again", func(): _send("discover"))
		if _guide_candidate != str(candidate.get("id", "")):
			_guide_candidate = str(candidate.get("id", ""))
			_guide_open = path.text.is_empty()
		_button("Hide setup guide" if _guide_open else "Installation and sign-in guide", func(): _guide_open = not _guide_open; _render())
		if _guide_open:
			_render_setup_guide(candidate, setup)
	if candidate.get("setupKind") == "account":
		for link in candidate.get("links", []):
			_button(str(link.label), func(): _send("open-link", {"url": link.url}))
	if state.get("isCheckingSetup", false):
		_label("Checking setup… Complete sign-in in your browser if prompted.")
		_button("Cancel sign-in" if candidate.get("setupKind") == "account" else "Cancel setup", func(): _send("cancel-sign-in"))
	_error()
	_button("Back", func(): _send("back"))

func _render_settings() -> void:
	var active: Dictionary = state.get("activeProvider") if state.get("activeProvider") is Dictionary else {}
	_label("Settings")
	_label("Model")
	_label(_model_label())
	if state.get("models") is Array and not state.models.is_empty():
		_button("Change model", func(): _send("change-model"))
	_label("Account / client setup")
	_label(str(state.activeAccountLabel) if state.get("activeAccountLabel") != null else "Your provider's installed client")
	if state.get("readiness") == "ready" and not str(active.get("usageLabel", "")).is_empty():
		_label(str(active.usageLabel))
	_button("Manage account or client", func(): _send("configure-provider"))
	if not str(active.get("usageUrl", "")).is_empty():
		_button("Manage usage", func(): _send("open-link", {"url": active.usageUrl}))
	_label("Provider")
	_button("Choose provider", func(): _send("providers"))
	_error()
	_button("Back", func(): _send("back"))
	_body.add_child(HSeparator.new())
	var active_account: bool = state.get("activeProvider") is Dictionary and state.activeProvider.get("setupKind") == "account"
	var disconnect := _button("Sign out this account" if active_account else "Disconnect local setup", func(): _send("disconnect"))
	disconnect.flat = true
	disconnect.tooltip_text = "Sign out only this app registration." if active_account else "Forget this frontend's saved setup; the provider client's sign-in is unchanged."

func _render_chat() -> void:
	var active: Dictionary = state.get("activeProvider") if state.get("activeProvider") is Dictionary else {}
	_label(str(active.get("name", "Chat")))
	_button("Settings", func(): _send("settings"))
	if state.get("readiness") == "ready" and not str(active.get("usageLabel", "")).is_empty():
		_label(str(active.usageLabel))
	if not str(active.get("usageUrl", "")).is_empty():
		_button("Manage usage", func(): _send("open-link", {"url": active.usageUrl}))
	if not state.get("isChoosingModel", false) and state.get("models") is Array and not state.models.is_empty():
		_button("Model: " + _model_label(), func(): _send("change-model"))
	if state.get("isChoosingModel", false):
		_render_models()
		return
	for message in state.get("messages", []):
		_label(("You" if message.role == "user" else "Assistant") + "\n" + str(message.get("plainText", message.text)))
	if state.get("isCheckingSetup", false):
		_label("Checking provider setup…")
	elif state.get("readiness") != "ready":
		_label("Provider setup needs attention. Open Settings to check your connection.")
	if not str(state.get("streamingText", "")).is_empty():
		_label("Assistant\n" + str(state.streamingText))
	if state.get("isWaiting", false):
		_label("Waiting for your provider…")
		_button("Stop", func(): _send("stop"))
	_error()
	var input := TextEdit.new()
	input.set_meta("focus_key", "composer")
	input.text = str(state.get("draft", ""))
	input.placeholder_text = "Ask about your game…"
	input.custom_minimum_size.y = 96
	input.wrap_mode = TextEdit.LINE_WRAPPING_BOUNDARY
	input.text_changed.connect(func():
		if not _rendering:
			_send("draft", {"text": input.text})
	)
	input.gui_input.connect(func(event):
		if event is InputEventKey and event.pressed and event.keycode == KEY_ENTER and not event.shift_pressed and not input.has_ime_text():
			input.accept_event()
			if not state.get("isWaiting", false) and not input.text.strip_edges().is_empty():
				_send("send", {"text": input.text})
	)
	_body.add_child(input)
	var send := _button("Send", func(): _send("send", {"text": input.text}))
	send.disabled = state.get("isWaiting", false) or state.get("isCheckingSetup", false) or state.get("readiness") != "ready"

func _render_models() -> void:
	_label("Choose model")
	var models: Array = state.get("models", []) if state.get("models") is Array else []
	var provider: Dictionary = state.get("activeProvider") if state.get("activeProvider") is Dictionary else {}
	if _last_candidate != str(provider.get("id", "")):
		_query = ""
		_chosen_model = ""
		_last_candidate = str(provider.get("id", ""))
	if models.size() > 5:
		var search := _field(_query, "Search models", "search")
		search.text_changed.connect(func(value): _query = value; _render())
		if not _query.is_empty():
			_button("Clear search", func(): _query = ""; _render())
	var count := 0
	for model in models:
		if not _query.is_empty() and not (str(model.id) + " " + str(model.displayName) + " " + str(model.get("publisher", ""))).to_lower().contains(_query.to_lower()):
			continue
		count += 1
		_button(str(model.displayName), func(): _chosen_model = str(model.id); _render())
		if _chosen_model == str(model.id):
			for field in ["publisher", "description", "priceDescription"]:
				if model.get(field) != null:
					_label(str(model[field]))
			_button("Use this model", func(): _send("choose-model", {"modelId": model.id}))
	_label(str(count) + " of " + str(models.size()) + " models" if count > 0 else "No matching models")
	var selected_visible := false
	for model in models:
		if str(model.id) == _chosen_model and (_query.is_empty() or (str(model.id) + " " + str(model.displayName) + " " + str(model.get("publisher", ""))).to_lower().contains(_query.to_lower())):
			selected_visible = true
	if not _chosen_model.is_empty() and not selected_visible:
		_label("Your pending model remains selected. Clear search to see it.")
	if state.get("isLoadingModels", false):
		_label("Loading account models…")
	var reload := _button("Reload models", func(): _send("retry-models"))
	reload.disabled = state.get("isLoadingModels", false)
	_error()
	_button("Back", func(): _send("back"))

func _error() -> void:
	if state.get("error") != null and not str(state.error).is_empty():
		_label(str(state.error))
		if state.get("screen") == "chat" and not state.get("isChoosingModel", false) and state.get("canRetry", false):
			_button("Retry", func(): _send("retry"))

func _unhandled_key_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE and _opened:
		close_chat()
		get_viewport().set_input_as_handled()

func _model_label() -> String:
	for model in state.get("models", []) if state.get("models") is Array else []:
		if model.id == state.get("activeModelId"):
			return str(model.displayName)
	return str(state.activeModelId) if state.get("activeModelId") != null else "Provider default"

func _render_setup_guide(candidate: Dictionary, setup: Dictionary) -> void:
	_label(str(setup.get("platform", "Terminal")))
	_label(str(setup.get("terminalHelp", "Open your terminal.")))
	_label("Copy a command, paste it into that terminal, then press Return. Copying here never runs it.")
	var index := 0
	for step in setup.get("steps", []):
		index += 1
		_label(str(index) + ". " + str(step.title))
		_label(str(step.text))
		var path := str(state.get("candidatePath", ""))
		var requires_path: bool = step.get("executableArguments") is Array
		var command := AIFrontSetupGuide.command(step, path, setup.get("platform") == "Windows PowerShell")
		if requires_path and (path.is_empty() or not FileAccess.file_exists(AIFrontSetupGuide.expand_path(path))):
			command = ""
			_label("Install or locate this client first. After Client file location is filled in, its sign-in command appears here.")
		if not command.is_empty():
			_command(command, "Copy sign-in command" if requires_path else "Copy install command")
		if step.get("afterCommand") != null:
			_label(str(step.afterCommand))
	_label("Find the client’s location (optional)")
	_label(str(setup.get("pathHelp", "")))
	if not str(setup.get("findPathCommand", "")).is_empty():
		_command(str(setup.findPathCommand), "Copy location command")
	for link in candidate.get("links", []):
		_button(str(link.label), func(): _send("open-link", {"url": link.url}))

func _command(command: String, copy_label: String) -> void:
	var text := TextEdit.new()
	text.text = command
	text.editable = false
	text.wrap_mode = TextEdit.LINE_WRAPPING_BOUNDARY
	text.custom_minimum_size.y = 46
	text.scroll_fit_content_height = true
	text.add_theme_color_override("font_readonly_color", Color("eeeeee"))
	text.set_meta("command", command)
	_body.add_child(text)
	var copy := _button(copy_label, func(): DisplayServer.clipboard_set(command))
	copy.pressed.connect(func(): copy.text = "Copied")
