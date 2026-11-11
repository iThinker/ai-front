extends Node

var chat: GameChat
var evidence := ""

func _button(label: String, node: Node) -> Button:
	for child in node.get_children():
		if child is Button and child.text == label:
			return child
		var found := _button(label, child)
		if found != null:
			return found
	return null

func _wait(predicate: Callable, seconds: int) -> bool:
	var deadline := Time.get_ticks_msec() + seconds * 1000
	while not predicate.call():
		if Time.get_ticks_msec() > deadline:
			return false
		await get_tree().process_frame
	return true

func run(view: GameChat, host: Node) -> void:
	chat = view
	evidence = OS.get_environment("AIFRONT_LIVE_QA")
	DirAccess.make_dir_recursive_absolute(evidence)
	_button("Codex · your ChatGPT login", chat).pressed.emit()
	_button("Check provider setup", chat).pressed.emit()
	var setup_completed: bool = await _wait(func(): return not chat.state.isCheckingSetup, 20)
	if not setup_completed or chat.state.screen != "chat" or chat.state.readiness != "ready":
		_save({"sends": 0, "success": false, "stage": "setup", "error": chat.state.error})
		get_tree().quit(1)
		return
	assert(host.health == 75 and host.context_captures == 1)
	host.health = 42
	var question := "What application and health value are in the supplied context? Answer one short sentence."
	chat.presenter.command("draft", {"text": question})
	# Refresh the native composer from the preserved presenter draft before clicking Send.
	chat._render()
	_save({"sends": 1, "success": false, "stage": "sending", "prompt": question, "openHealth": 75, "sendHealth": 42})
	_button("Send", chat).pressed.emit()
	var completed: bool = await _wait(func(): return not chat.state.isWaiting, 130)
	var reply := ""
	for message in chat.state.messages:
		if message.role == "assistant":
			reply = message.plainText
	var success: bool = completed and reply.contains("42") and reply.to_lower().contains("godot") and host.context_captures == 2
	_save({"sends": 1, "success": success, "route": "official Codex CLI / existing ChatGPT login", "prompt": question, "contextCaptures": host.context_captures, "openHealth": 75, "sendHealth": 42, "reply": reply, "error": chat.state.error})
	if DisplayServer.get_name() != "headless":
		await get_tree().process_frame
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png(evidence.path_join("reply.png"))
	DirAccess.remove_absolute(ProjectSettings.globalize_path(chat.settings_path))
	print("Godot exported native Codex live journey success: ", success)
	get_tree().quit(0 if success else 1)

func _save(result: Dictionary) -> void:
	var output := FileAccess.open(evidence.path_join("result.json"), FileAccess.WRITE)
	output.store_string(JSON.stringify(result, "  "))
