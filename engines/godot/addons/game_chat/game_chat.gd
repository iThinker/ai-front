@tool
extends Control

## Emitted when the host should supply a fresh JSON-compatible snapshot.
signal context_requested

var provider: GameChatProviderSession
var _context: Variant = null
var _guidance := ""
var _scope := ""
var _approved_scope := ""
var _open := false
var _capturing_preview := false
var _response_bytes := 0
var _history_bytes := 0
var _deadline: Timer
var _revision := 0
var _next_id := 0
var _active_id := 0
var _consent: CheckBox
var _transcript: RichTextLabel
var _input: LineEdit
var _send: Button
var _status: Label
var _scope_view: RichTextLabel

func _ready() -> void:
	if Engine.is_editor_hint():
		return
	_deadline = Timer.new()
	_deadline.one_shot = true
	_deadline.ignore_time_scale = true
	_deadline.process_mode = Node.PROCESS_MODE_ALWAYS
	_deadline.wait_time = 120.0
	_deadline.timeout.connect(_on_timeout)
	add_child(_deadline)
	var box := VBoxContainer.new()
	box.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(box)
	_status = Label.new()
	box.add_child(_status)
	_transcript = RichTextLabel.new()
	_transcript.size_flags_vertical = Control.SIZE_EXPAND_FILL
	box.add_child(_transcript)
	_scope_view = RichTextLabel.new()
	_scope_view.custom_minimum_size.y = 80
	box.add_child(_scope_view)
	_consent = CheckBox.new()
	_consent.text = "Share current game state"
	_consent.toggled.connect(_on_consent_changed)
	box.add_child(_consent)
	_input = LineEdit.new()
	_input.placeholder_text = "Message"
	_input.text_submitted.connect(func(_text: String): send_message())
	box.add_child(_input)
	var row := HBoxContainer.new()
	box.add_child(row)
	_send = Button.new()
	_send.text = "Send"
	_send.pressed.connect(send_message)
	row.add_child(_send)
	var stop := Button.new()
	stop.text = "Stop"
	stop.pressed.connect(cancel)
	row.add_child(stop)
	var review := Button.new()
	review.text = "Review game state"
	review.pressed.connect(refresh_preview)
	row.add_child(review)
	var clear := Button.new()
	clear.text = "Clear chat"
	clear.pressed.connect(clear_history)
	row.add_child(clear)
	_update_status()

## Connects a provider session. The default session is unavailable.
func set_provider(session: GameChatProviderSession) -> void:
	_clear_context()
	if provider != null and provider.event.is_connected(_on_event):
		provider.event.disconnect(_on_event)
	provider = session
	if provider != null:
		provider.event.connect(_on_event)
	_update_status()

## Call when opening the chat; the host should respond to context_requested.
func open_chat() -> void:
	_clear_context()
	_open = true
	visible = true
	refresh_preview()

## Request a local snapshot for review before granting consent.
func refresh_preview() -> void:
	if not _open:
		return
	_clear_context()
	_capturing_preview = true
	context_requested.emit()
	_capturing_preview = false

## Hide the chat, cancel its request, and discard the snapshot and approval.
func close_chat() -> void:
	_open = false
	_clear_context()
	visible = false

func _clear_context() -> void:
	cancel()
	_context = null
	_guidance = ""
	_scope = ""
	_revision += 1
	_revoke_consent()
	_show_scope()

func _revoke_consent() -> void:
	_approved_scope = ""
	if _consent != null:
		_consent.set_pressed_no_signal(false)

## Replace the snapshot after a game-state change. JSON-compatible values only.
func set_context(snapshot: Variant, guidance: String = "") -> bool:
	if not _open or (not _capturing_preview and (_consent == null or not _consent.button_pressed)):
		return false
	if typeof(snapshot) not in [TYPE_DICTIONARY, TYPE_ARRAY] or not _valid_json(snapshot, 0, [16384]):
		_clear_context()
		return false
	var encoded := JSON.stringify(snapshot)
	if encoded.to_utf8_buffer().size() + guidance.to_utf8_buffer().size() > 16384:
		_clear_context()
		return false
	var scope := JSON.stringify([_shape(snapshot), guidance])
	if scope != _scope:
		cancel()
		_revoke_consent()
	_context = JSON.parse_string(encoded)
	_guidance = guidance
	_scope = scope
	_revision += 1
	_show_scope()
	return true

func _show_scope() -> void:
	if _scope_view != null:
		_scope_view.text = "No game state available" if _scope.is_empty() else "State fields and types, then guidance:\n" + _scope

