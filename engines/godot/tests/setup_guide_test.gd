extends "res://tests/contract_test.gd"

func command_texts() -> Array[String]:
	var result: Array[String] = []
	for child in chat._body.get_children():
		if child.has_meta("command"):
			result.append(str(child.get_meta("command")))
	return result

func edit_path(value: String) -> void:
	for child in chat._body.get_children():
		if child is LineEdit and child.get_meta("focus_key", "") == "path":
			child.text = value
			child.text_changed.emit(value)
			return
	assert(false, "Client file location is missing")

func capture(name: String) -> void:
	if DisplayServer.get_name() == "headless":
		return
	await process_frame
	await RenderingServer.frame_post_draw
	var evidence := OS.get_environment("AIFRONT_EVIDENCE")
	if not evidence.is_empty():
		DirAccess.make_dir_recursive_absolute(evidence)
		root.get_texture().get_image().save_png(evidence.path_join(name + ".png"))

func run() -> void:
	var sign_in: Dictionary = AIFrontSetupGuide.codex(false).steps[1]
	var home_path := OS.get_environment("USERPROFILE" if OS.get_name() == "Windows" else "HOME").path_join("My Client/codex")
	assert(AIFrontSetupGuide.expand_path(AIFrontSetupGuide.display_path(home_path)) == home_path)
	assert(AIFrontSetupGuide.command(sign_in, "", false).is_empty())
	assert(AIFrontSetupGuide.command(sign_in, "/Users/example/Library/My Codex/codex", false, "/Users/example") == "~/'Library/My Codex/codex' 'login'")
	assert(AIFrontSetupGuide.command(sign_in, "/opt/Owner's Codex/codex", false, "/Users/example") == "'/opt/Owner'\\''s Codex/codex' 'login'")
	assert(AIFrontSetupGuide.command(sign_in, "C:\\Tools\\Owner's Codex\\codex.exe", true, "C:\\Users\\Example") == "& 'C:\\Tools\\Owner''s Codex\\codex.exe' 'login'")
	assert(AIFrontSetupGuide.command(sign_in, "C:\\Users\\Example\\My Codex\\codex.exe", true, "C:\\Users\\Example") == "& ($HOME + '\\My Codex\\codex.exe') 'login'")
	chat = GameChat.new()
	chat.settings_path = "user://setup-guide-" + str(OS.get_process_id()) + ".json"
	chat.context_source = func(): return {"state": {"health": 42}}
	root.add_child(chat)
	chat.open_chat()
	press("Codex · your ChatGPT login")
	await capture("detected-client")
	edit_path("")
	chat._guide_open = true
	chat._render()
	assert(button("Check and continue").disabled)
	assert(button("Copy install command") != null and button("Copy sign-in command") == null)
	await capture("missing-client")
	var path := OS.get_temp_dir().path_join("AI-front owner's custom client-" + str(OS.get_process_id()))
	var file := FileAccess.open(path, FileAccess.WRITE)
	file.store_string("This offline test file must never be executed.")
	file.close()
	edit_path(path)
	assert(button("Copy sign-in command") != null)
	var expected := AIFrontSetupGuide.command(sign_in, path, false)
	assert(expected in command_texts())
	await capture("custom-client-guide")
	var scroll: ScrollContainer = chat._body.get_parent()
	for child in chat._body.get_children():
		if child is Label and child.text.begins_with("2. "):
			scroll.scroll_vertical = int(child.position.y)
			await capture("sign-in-command")
		if child is Label and child.text == "Find the client’s location (optional)":
			scroll.scroll_vertical = int(child.position.y)
			await capture("optional-location")
	if DisplayServer.get_name() != "headless":
		var previous_clipboard := DisplayServer.clipboard_get()
		press("Copy sign-in command")
		assert(DisplayServer.clipboard_get() == expected)
		DisplayServer.clipboard_set(previous_clipboard)
	assert(chat.state.readiness == "needsSetup" and not chat.state.isCheckingSetup)
	edit_path("")
	assert(button("Copy sign-in command") == null, "An edited-away path must not leave a stale sign-in command")
	DirAccess.remove_absolute(path)
	chat.queue_free()
	await process_frame
	print("Godot native setup guide, quoted paths, current-field commands and copy-only flow passed")
	quit()
