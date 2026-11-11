extends SceneTree

class DelayedPort extends AIFrontProviderPort:
	var attempts: Array[int] = []
	var requests := 0
	func descriptor() -> Dictionary:
		return {"id": "delayed", "name": "Delayed setup fixture", "setupKind": "executable", "links": []}
	func check_setup(_path: String, attempt: int = 0) -> void:
		attempts.append(attempt)
	func send_request(_id: int, _request: Dictionary) -> void:
		requests += 1

func _initialize() -> void:
	call_deferred("run")

func run() -> void:
	var presenter := AIFrontPresenter.new()
	var port := DelayedPort.new()
	presenter.ports.append(port)
	presenter.context_source = func(): return {"state": {"health": 42}}
	root.add_child(presenter)
	presenter.command("open")
	presenter.command("select", {"providerId": "delayed"})
	presenter.command("confirm", {"path": "/example/first"})
	var first: int = port.attempts.back()
	presenter.command("back")
	presenter.command("select", {"providerId": "delayed"})
	presenter.command("confirm", {"path": "/example/first"})
	var second: int = port.attempts.back()
	port.setup_checked.emit(true, "", first)
	assert(presenter.state.activeProvider == null and presenter.state.isCheckingSetup)
	port.setup_checked.emit(true, "", second)
	assert(presenter.state.screen == "chat")
	presenter.command("send", {"text": "first"})
	var id := presenter._request_id
	port.response.emit(id, "error", "Recoverable fixture error", "plain_text")
	var count: int = presenter.state.messages.size()
	presenter.command("retry")
	assert(presenter.state.messages.size() == count and port.requests == 2)
	port.response.emit(presenter._request_id, "completed", "Done", "markdown")
	presenter.command("send", {"text": "deadline"})
	presenter._deadline.timeout.emit()
	assert(not presenter.state.isWaiting and presenter.state.canRetry)
	presenter.command("settings")
	presenter.command("send", {"text": "must not send outside Chat"})
	assert(port.requests == 3)
	presenter.command("configure-provider")
	presenter.command("confirm", {"path": "/example/second"})
	port.setup_checked.emit(true, "", port.attempts.back())
	assert(presenter.state.messages.is_empty() and presenter._history.is_empty())
	presenter.context_source = func(): return null
	presenter.command("send", {"text": "capture failure question"})
	assert(presenter.state.canRetry and presenter.state.draft == "capture failure question")
	var message_count: int = presenter.state.messages.size()
	var request_count := port.requests
	presenter.context_source = func(): return {"state": {"health": 42}}
	presenter.command("retry")
	assert(port.requests == request_count + 1 and presenter.state.messages.size() == message_count)
	port.response.emit(presenter._request_id, "completed", "Recovered", "plain_text")
	var fixtures_path := ProjectSettings.globalize_path("res://../../tests/fixtures/aifront-scenarios.json")
	var fixtures: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(fixtures_path))
	for fixture in fixtures.normalization:
		var content := AIFrontContent.normalize(fixture.input, fixture.userMessage, fixture.format)
		assert(content.text == fixture.expectedText, fixture.id)
		assert(content.plainText.strip_edges() == fixture.expectedPlainText.strip_edges(), fixture.id + ": " + content.plainText)
	for fixture in fixtures.context:
		var parser := JSON.new()
		var parsed := parser.parse(fixture.json)
		var value: Variant = parser.data if parsed == OK else null
		if fixture.id == "duplicate-fields":
			# The native public port accepts typed objects, not raw JSON strings.
			value = fixture.json
		var guidance: String = fixture.guidance
		if fixture.has("guidanceRepeat"):
			guidance = "x".repeat(int(fixture.guidanceRepeat))
		presenter.context_source = func(): return {"state": value, "guidance": guidance}
		assert((presenter._capture() != null) == fixture.accepted, fixture.id)
	assert(AIFrontContent.normalize("# Learn C#", "Help").plainText == "Learn C#")
	assert(presenter._normalize('{"response":"a","response":"b"}', "Help") == '{"response":"a","response":"b"}')
	presenter.queue_free()
	await process_frame
	print("Godot shared content/context and setup/retry/path lifecycle conformance passed")
	quit()
