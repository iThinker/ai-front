extends Control

var chat: GameChat
var health := 75
var context_captures := 0

func _ready() -> void:
	var direct_qa := OS.get_environment("AIFRONT_CHATGPT_QA")
	if not direct_qa.is_empty():
		var routes := {"protocol": "tests/chatgpt_test.gd", "transport": "tests/chatgpt_transport_test.gd", "teardown": "tests/chatgpt_teardown_test.gd", "ui": "tests/chatgpt_ui_test.gd", "store": "native/store_export_test.gd", "keychain": "tests/chatgpt_keychain_test.gd"}
		var route := str(routes.get(direct_qa, ""))
		var runner: Script = load("res://" + route) if not route.is_empty() else null
		if runner == null:
			get_tree().quit(2)
			return
		add_child(runner.new())
		return
	var game := Label.new()
	game.text = "Example game · health 75 · level 1"
	game.position = Vector2(24, 24)
	add_child(game)
	var launcher := Button.new()
	launcher.text = "Open AI-front"
	launcher.position = Vector2(24, 70)
	launcher.pressed.connect(func(): chat.open_chat())
	add_child(launcher)
	chat = preload("res://addons/game_chat/game_chat.gd").new()
	chat.application_id = "org.aifront.godot.example"
	chat.application_name = "AI-front Godot Example"
	if OS.has_environment("AIFRONT_FIXTURE"):
		var fixture := preload("res://example/fixture_provider.gd").new()
		fixture.scenario = OS.get_environment("AIFRONT_FIXTURE")
		chat.provider_ports.append(fixture)
	if OS.has_environment("AIFRONT_ISOLATED_QA") or OS.has_environment("AIFRONT_EXPORT_QA") or OS.has_environment("AIFRONT_LIVE_QA"):
		chat.settings_path = "user://export-qa-" + str(OS.get_process_id()) + ".json"
	chat.context_source = _capture_context
	add_child(chat)
	chat.open_chat()
	var test_script := "res://tests/live_journey.gd" if OS.has_environment("AIFRONT_LIVE_QA") else "res://tests/export_journey.gd" if OS.has_environment("AIFRONT_EXPORT_QA") else ""
	if not test_script.is_empty():
		var qualification: Script = load(test_script)
		if qualification != null:
			var runner: Node = qualification.new()
			add_child(runner)
			if OS.has_environment("AIFRONT_LIVE_QA"):
				runner.run(chat, self)
			else:
				runner.run(chat)

func _capture_context() -> Dictionary:
	context_captures += 1
	var application := "Godot AI-front Windows example" if OS.get_name() == "Windows" else "Godot AI-front native example"
	return {"state": {"application": application, "level": 1, "health": health}, "guidance": "Explain this game's read-only state. You cannot change the game."}
