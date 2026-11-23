extends "res://tests/native_test_node.gd"

const Fixture := preload("res://tests/chatgpt_test.gd")
var chat: GameChat
var provider: AIFrontChatGptProvider
var protocol := Fixture.Protocol.new()
var store := Fixture.MemoryStore.new()
var evidence := ""
var captures := 0
var launch: Dictionary = {}

func _initialize() -> void:
	call_deferred("run")

func button(label: String, node: Node = chat) -> Button:
	for child in node.get_children():
		if child is Button and child.text == label:
			return child
		var found := button(label, child)
		if found != null:
			return found
	return null

func press(label: String) -> void:
	var control := button(label)
	assert(control != null, label)
	control.pressed.emit()

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Native ChatGPT UI journey timed out")
		await process_frame

func count_text(text: String, node: Node = chat) -> int:
	var count := 0
	for child in node.get_children():
		if (child is Label or child is Button) and child.text == text:
			count += 1
		count += count_text(text, child)
	return count

func capture(name: String) -> void:
	if chat.state.screen in ["chat", "settings"] and chat.state.readiness == "ready":
		assert(count_text("Using ChatGPT plan") == 1 and count_text("Manage usage") == 1)
	else:
		assert(count_text("Using ChatGPT plan") == 0)
	if evidence.is_empty():
		return
	await process_frame
	await process_frame
	await RenderingServer.frame_post_draw
	assert(root.get_texture().get_image().save_png(evidence.path_join(name + ".png")) == OK)

func key(code: Key) -> void:
	var event := InputEventKey.new()
	event.keycode = code
	event.pressed = true
	Input.parse_input_event(event)
	await process_frame
	event = event.duplicate()
	event.pressed = false
	Input.parse_input_event(event)
	await process_frame

func _open(url: String) -> Error:
	launch = {}
	for pair in url.substr(url.find("?") + 1).split("&"):
		var parts := pair.split("=", true, 1)
		launch[parts[0].uri_decode()] = parts[1].uri_decode()
	protocol.nonce = launch.nonce
	call_deferred("_callback")
	return OK

func _callback() -> void:
	var peer := StreamPeerTCP.new()
	var port := int(str(launch.redirect_uri).trim_prefix("http://127.0.0.1:").split("/")[0])
	assert(peer.connect_to_host("127.0.0.1", port) == OK)
	while peer.get_status() == StreamPeerTCP.STATUS_CONNECTING:
		peer.poll()
		await process_frame
	peer.put_data(("GET /auth/callback?state=" + str(launch.state) + "&code=synthetic-code&client_id=issued-test HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n").to_ascii_buffer())
	for frame in 4:
		await process_frame
	peer.disconnect_from_host()

