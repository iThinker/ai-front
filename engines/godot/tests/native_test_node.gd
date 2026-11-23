extends Node

signal process_frame
var root: Window:
	get: return get_tree().root

func _ready() -> void:
	get_tree().process_frame.connect(_frame)
	_initialize()

func _initialize() -> void:
	pass

func _frame() -> void:
	process_frame.emit()

func quit(code: int = 0) -> void:
	get_tree().quit(code)
