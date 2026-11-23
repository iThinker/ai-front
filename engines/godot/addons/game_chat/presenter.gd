class_name AIFrontPresenter
extends Node

signal state_changed(state: Dictionary)

var context_source: Callable
var settings_path := ""
var ports: Array[AIFrontProviderPort] = []
var state := {"screen": "launcher", "providers": [], "candidate": null, "activeProvider": null, "candidatePath": "", "readiness": "needsSetup", "messages": [], "draft": "", "isWaiting": false, "streamingText": "", "error": null, "canRetry": false, "attachmentsSupported": false, "candidatePathSource": "", "isCheckingSetup": false, "accounts": [], "models": [], "isChoosingModel": false, "isLoadingModels": false, "activeModelId": null, "activeAccountLabel": null}
var is_running := true
var _active: AIFrontProviderPort
var _candidate: AIFrontProviderPort
var _config: Dictionary = {}
var _history: Array = []
var _last_question := ""
var _request_id := 0
var _pending_setup := false
var _setup_attempt := 0
var _resuming := false
var _return_screen := "providers"
var _opened := false
var _chat_error: Variant = null
var _model_error: Variant = null
var _chat_retry := false
var _deadline: Timer

func _ready() -> void:
	_deadline = Timer.new()
	_deadline.one_shot = true
	_deadline.ignore_time_scale = true
	_deadline.process_mode = Node.PROCESS_MODE_ALWAYS
	_deadline.timeout.connect(func():
		if state.isWaiting and _active != null:
			_active.cancel()
			_response(_active, _request_id, "error", "Your provider did not respond within 120 seconds. Retry explicitly.")
	)
	add_child(_deadline)
	for port in ports:
		add_child(port)
		port.setup_checked.connect(func(ready, error, attempt): _setup_checked(port, ready, error, attempt))
		port.response.connect(func(id, kind, text, format): _response(port, id, kind, text, format))
		port.account_disconnected.connect(func(ok, warning, attempt): _account_disconnected(port, ok, warning, attempt))
		port.catalog_received.connect(func(id, catalog, error): _catalog_received(port, id, catalog, error))
		state.providers.append(port.descriptor())
	if FileAccess.file_exists(settings_path):
		var stored: Variant = JSON.parse_string(FileAccess.get_file_as_string(settings_path))
		if stored is Dictionary:
			_config = stored

func command(action: String, fields: Dictionary = {}) -> String:
	match action:
		"open":
			if _opened:
				return action
			_opened = true
			if _active != null:
				_candidate = _active
				state.candidate = _active.descriptor()
				state.accounts = _active.accounts()
				state.candidatePath = str(_config.get("path", ""))
				_resuming = true
				_navigate("chat")
				_confirm(true)
			elif not _config.is_empty():
				_select(str(_config.get("providerId", "")))
				if _candidate != null:
					state.candidatePath = str(_config.get("path", ""))
					_confirm()
			else:
				_navigate("providers")
		"select": _select(str(fields.get("providerId", "")))
		"confirm":
			state.candidatePath = AIFrontSetupGuide.expand_path(str(fields.get("path", state.candidatePath)))
			_confirm()
		"continue-account", "sign-in":
			if _candidate != null and not state.isCheckingSetup:
				state.error = null
				state.isCheckingSetup = true
				_pending_setup = true
				_setup_attempt += 1
				if action == "sign-in":
					_candidate.begin_sign_in(str(fields.get("accountId", "")), _setup_attempt)
				else:
					_candidate.continue_account(str(fields.get("accountId", "")), _setup_attempt)
		"configure-provider":
			_return_screen = "settings"
			_candidate = _active
			state.candidate = _active.descriptor() if _active != null else null
			state.candidatePath = str(_config.get("path", ""))
			state.candidatePathSource = "Saved client path"
			state.accounts = _active.accounts() if _active != null else []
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
		"path":
			if not state.isCheckingSetup:
				state.candidatePath = AIFrontSetupGuide.expand_path(str(fields.get("path", "")))
				state.candidatePathSource = "Custom client path"
		"send": _send(str(fields.get("text", state.draft)))
		"retry":
			if _chat_retry:
				_send(_last_question, true)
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
			if _active != null and not state.isLoadingModels:
				state.isLoadingModels = true
				_model_error = null
				state.error = null
				_active.reload_models(str(_config.get("connectionId", "")))
		"disconnect":
			if _active != null and _active.descriptor().setupKind == "account" and not state.isCheckingSetup:
				_stop()
				state.isCheckingSetup = true
				_setup_attempt += 1
				_active.disconnect_account(str(_config.get("connectionId", "")), _setup_attempt)
			elif _save({}):
				_stop()
				_active = null
				_config = {}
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
		if port == _active and state.readiness == "ready":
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

