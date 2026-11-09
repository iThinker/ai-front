extends SceneTree

class TestSession extends GameChatProviderSession:
	var requests: Array = []
	var cancelled: Array = []
	func is_available() -> bool:
		return true
	func send(id: int, request: Dictionary) -> void:
		requests.append([id, request])
	func cancel(id: int) -> void:
		cancelled.append(id)

func _initialize() -> void:
	call_deferred("run")

func run() -> void:
	var chat = preload("res://addons/game_chat/game_chat.gd").new()
	root.add_child(chat)
	var session := TestSession.new()
	chat.set_provider(session)
	var live := {"health": 75}
	var calls := [0]
	var provide := [true]
	chat.context_requested.connect(func():
		calls[0] += 1
		if provide[0]: chat.set_context(live, "Game terms")
	)
	chat.open_chat()
	assert(calls[0] == 1 and chat._context.health == 75)
	chat._input.text = "without context"
	chat.send_message()
	assert(calls[0] == 1 and not session.requests[0][1].has("context"))
	chat._consent.button_pressed = true
	chat._input.text = "with context"
	chat.send_message()
	assert(calls[0] == 2 and session.requests[1][1].context.health == 75)
	var captured_revision: int = session.requests[1][1].context_revision
	live.health = 60
	assert(chat.set_context(live, "Game terms"))
	assert(chat._consent.button_pressed and chat._revision > captured_revision)
	session.event.emit(2, "completed", "finished after update")
	assert(chat._transcript.get_parsed_text().contains("finished after update"))
	chat._input.text = "scope change"
	live["mana"] = 10
	chat.send_message()
	assert(session.requests.size() == 2 and not chat._consent.button_pressed)
	assert(chat._status.text.contains("Review"))
	chat._consent.button_pressed = true
	chat._consent.button_pressed = false
	assert(chat._context == null and not chat.set_context(live, "Game terms"))
	chat._input.text = "off again"
	var before: int = calls[0]
	chat.send_message()
	assert(calls[0] == before and not session.requests[2][1].has("context"))
	chat.refresh_preview()
	chat._consent.button_pressed = true
	provide[0] = false
	chat._input.text = "missing refresh"
	chat.send_message()
	assert(session.requests.size() == 3 and chat._context == null and not chat._consent.button_pressed)
	provide[0] = true
	chat.refresh_preview()
	chat._consent.button_pressed = true
	chat._input.text = "overflow"
	chat.send_message()
	session.event.emit(4, "delta", "x".repeat(65537))
	assert(session.cancelled.has(4) and chat._status.text.contains("limit"))
	chat._input.text = "timeout"
	chat.send_message()
	chat._on_timeout()
	assert(session.cancelled.has(5) and chat._status.text.contains("timed out"))
	session.event.emit(5, "completed", "stale")
	assert(not chat._transcript.get_parsed_text().contains("stale"))
	chat._input.text = "pending scope"
	chat.send_message()
	var worker := Thread.new()
	worker.start(func(): chat._on_event(6, "completed", "worker event"))
	worker.wait_to_finish()
	assert(chat._active_id == 6 and not chat._transcript.get_parsed_text().contains("worker event"))
	live["armor"] = 1
	assert(chat.set_context(live, "Game terms"))
	assert(session.cancelled.has(6) and not chat._consent.button_pressed)
	session.event.emit(6, "completed", "late scope result")
	assert(not chat._transcript.get_parsed_text().contains("late scope result"))
	assert(not chat._append("x".repeat(262145)))
	chat.clear_history()
	assert(chat._history_bytes == 0 and chat._transcript.get_parsed_text().is_empty())
	assert(chat._deadline.ignore_time_scale and chat._deadline.process_mode == Node.PROCESS_MODE_ALWAYS)
	var prior_calls: int = calls[0]
	chat.set_provider(TestSession.new())
	assert(calls[0] == prior_calls and chat._context == null)
	chat.close_chat()
	assert(not chat.set_context(live) and chat._context == null)
	chat.queue_free()
	print("Game Chat Godot contract checks passed")
	quit()
