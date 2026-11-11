extends SceneTree

class OtherProvider extends AIFrontFixtureProvider:
	func descriptor() -> Dictionary:
		var result := super.descriptor()
		result.id = "other-fixture"
		result.name = "Another offline account"
		return result

class PathProvider extends AIFrontProviderPort:
	var executable := ""
	var checked_paths: Array[String] = []
	var used_paths: Array[String] = []
	var requests: Array[Dictionary] = []
	func descriptor() -> Dictionary:
		return {"id": "path-spy", "name": "Offline path spy", "setupKind": "executable", "links": []}
	func check_setup(path: String, attempt: int = 0) -> void:
		executable = path
		checked_paths.append(path)
		setup_checked.emit(true, "", attempt)
	func send_request(id: int, request: Dictionary) -> void:
		used_paths.append(executable)
		requests.append(request.duplicate(true))
		response.emit(id, "completed", "The committed route was used.", "plain_text")

func _initialize() -> void:
	call_deferred("run")

func run() -> void:
	var presenter := AIFrontPresenter.new()
	var provider := AIFrontFixtureProvider.new()
	var other := OtherProvider.new()
	var path_provider := PathProvider.new()
	presenter.ports.assign([provider, other, path_provider])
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
	presenter.command("select", {"providerId": "path-spy"})
	presenter.command("confirm", {"path": "/approved/old-client"})
	presenter.command("settings")
	presenter.command("configure-provider")
	presenter.settings_path = directory
	presenter.command("confirm", {"path": "/pending/replacement-client"})
	assert(presenter.state.screen == "setup" and presenter.state.error != null)
	assert(presenter._config.path == "/approved/old-client")
	assert(path_provider.checked_paths == ["/approved/old-client", "/pending/replacement-client", "/approved/old-client"])
	assert(path_provider.executable == "/approved/old-client")
	presenter.command("back")
	presenter.command("back")
	assert(presenter.state.screen == "chat")
	presenter.command("send", {"text": "Verify the committed route"})
	assert(path_provider.used_paths == ["/approved/old-client"])
	assert(not JSON.stringify(path_provider.requests[0]).contains("/approved/"))
	assert(not JSON.stringify(path_provider.requests[0]).contains("/pending/"))
	presenter.queue_free()
	await process_frame
	DirAccess.remove_absolute(saved_path)
	DirAccess.remove_absolute(directory)
	print("Godot atomic settings failure/recovery preserves configuration and work without extra Send")
	quit()