func _confirm(force: bool = false) -> void:
	if _candidate == null or state.isCheckingSetup:
		return
	if not force and state.readiness == "ready" and _candidate == _active and state.candidatePath == _config.get("path", ""):
		_navigate("chat")
		return
	state.error = null
	state.isCheckingSetup = true
	_pending_setup = true
	_setup_attempt += 1
	if _candidate.descriptor().setupKind == "account" and _config.get("providerId") == _candidate.descriptor().id and not str(_config.get("connectionId", "")).is_empty():
		_candidate.continue_account(str(_config.connectionId), _setup_attempt)
	else:
		_candidate.check_setup(state.candidatePath, _setup_attempt)

func _setup_checked(port: AIFrontProviderPort, ready: bool, error: String, attempt: int) -> void:
	if not _opened or not _pending_setup or port != _candidate or attempt != _setup_attempt:
		return
	_pending_setup = false
	state.isCheckingSetup = false
	if not ready:
		state.accounts = port.accounts()
		if _active == null or _resuming:
			state.readiness = "needsSetup"
		state.error = error
		if _resuming:
			_navigate("setup")
			state.error = error
	else:
		state.accounts = port.accounts()
		var account := port.current_account()
		var models := port.models()
		var previous_model: Variant = _config.get("modelId") if _config.get("providerId") == port.descriptor().id else null
		var model: Variant = _available_model(models, previous_model)
		var next_config := {"providerId": port.descriptor().id, "path": state.candidatePath, "modelId": model, "connectionId": account.get("id", "")}
		if not _save(next_config):
			if port == _active and port.descriptor().setupKind == "executable" and state.candidatePath != _config.get("path", ""):
				port.check_setup(str(_config.get("path", "")), -1)
			state.screen = "setup"
			_resuming = false
			_emit()
			return
		if _active != port or state.candidatePath != _config.get("path", "") or str(account.get("id", "")) != str(_config.get("connectionId", "")):
			_stop()
			_clear_conversation()
		_config = next_config
		port.activate_account(str(account.get("id", "")))
		_active = port
		state.activeProvider = port.descriptor()
		state.readiness = "ready"
		state.error = null
		state.activeAccountLabel = account.get("label") if port.descriptor().setupKind == "account" else null
		_model_error = null
		state.isLoadingModels = false
		state.models = models
		state.activeModelId = model
		_validate_model()
		_navigate("chat")
		_capture()
	_resuming = false
	_emit()

func _capture() -> Variant:
	if not _opened or not context_source.is_valid():
		state.error = "Host context is unavailable. Reopen AI-front after the host is ready."
		return null
	var result: Variant = context_source.call()
	if not result is Dictionary or not result.get("state") is Dictionary:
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

func _send(text: String, retry: bool = false) -> void:
	if state.screen != "chat" or state.readiness != "ready" or state.isCheckingSetup or state.isWaiting or _active == null or not _opened or state.isChoosingModel:
		return
	if (not state.models.is_empty() or _active.descriptor().get("requiresModel", false)) and state.activeModelId == null:
		state.isChoosingModel = true
		return
	if text.strip_edges().is_empty() or text.to_utf8_buffer().size() > 16384:
		state.error = "Enter a message of at most 16 KiB."
		return
	_last_question = text
	if not retry:
		state.draft = text
		state.messages.append({"role": "user", "text": text, "plainText": text})
		_trim_messages()
	var context: Variant = _capture()
	if context == null:
		_chat_error = state.error
		_chat_retry = true
		state.canRetry = true
		return
	_chat_error = null
	_chat_retry = false
	state.error = null
	state.canRetry = false
	if not retry or state.draft == text:
		state.draft = ""
	state.streamingText = ""
	state.isWaiting = true
	_request_id += 1
	var request: Dictionary = context
	request.merge({"message": text, "history": _history.duplicate(true), "response_format": "plain_text"})
	if state.activeModelId != null:
		request.model = state.activeModelId
	_deadline.start(120.0)
	_active.send_request(_request_id, request)

