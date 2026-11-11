extends SceneTree

var chat: GameChat
var provider: AIFrontFixtureProvider
var health := 75
var captures := 0
var valid_context := true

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
	var target := button(label)
	assert(target != null, "Missing native button: " + label)
	target.pressed.emit()

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Timed out waiting for native journey")
		await process_frame

func run() -> void:
	chat = GameChat.new()
	chat.settings_path = "user://native-contract-" + str(OS.get_process_id()) + ".json"
	provider = AIFrontFixtureProvider.new()
	chat.provider_ports.append(provider)
	chat.context_source = func():
		captures += 1
		return {"state": {"health": health}, "guidance": "Read-only game state"} if valid_context else null
	root.add_child(chat)
	assert(not chat.visible, "A newly added overlay must not intercept the game before open")
	chat.open_chat()
	assert(chat.state.screen == "providers")
	press("Offline example account")
	assert(chat.state.screen == "setup")
	press("Open chat")
	assert(chat.state.isChoosingModel)
	assert(captures == 1)
	press("Example model 1")
	press("Use this model")
	assert(chat.state.screen == "chat" and not chat.state.isChoosingModel)
	provider = chat.presenter.ports[0]
	chat.presenter.command("draft", {"text": "preserved draft"})
	press("Settings")
	assert(chat.state.screen == "settings")
	press("Choose provider")
	press("Offline example account")
	assert(chat.state.screen == "chat" and chat.state.draft == "preserved draft")
	assert(captures == 1 and provider.requests.is_empty())
	health = 42
	chat.presenter.command("send", {"text": "What is my health?"})
	assert(chat.state.isWaiting)
	await wait_until(func(): return not chat.state.isWaiting)
	assert(provider.requests.size() == 1 and provider.requests[0].context.health == 42)
	assert(chat.state.messages.back().plainText.contains("42"))
	assert(chat.state.messages.back().plainText.contains("<script>"))
	assert(not chat.state.messages.back().plainText.begins_with("{"))
	valid_context = false
	chat.presenter.command("send", {"text": "preserve failed capture"})
	assert(provider.requests.size() == 1 and chat.state.draft == "preserve failed capture")
	valid_context = true
	provider.scenario = "error"
	chat.presenter.command("send", {"text": "fail once"})
	await wait_until(func(): return not chat.state.isWaiting)
	assert(button("Retry") != null)
	press("Settings")
	assert(button("Retry") == null and chat.state.error == null)
	press("Back")
	assert(button("Retry") != null)
	provider.scenario = "success"
	press("Retry")
	await wait_until(func(): return not chat.state.isWaiting)
	assert(provider.requests.size() == 3)
	provider.scenario = "slow"
	chat.presenter.command("send", {"text": "stop me"})
	var active_id: int = chat.presenter._request_id
	var before_open := captures
	chat.open_chat()
	assert(chat.state.isWaiting and captures == before_open and provider.cancelled == 0)
	press("Stop")
	assert(provider.cancelled == 1 and not chat.state.isWaiting and chat.state.draft == "stop me")
	provider.response.emit(active_id, "completed", "LATE CALLBACK MUST BE IGNORED", "plain_text")
	assert(not JSON.stringify(chat.state.messages).contains("LATE CALLBACK"))
	chat.presenter.command("send", {"text": "close me"})
	chat.close_chat()
	assert(provider.cancelled == 2 and not chat.visible)
	var before := captures
	chat.open_chat()
	assert(chat.state.draft == "close me" and captures == before + 1)
	provider.scenario = "invalidsetup"
	chat.close_chat()
	chat.open_chat()
	assert(chat.state.screen == "setup" and chat.state.readiness == "needsSetup")
	var requests_before: int = provider.requests.size()
	chat.presenter.command("send", {"text": "must not send with invalid setup"})
	assert(provider.requests.size() == requests_before)
	press("Reconnect")
	assert(chat.state.screen == "chat" and chat.state.readiness == "ready")
	assert(chat.presenter._normalize('{"response":"Hello"}', "Tell me") == "Hello")
	assert(chat.presenter._normalize('{"response":"Hello"}', "Give JSON") == '{"response":"Hello"}')
	assert(chat.presenter._normalize('{"health":42}', "Tell me") == '{"health":42}')
	DirAccess.remove_absolute(ProjectSettings.globalize_path(chat.settings_path))
	chat.queue_free()
	await process_frame
	print("Godot native account/model/context/recovery/lifecycle journey passed")
	quit()
