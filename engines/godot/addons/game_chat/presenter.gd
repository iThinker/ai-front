class_name AIFrontPresenter
extends Node

signal state_changed(state: Dictionary)
signal failed(message: String)
signal command_finished(id: String, error: Variant)

var context_source: Callable
var settings_path := ""
var ports: Array[AIFrontProviderPort] = []
var state := {"screen": "launcher", "providers": [], "candidate": null, "activeProvider": null, "candidatePath": "", "readiness": "needsSetup", "messages": [], "draft": "", "isWaiting": false, "error": null, "canRetry": false, "attachmentsSupported": false, "candidatePathSource": "", "isCheckingSetup": false, "accounts": [], "models": [], "isChoosingModel": false, "activeModelId": null, "activeAccountLabel": null}
var process_id := 1
var _active: AIFrontProviderPort
var _candidate: AIFrontProviderPort
var _config: Dictionary = {}
var _history: Array = []
var _last_question := ""
var _request_id := 0
var _pending_setup := false
var _return_screen := "providers"
var _opened := false
var _chat_error: Variant = null
var _chat_retry := false

func _ready() -> void:
	for port in ports:
		add_child(port)
		port.setup_checked.connect(func(ready, error): _setup_checked(port, ready, error))
		port.response.connect(func(id, kind, text): _response(port, id, kind, text))
		state.providers.append(port.descriptor())
	if FileAccess.file_exists(settings_path):
		var stored: Variant = JSON.parse_string(FileAccess.get_file_as_string(settings_path))
		if stored is Dictionary:
			_config = stored

func command(action: String, fields: Dictionary = {}) -> String:
	match action:
		"open":
			_opened = true
			if _active != null:
				_navigate("chat")
			elif not _config.is_empty():
				_select(str(_config.get("providerId", "")))
				if _candidate != null:
					state.candidatePath = str(_config.get("path", ""))
					_confirm()
			else:
				_navigate("providers")
		"select": _select(str(fields.get("providerId", "")))
		"confirm":
			state.candidatePath = str(fields.get("path", state.candidatePath))
			_confirm()
		"continue-account", "sign-in":
			if _candidate != null and not state.isCheckingSetup:
				state.isCheckingSetup = true
				_pending_setup = true
				if action == "sign-in":
					_candidate.begin_sign_in(str(fields.get("accountId", "")))
				else:
					_candidate.continue_account(str(fields.get("accountId", "")))
		"configure-provider":
			_return_screen = "settings"
			_candidate = _active
			state.candidate = _active.descriptor() if _active != null else null
			_navigate("setup")
		"discover": _discover()
		"cancel-sign-in":
			if _candidate != null:
				_candidate.cancel()
			state.isCheckingSetup = false
			_pending_setup = false
		"settings": _navigate("settings")
		"providers":
			_cancel_setup()
			_navigate("providers")
		"back":
			_cancel_setup()
			if state.isChoosingModel:
				state.isChoosingModel = false
				_navigate("chat")
			else:
				_navigate(_return_screen if state.screen == "setup" else "chat" if _active != null else "providers")
		"draft": state.draft = str(fields.get("text", "")).left(16384)
		"send": _send(str(fields.get("text", state.draft)))
		"retry":
			if _chat_retry:
				_send(_last_question)
		"stop": _stop()
		"close":
			_opened = false
			_stop()
			if _pending_setup and _candidate != null:
				_candidate.cancel()
				_pending_setup = false
				state.isCheckingSetup = false
		"change-model":
			state.isChoosingModel = true
			_navigate("chat")
		"choose-model": _choose_model(str(fields.get("modelId", "")))
		"retry-models":
			if _active != null:
				state.models = _active.models()
		"disconnect":
			_stop()
			_active = null
			_config.clear()
			_save()
			state.activeProvider = null
			state.activeAccountLabel = null
			_clear_conversation()
			_navigate("providers")
		"open-link":
			var url: String = fields.get("url", "")
			if url.begins_with("https://") or url.begins_with("http://"):
				if OS.shell_open(url) != OK:
					state.error = "Could not open your browser. Open the provider guide manually in your browser."
		"shutdown": shutdown()
	_emit()
	return action

func _select(id: String) -> void:
	_cancel_setup()
	for port in ports:
		if port.descriptor().id != id:
			continue
		if port == _active:
			_navigate("chat")
			return
		_return_screen = "providers"
		_candidate = port
		state.candidate = port.descriptor()
		state.accounts = port.accounts()
		state.candidatePath = _config.get("path", "") if _config.get("providerId", "") == id else ""
		if state.candidatePath.is_empty():
			_discover()
		_navigate("setup")
		return
	state.error = "This provider route is unavailable in this native frontend."
	_navigate("providers")

func _discover() -> void:
	if _candidate != null and _candidate.has_method("discover"):
		state.candidatePath = _candidate.discover()
		state.candidatePathSource = "Detected installed client" if not state.candidatePath.is_empty() else "No installed client detected. Select its absolute executable path."

func _confirm() -> void:
	if _candidate == null or state.isCheckingSetup:
		return
	if _candidate == _active and state.candidatePath == _config.get("path", ""):
		_navigate("chat")
		return
	state.error = null
	state.isCheckingSetup = true
	_pending_setup = true
	_candidate.check_setup(state.candidatePath)

func _setup_checked(port: AIFrontProviderPort, ready: bool, error: String) -> void:
	if not _pending_setup or port != _candidate:
		return
	_pending_setup = false
	state.isCheckingSetup = false
	if not ready:
		state.readiness = "needsSetup"
		state.error = error
	else:
		if _active != port:
			_stop()
			_clear_conversation()
		_active = port
		state.activeProvider = port.descriptor()
		state.readiness = "ready"
		state.error = null
		state.activeAccountLabel = "Offline example account" if port.descriptor().setupKind == "account" else null
		state.models = port.models()
		state.activeModelId = _config.get("modelId") if _config.get("providerId") == port.descriptor().id else null
		state.isChoosingModel = not state.models.is_empty() and state.activeModelId == null
		_config = {"providerId": port.descriptor().id, "path": state.candidatePath, "modelId": state.activeModelId}
		_save()
		_navigate("chat")
		_capture()
	_emit()

