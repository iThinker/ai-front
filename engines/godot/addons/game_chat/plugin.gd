@tool
extends EditorPlugin

func _enter_tree() -> void:
	add_custom_type("GameChat", "Control", preload("game_chat.gd"), null)

func _exit_tree() -> void:
	remove_custom_type("GameChat")
