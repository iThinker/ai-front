extends "res://tests/contract_test.gd"

var evidence := ""

func capture(name: String) -> void:
	await process_frame
	await process_frame
	await RenderingServer.frame_post_draw
	assert(root.get_texture().get_image().save_png(evidence.path_join(name + ".png")) == OK)

func find_composer(node: Node = chat) -> TextEdit:
	for child in node.get_children():
		if child is TextEdit:
			return child
		var found := find_composer(child)
		if found != null:
			return found
	return null

func key(code: Key, shift := false) -> void:
	var event := InputEventKey.new()
	event.keycode = code
	event.pressed = true
	event.shift_pressed = shift
	Input.parse_input_event(event)
	await process_frame
	event.pressed = false
	Input.parse_input_event(event)
	await process_frame

func run() -> void:
	evidence = OS.get_environment("AIFRONT_EVIDENCE")
	assert(not evidence.is_empty())
	DirAccess.make_dir_recursive_absolute(evidence)
	chat = GameChat.new()
	chat.settings_path = "user://native-visual-" + str(OS.get_process_id()) + ".json"
	provider = AIFrontFixtureProvider.new()
	provider.scenario = "error"
	chat.provider_ports.append(provider)
	chat.context_source = func(): return {"state": {"health": 42}, "guidance": "Read-only game state"}
	root.add_child(chat)
	chat.open_chat()
	await capture("providers")
	button("Offline example account").grab_focus()
	await key(KEY_ENTER)
	assert(chat.state.screen == "setup")
	await capture("setup")
	press("Open chat")
	await capture("models")
	press("Example model 1")
	await capture("model-details")
	chat._query = "nothing matches"
	chat._render()
	await capture("models-empty-results")
	press("Clear search")
	press("Use this model")
	var composer := find_composer()
	composer.grab_focus()
	composer.text = "What is my health?"
	await key(KEY_ENTER, true)
	assert(composer.text.contains("\n") and not chat.state.isWaiting)
	await key(KEY_ENTER)
	await wait_until(func(): return not chat.state.isWaiting and chat.state.error != null)
	await capture("chat-error")
	press("Settings")
	assert(button("Retry") == null)
	await capture("settings")
	press("Back")
	await capture("chat-error-return")
	await key(KEY_ESCAPE)
	assert(not chat.visible)
	chat.open_chat()
	assert(chat.visible and not chat.state.draft.is_empty())
	DirAccess.remove_absolute(ProjectSettings.globalize_path(chat.settings_path))
	chat.queue_free()
	await process_frame
	print("Godot windowed keyboard and visual journey passed")
	quit()