func _capture() -> Variant:
	if not _opened or not context_source.is_valid():
		state.error = "Host context is unavailable. Reopen AI-front after the host is ready."
		return null
	var result: Variant = context_source.call()
	if not result is Dictionary or not result.get("state") is Dictionary and not result.get("state") is Array:
		state.error = "Could not capture fresh host context. Your message was preserved; retry explicitly."
		return null
	var snapshot := JSON.stringify(result.state)
	var guidance := str(result.get("guidance", ""))
	if snapshot.to_utf8_buffer().size() + guidance.to_utf8_buffer().size() > 16384 or not _valid_context(result.state, 0):
		state.error = "Host context is invalid or exceeds its 16 KiB / eight-level limit. Your message was preserved."
		return null
	return {"context": result.state.duplicate(true), "guidance": guidance}

func _valid_context(value: Variant, depth: int) -> bool:
	if depth > 8:
		return false
	if value is Dictionary:
		for key in value:
			if not key is String or not _valid_context(value[key], depth + 1):
				return false
	elif value is Array:
		for entry in value:
			if not _valid_context(entry, depth + 1):
				return false
	elif typeof(value) not in [TYPE_NIL, TYPE_BOOL, TYPE_INT, TYPE_FLOAT, TYPE_STRING]:
		return false
	elif value is float and not is_finite(value):
		return false
	return true

func _send(text: String) -> void:
	if state.isWaiting or _active == null or not _opened or state.isChoosingModel:
		return
	if text.strip_edges().is_empty() or text.to_utf8_buffer().size() > 16384:
		state.error = "Enter a message of at most 16 KiB."
		return
	state.draft = text
	var context: Variant = _capture()
	if context == null:
		_chat_error = state.error
		_chat_retry = false
		return
	_chat_error = null
	_chat_retry = false
	state.error = null
	state.canRetry = false
	_last_question = text
	state.draft = ""
	state.messages.append({"role": "user", "text": text, "plainText": text})
	_trim_messages()
	state.isWaiting = true
	_request_id += 1
	var request: Dictionary = context
	request.merge({"message": text, "history": _history.duplicate(true), "response_format": "markdown"})
	if state.activeModelId != null:
		request.model = state.activeModelId
	_active.send_request(_request_id, request)

func _response(port: AIFrontProviderPort, id: int, kind: String, text: String) -> void:
	if port != _active or id != _request_id or not state.isWaiting or not _opened:
		return
	state.isWaiting = false
	if kind == "completed" and text.to_utf8_buffer().size() <= 65536:
		var normalized := _normalize(text, _last_question)
		state.messages.append({"role": "assistant", "text": normalized, "plainText": normalized, "format": "plain_text"})
		_history.append({"user": _last_question, "assistant": normalized})
		while _history.size() > 20 or JSON.stringify(_history).to_utf8_buffer().size() > 65536:
			_history.pop_front()
		_trim_messages()
	else:
		_chat_error = text if kind == "error" else "The provider response exceeded its safety limit."
		_chat_retry = true
		if state.draft.is_empty():
			state.draft = _last_question
		if state.screen == "chat":
			state.error = _chat_error
			state.canRetry = true
	_emit()

func _normalize(text: String, question: String, format: String = "markdown") -> String:
	var explicit := RegEx.new()
	explicit.compile("(?i)\\b(json|code|schema|literal|verbatim)\\b|```")
	if format == "markdown" and explicit.search(question) == null:
		var content: Variant = JSON.parse_string(text)
		if content is Dictionary and content.size() == 1 and content.get("response") is String:
			return content.response
	return text

func _choose_model(id: String) -> void:
	for model in state.models:
		if model.id == id:
			if state.activeModelId != id:
				_stop()
				_clear_conversation()
			state.activeModelId = id
			state.isChoosingModel = false
			_config.modelId = id
			_save()
			_navigate("chat")
			return
	state.error = "This model is no longer available. Reload the list."

func _stop() -> void:
	if _active != null:
		_active.cancel()
	if state.isWaiting and state.draft.is_empty():
		state.draft = _last_question
	state.isWaiting = false
	_request_id += 1

func _clear_conversation() -> void:
	state.messages = []
	_history.clear()
	_chat_error = null
	_chat_retry = false
	state.error = null
	state.canRetry = false

func _trim_messages() -> void:
	while state.messages.size() > 100 or JSON.stringify(state.messages).to_utf8_buffer().size() > 262144:
		state.messages.pop_front()

func _navigate(screen: String) -> void:
	state.screen = screen
	state.error = _chat_error if screen == "chat" else null
	state.canRetry = _chat_retry if screen == "chat" else false

func _save() -> void:
	if settings_path.is_empty():
		return
	var file := FileAccess.open(settings_path, FileAccess.WRITE)
	if file != null:
		file.store_string(JSON.stringify(_config))
	else:
		state.error = "Could not save your nonsecret provider setup. Check the host's writable settings location."

func _emit() -> void:
	state_changed.emit(state.duplicate(true))

func shutdown() -> void:
	_opened = false
	_stop()
	for port in ports:
		port.cancel()
	process_id = -1

func _exit_tree() -> void:
	shutdown()

func _cancel_setup() -> void:
	if _pending_setup and _candidate != null:
		_candidate.cancel()
	_pending_setup = false
	state.isCheckingSetup = false