func _response(port: AIFrontProviderPort, id: int, kind: String, text: String, format: String = "markdown") -> void:
	if port != _active or id != _request_id or not state.isWaiting or not _opened:
		return
	if kind == "delta":
		if (state.streamingText + text).to_utf8_buffer().size() > 65536:
			_active.cancel()
			_response(port, id, "error", "The provider response exceeded its safety limit.")
		else:
			state.streamingText += text
			_emit()
		return
	if kind == "completed":
		text = state.streamingText + text
	state.streamingText = ""
	state.isWaiting = false
	_deadline.stop()
	if kind == "completed" and text.to_utf8_buffer().size() <= 65536:
		var normalized := AIFrontContent.normalize(text, _last_question, format)
		state.messages.append(normalized)
		_history.append({"user": _last_question, "assistant": normalized.text})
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
	return AIFrontContent.normalize(text, question, format).get("text", "")

func _choose_model(id: String) -> void:
	for model in state.models:
		if model.id == id:
			var next_config := _config.duplicate(true)
			next_config.modelId = id
			if not _save(next_config):
				return
			if state.activeModelId != id:
				_stop()
				_clear_conversation()
			_config = next_config
			state.activeModelId = id
			state.isChoosingModel = false
			_model_error = null
			_navigate("chat")
			return
	state.error = "This model is no longer available. Reload the list."

func _stop() -> void:
	if _deadline != null:
		_deadline.stop()
	if _active != null:
		_active.cancel()
	if state.isWaiting and state.draft.is_empty():
		state.draft = _last_question
	state.isWaiting = false
	state.streamingText = ""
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
	state.error = (_model_error if state.isChoosingModel else _chat_error) if screen == "chat" else null
	state.canRetry = _chat_retry if screen == "chat" else false

func _save(config: Dictionary) -> bool:
	if settings_path.is_empty():
		return true
	var temporary := settings_path + ".tmp-" + Crypto.new().generate_random_bytes(8).hex_encode()
	var file := FileAccess.open(temporary, FileAccess.WRITE)
	if file != null:
		file.store_string(JSON.stringify(config))
		file.flush()
		var written := file.get_error() == OK
		file.close()
		if written and DirAccess.rename_absolute(temporary, settings_path) == OK:
			return true
	DirAccess.remove_absolute(temporary)
	state.error = "Could not save your nonsecret provider setup. Check the host's writable settings location. Your previous connection and conversation are preserved."
	return false

func _emit() -> void:
	state_changed.emit(state.duplicate(true))

func shutdown() -> void:
	_opened = false
	_stop()
	for port in ports:
		port.cancel()
	is_running = false

func _exit_tree() -> void:
	shutdown()

func _cancel_setup() -> void:
	if _pending_setup and _candidate != null:
		_candidate.cancel()
	_pending_setup = false
	state.isCheckingSetup = false

func _validate_model() -> void:
	state.activeModelId = _available_model(state.models, state.activeModelId)
	state.isChoosingModel = (not state.models.is_empty() or (_active != null and _active.descriptor().get("requiresModel", false))) and state.activeModelId == null

func _available_model(models: Array, id: Variant) -> Variant:
	for model in models:
		if model.id == id:
			return id
	return null

func _account_disconnected(port: AIFrontProviderPort, ok: bool, warning: String, attempt: int) -> void:
	if port != _active or attempt != _setup_attempt:
		return
	state.isCheckingSetup = false
	if not ok:
		state.error = warning
	elif _save({}):
		_active = null
		_config = {}
		state.activeProvider = null
		state.activeAccountLabel = null
		state.models = []
		_clear_conversation()
		_navigate("providers")
		state.error = warning if not warning.is_empty() else null
	_emit()

func _catalog_received(port: AIFrontProviderPort, connection_id: String, catalog: Array, error: String) -> void:
	if port != _active or connection_id != str(_config.get("connectionId", "")):
		return
	state.isLoadingModels = false
	_model_error = error if not error.is_empty() else null
	if error.is_empty():
		var choosing: bool = state.isChoosingModel
		state.models = catalog
		_validate_model()
		state.isChoosingModel = state.isChoosingModel or choosing
	if state.screen == "chat" and state.isChoosingModel:
		state.error = _model_error
	_emit()
