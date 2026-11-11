extends SceneTree

class OtherProvider extends AIFrontFixtureProvider:
	func descriptor() -> Dictionary:
		var result := super.descriptor()
		result.id = "other-fixture"
		result.name = "Another offline account"
		return result

func _initialize() -> void:
	call_deferred("run")

func run() -> void:
	var presenter := AIFrontPresenter.new()
	var provider := AIFrontFixtureProvider.new()
	var other := OtherProvider.new()
	presenter.ports.assign([provider, other])
	var directory := ProjectSettings.globalize_path("user://settings-failure-" + str(OS.get_process_id()))
	assert(DirAccess.make_dir_absolute(directory) == OK)
	var saved_path := directory.path_join("settings.json")
	presenter.settings_path = saved_path
	presenter.context_source = func(): return {"state": {"health": 42}}
	root.add_child(presenter)
	presenter.command("open")
	presenter.command("select", {"providerId": "fixture"})
	presenter.command("continue-account", {"accountId": "offline-example"})
	presenter.command("choose-model", {"modelId": "example-0"})
	presenter.command("send", {"text": "Establish an offline conversation"})
	while presenter.state.isWaiting:
		await process_frame
	presenter.command("draft", {"text": "Keep this unsent work"})
	var config := presenter._config.duplicate(true)
	var messages: Array = presenter.state.messages.duplicate(true)
	var history := presenter._history.duplicate(true)
	var stored := FileAccess.get_file_as_string(saved_path)
	presenter.settings_path = directory
	presenter.command("change-model")
	presenter.command("choose-model", {"modelId": "example-1"})
	assert(presenter.state.error != null and presenter.state.isChoosingModel)
	assert(presenter.state.activeModelId == "example-0" and presenter._config == config)
	presenter.command("select", {"providerId": "other-fixture"})
	presenter.command("continue-account", {"accountId": "offline-example"})
	assert(presenter.state.screen == "setup" and presenter.state.error != null)
	assert(presenter.state.activeProvider.id == "fixture" and presenter._config == config)
	presenter.command("settings")
	presenter.command("disconnect")
	assert(presenter.state.screen == "settings" and presenter.state.error != null)
	assert(presenter.state.activeProvider.id == "fixture" and presenter._config == config)
	assert(presenter.state.messages == messages and presenter._history == history)
	assert(presenter.state.draft == "Keep this unsent work")
	assert(FileAccess.get_file_as_string(saved_path) == stored)
	for name in DirAccess.open(directory.get_base_dir()).get_files():
		assert(not name.begins_with(directory.get_file() + ".tmp-"))
	presenter.settings_path = saved_path
	presenter.command("choose-model", {"modelId": "example-0"})
	assert(presenter.state.screen == "chat" and presenter.state.error == null)
	assert(presenter.state.messages == messages and presenter._history == history)
	assert(provider.requests.size() == 1 and other.requests.is_empty())
	presenter.settings_path = ""
	presenter.command("disconnect")
	assert(presenter.state.screen == "providers" and presenter._config.is_empty())
	presenter.queue_free()
	await process_frame
	DirAccess.remove_absolute(saved_path)
	DirAccess.remove_absolute(directory)
	print("Godot atomic settings failure/recovery preserves configuration and work without extra Send")
	quit()
