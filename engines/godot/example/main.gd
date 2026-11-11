extends Control

var chat: GameChat
var health := 75

func _ready() -> void:
	chat = preload("res://addons/game_chat/game_chat.gd").new()
	chat.runtime_path = OS.get_environment("AIFRONT_RUNTIME")
	if chat.runtime_path.is_empty() and not OS.has_feature("standalone"):
		chat.runtime_path = ProjectSettings.globalize_path("res://../../.local/engine-runtime/osx-arm64/AIFront.EngineWorker")
	chat.fixture = OS.get_environment("AIFRONT_FIXTURE")
	chat.context_source = func(): return {"state": {"application": "Godot AI-front example", "level": 1, "health": health}, "guidance": "Explain this game's read-only state. You cannot change the game."}
	add_child(chat)
	chat.open_chat()