func _shape(value: Variant) -> Variant:
	match typeof(value):
		TYPE_DICTIONARY:
			var fields := {}
			for key in value:
				fields[key] = _shape(value[key])
			return ["object", fields]
		TYPE_ARRAY:
			var items: Array[String] = []
			for item in value:
				var item_shape := JSON.stringify(_shape(item))
				if not items.has(item_shape):
					items.append(item_shape)
			items.sort()
			return ["array", items]
		TYPE_NIL: return "null"
		TYPE_BOOL: return "boolean"
		TYPE_INT, TYPE_FLOAT: return "number"
		TYPE_STRING: return "string"
	return "invalid"

func _valid_json(value: Variant, depth: int, budget: Array) -> bool:
	budget[0] -= 1
	if depth > 8 or budget[0] < 0:
		return false
	match typeof(value):
		TYPE_NIL, TYPE_BOOL, TYPE_INT:
			return true
		TYPE_STRING:
			budget[0] -= value.to_utf8_buffer().size()
			return budget[0] >= 0
		TYPE_FLOAT:
			return is_finite(value)
		TYPE_ARRAY:
			for item in value:
				if not _valid_json(item, depth + 1, budget):
					return false
			return true
		TYPE_DICTIONARY:
			for key in value:
				if typeof(key) != TYPE_STRING:
					return false
				budget[0] -= key.to_utf8_buffer().size()
				if budget[0] < 0 or not _valid_json(value[key], depth + 1, budget):
					return false
			return true
	return false

## Sends the current input using the configured session and consent choice.
func send_message() -> void:
	if not _open or _input == null or _input.text.strip_edges().is_empty():
		return
	if provider == null or not provider.is_available():
		_update_status()
		return
	cancel()
	if _consent.button_pressed:
		var previous_revision := _revision
		context_requested.emit()
		if _revision == previous_revision:
			_clear_context()
		if not _open or not _consent.button_pressed or _context == null:
			_status.text = "Game state changed or could not be refreshed. Review it before sending."
			return
	if not _open or provider == null or not provider.is_available():
		_update_status()
		return
	var message := _input.text
	if message.to_utf8_buffer().size() > 16384 or not _append("You: " + message + "\nAssistant: "):
		_status.text = "Message or chat history limit reached."
		return
	_next_id += 1
	_active_id = _next_id
	_response_bytes = 0
	_deadline.start()
	_input.clear()
	var request := {"message": message, "context_revision": _revision}
	if _consent.button_pressed and _context != null:
		request["context"] = _context.duplicate(true)
		if not _guidance.is_empty():
			request["guidance"] = _guidance
	provider.send(_active_id, request)

func _append(value: String) -> bool:
	var length := value.to_utf8_buffer().size()
	if _history_bytes + length > 262144:
		return false
	_history_bytes += length
	_transcript.append_text(value)
	return true

func _on_timeout() -> void:
	if _active_id != 0:
		cancel()
		_status.text = "Request timed out."

## Clear the displayed transcript and cancel any active request.
func clear_history() -> void:
	cancel()
	_history_bytes = 0
	if _transcript != null:
		_transcript.clear()

## Cancels the active request and ignores any subsequent completion.
func cancel() -> void:
	var old_id := _active_id
	_active_id = 0
	if _deadline != null:
		_deadline.stop()
	if old_id != 0 and provider != null:
		provider.cancel(old_id)

func _on_consent_changed(enabled: bool) -> void:
	cancel()
	if enabled and not _scope.is_empty() and _open:
		_approved_scope = _scope
	else:
		_clear_context()

func _on_event(request_id: int, kind: String, text: String) -> void:
	if not Thread.is_main_thread():
		return
	if request_id != _active_id or request_id == 0:
		return
	if kind not in ["delta", "completed", "error", "cancelled"]:
		return
	_response_bytes += text.to_utf8_buffer().size()
	if _response_bytes > 65536 or not _append(("Error: " if kind == "error" else "") + text + ("\n" if kind in ["completed", "error"] else "")):
		cancel()
		_status.text = "Response or chat history limit reached."
		return
	if kind in ["completed", "error", "cancelled"]:
		_active_id = 0
		_deadline.stop()

func _update_status() -> void:
	if _status == null:
		return
	var available := provider != null and provider.is_available()
	_status.text = "Provider available" if available else "Provider unavailable"
	_send.disabled = not available

func _exit_tree() -> void:
	_open = false
	_clear_context()
