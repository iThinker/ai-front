extends Control

var chat: GameChat
var health := 75
var context_captures := 0

func _ready() -> void:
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
	if OS.has_environment("AIFRONT_FIXTURE"):
		var fixture := preload("res://example/fixture_provider.gd").new()
		fixture.scenario = OS.get_environment("AIFRONT_FIXTURE")
		chat.provider_ports.append(fixture)
	if OS.has_environment("AIFRONT_EXPORT_QA") or OS.has_environment("AIFRONT_LIVE_QA"):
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
