extends SceneTree

func _initialize() -> void:
	root.add_child(preload("res://native/store_export_test.gd").new())