func run() -> void:
	evidence = OS.get_environment("AIFRONT_EVIDENCE")
	if not evidence.is_empty():
		DirAccess.make_dir_recursive_absolute(evidence)
	protocol.prepare()
	provider = AIFrontChatGptProvider.new()
	provider.application_id = "org.aifront.synthetic.ui"
	provider.application_name = "Synthetic Native UI Fixture"
	provider.credential_store = store
	provider.transport = protocol
	provider.browser_open = _open
	chat = GameChat.new()
	chat.provider_ports.append(provider)
	chat.settings_path = "user://direct-qa-" + str(OS.get_process_id()) + ".json"
	chat.context_source = func():
		captures += 1
		return {"state": {"health": 42}, "guidance": "Read-only synthetic state"}
	root.add_child(chat)
	chat.open_chat()
	await capture("providers")
	button("ChatGPT").grab_focus()
	await key(KEY_ENTER)
	assert(chat.state.screen == "setup")
	await capture("setup")
	button("Continue with ChatGPT").grab_focus()
	await key(KEY_ENTER)
	await wait_until(func(): return chat.state.screen == "chat")
	assert(chat.state.isChoosingModel and protocol.inference == 0)
	press("Account model")
	await capture("models")
	press("Use this model")
	press("Settings")
	press("Change model")
	protocol.mode = "models-down"
	press("Reload models")
	press("Settings")
	await wait_until(func(): return not chat.state.isLoadingModels)
	assert(chat.state.screen == "settings" and chat.state.error == null and protocol.inference == 0)
	press("Change model")
	assert(chat.state.error.contains("temporarily"))
	protocol.mode = "success"
	press("Reload models")
	await wait_until(func(): return not chat.state.isLoadingModels)
	assert(chat.state.error == null and chat.state.models.size() == 1)
	press("Back")
	chat.presenter.command("draft", {"text": "Preserved native account draft"})
	press("Settings")
	await capture("settings")
	press("Manage account or client")
	await capture("saved-account")
	press("Open chat")
	await wait_until(func(): return chat.state.screen == "chat")
	assert(chat.state.draft == "Preserved native account draft" and protocol.inference == 0)
	var first: String = provider._account_id
	press("Settings")
	press("Manage account or client")
	protocol.subject = "synthetic-second"
	var saved_settings: String = chat.presenter.settings_path
	chat.presenter.settings_path = saved_settings + ".missing/settings.json"
	press("Use another account")
	await wait_until(func(): return not chat.state.isCheckingSetup and chat.state.error != null)
	assert(provider._account_id == first and chat.state.draft == "Preserved native account draft")
	await capture("settings-save-error")
	var scroll: ScrollContainer = chat._body.get_parent()
	scroll.scroll_vertical = int(scroll.get_v_scroll_bar().max_value)
	await capture("settings-save-error-bottom")
	scroll.scroll_vertical = 0
	chat.presenter.settings_path = saved_settings
	chat.presenter.command("continue-account", {"accountId": provider.accounts()[1].id})
	await wait_until(func(): return chat.state.screen == "chat")
	assert(provider._account_id != first and chat.state.draft == "Preserved native account draft" and chat.state.messages.is_empty())
	if chat.state.isChoosingModel:
		press("Account model")
		press("Use this model")
	protocol.mode = "quota"
	chat.presenter.command("send", {"text": "What is my health?"})
	await wait_until(func(): return not chat.state.isWaiting)
	assert(protocol.inference == 1 and chat.state.error.contains("Manage usage") and chat.state.streamingText.is_empty() and chat.state.messages.size() == 1)
	await capture("quota-error")
	press("Settings")
	assert(button("Retry") == null)
	await capture("settings-after-error")
	press("Back")
	assert(button("Retry") != null and chat.state.draft == "What is my health?")
	press("Settings")
	press("Manage account or client")
	await capture("two-accounts")
	var first_button := button("Open chat")
	first_button.grab_focus()
	await key(KEY_ENTER)
	await wait_until(func(): return chat.state.screen == "chat")
	assert(provider._account_id == first and chat.state.draft == "What is my health?" and chat.state.messages.is_empty())
	assert(protocol.inference == 1)
	var resumed_provider := AIFrontChatGptProvider.new()
	resumed_provider.application_id = provider.application_id
	resumed_provider.application_name = provider.application_name
	resumed_provider.credential_store = store
	resumed_provider.transport = protocol
	resumed_provider.browser_open = func(_url):
		assert(false, "Saved setup must resume without a browser")
		return FAILED
	var resumed := GameChat.new()
	resumed.provider_ports.append(resumed_provider)
	resumed.settings_path = chat.settings_path
	resumed.context_source = chat.context_source
	root.add_child(resumed)
	resumed.open_chat()
	await wait_until(func(): return resumed.state.screen == "chat" and not resumed.state.isCheckingSetup)
	assert(resumed_provider._account_id == first and resumed.state.activeModelId == "account-model" and protocol.inference == 1)
	resumed.queue_free()
	await process_frame
	press("Settings")
	press("Sign out this account")
	await wait_until(func(): return chat.state.screen == "providers")
	var accounts := provider.accounts()
	assert(accounts.size() == 2 and not accounts[0].connected and accounts[1].connected)
	assert(not JSON.stringify(chat.state).contains("synthetic-access") and not FileAccess.get_file_as_string(chat.settings_path).contains("synthetic-access"))
	DirAccess.remove_absolute(ProjectSettings.globalize_path(chat.settings_path))
	chat.queue_free()
	await process_frame
	print("Godot direct ChatGPT native UI/accounts/drafts/keyboard journey passed; inference=1")
	quit()
