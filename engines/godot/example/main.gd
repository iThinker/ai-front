extends Control

func _ready() -> void:
	var layout := VBoxContainer.new()
	layout.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(layout)
	var label := Label.new()
	label.text = "Offline demo fixture — no account or AI service"
	layout.add_child(label)
	var chat = preload("res://addons/game_chat/game_chat.gd").new()
	chat.size_flags_vertical = Control.SIZE_EXPAND_FILL
	layout.add_child(chat)
	chat.context_requested.connect(func(): chat.set_context({"level": 1, "health": 75}))
	chat.set_provider(preload("res://example/fixture_provider.gd").new())
	chat.open_chat()
