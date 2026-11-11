extends SceneTree

var port: AIFrontCodexProvider
var ready := false
var checked := false
var setup_error := ""
var result := ""
var kind := ""

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 25000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Windows native provider process timed out")
		await process_frame

func run() -> void:
	assert(OS.get_name() == "Windows")
	var executable := OS.get_environment("AIFRONT_CODEX_FIXTURE")
	assert(executable.is_absolute_path() and FileAccess.file_exists(executable))
	port = AIFrontCodexProvider.new()
	root.add_child(port)
	port.setup_checked.connect(func(success, error, _attempt): ready = success; setup_error = error; checked = true)
	port.response.connect(func(_id, event_kind, text, _format): kind = event_kind; result = text)
	OS.set_environment("AIFRONT_UNSAFE_TEST", "must-not-inherit")
	port.check_setup(executable, 1)
	await wait_until(func(): return checked)
	if not ready:
		print("Fixture-only readiness phase: ", port._phase, "; error: ", setup_error, "; stdout: ", port._output.left(4000), "; diagnostic: ", port._errors.left(4000))
	assert(ready, "Windows Codex fixture readiness failed: " + setup_error)
	port.send_request(1, {"message": "What is my health?", "context": {"health": 42}, "guidance": "Read-only", "history": []})
	await wait_until(func(): return not kind.is_empty())
	assert(kind == "completed" and result == "Health is 42", result)
	assert(port.process_id == -1 and port._directory.is_empty())
	port._launch(["--sleep"], "send")
	var pid := port.process_id
	var workspace := port._directory
	assert(pid > 0)
	await create_timer(1.0).timeout
	port.cancel()
	assert(port.process_id == -1 and not DirAccess.dir_exists_absolute(workspace))
	assert(not OS.is_process_running(pid))
	OS.unset_environment("AIFRONT_UNSAFE_TEST")
	port.queue_free()
	await process_frame
	print("Godot Windows native Codex process/environment/cancellation checks passed")
	quit()
