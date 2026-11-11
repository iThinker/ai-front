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

func _press(label: String) -> void:
	var control := _button(label, chat)
	assert(control != null, label)
	control.pressed.emit()

func _capture(name: String) -> void:
	await get_tree().process_frame
	await RenderingServer.frame_post_draw
	assert(get_viewport().get_texture().get_image().save_png(evidence.path_join(name + ".png")) == OK)

func run(view: GameChat) -> void:
	chat = view
	evidence = OS.get_environment("AIFRONT_EXPORT_QA")
	DirAccess.make_dir_recursive_absolute(evidence)
	assert(chat.state.screen == "providers")
	await _capture("providers")
	_press("Offline example account")
	await _capture("setup")
	_press("Open chat")
	_press("Example model 1")
	await _capture("model-details")
	_press("Use this model")
	chat.presenter.command("send", {"text": "What is my health?"})
	var deadline := Time.get_ticks_msec() + 10000
	while chat.state.isWaiting:
		assert(Time.get_ticks_msec() < deadline)
		await get_tree().process_frame
	assert(chat.state.error != null and _button("Retry", chat) != null)
	await _capture("chat-error")
	_press("Settings")
	assert(chat.state.error == null and _button("Retry", chat) == null)
	await _capture("settings")
	_press("Back")
	assert(_button("Retry", chat) != null and not chat.state.draft.is_empty())
	chat.close_chat()
	assert(not chat.visible)
	chat.open_chat()
	assert(chat.visible and not chat.state.draft.is_empty())
	DirAccess.remove_absolute(ProjectSettings.globalize_path(chat.settings_path))
	print("Godot exported native player journey passed")
	get_tree().quit()
