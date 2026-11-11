extends Control

var chat: GameChat
var health := 75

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
	chat.context_source = func(): return {"state": {"application": "Godot AI-front example", "level": 1, "health": health}, "guidance": "Explain this game's read-only state. You cannot change the game."}
	add_child(chat)
	chat.open_chat()
