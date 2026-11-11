extends SceneTree

var port: AIFrontCodexProvider
var setup_done := false
var setup_ready := false
var result := ""
var result_kind := ""
var temp := ""

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 15000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Native provider process timed out")
		await process_frame

func run() -> void:
	temp = OS.get_temp_dir().path_join("aifront-mock-" + str(OS.get_process_id()))
	DirAccess.make_dir_absolute(temp)
	var path := temp.path_join("codex")
	var script := FileAccess.open(path, FileAccess.WRITE)
	script.store_string("""#!/bin/sh
case "$1" in
  --sleep) sleep 30 & echo $! > child-pid; wait;;
  --version) echo 'codex-cli 1.0.0';;
  exec) echo '--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable';;
  login) echo 'Logged in using ChatGPT';;
  -a)
    test -z "$OPENAI_API_KEY" || exit 11
    test -z "$AIFRONT_UNSAFE_TEST" || exit 12
    test "$2" = never || exit 13
    test "$3" = exec || exit 14
    cat > captured-input
    test -s captured-input || exit 15
    echo '{"type":"thread.started"}'
    echo '{"type":"turn.started"}'
    echo '{"type":"item.completed","item":{"type":"agent_message","text":"Health is 42"}}'
    echo '{"type":"turn.completed"}'
    rm captured-input
    ;;
  *) exit 21;;
esac
""")
	script.close()
	assert(OS.execute("/bin/chmod", ["700", path]) == 0)
	OS.set_environment("AIFRONT_UNSAFE_TEST", "must-not-inherit")
	port = AIFrontCodexProvider.new()
	root.add_child(port)
	port.setup_checked.connect(func(ready, _error, _attempt): setup_done = true; setup_ready = ready)
	port.response.connect(func(_id, kind, text, _format): result_kind = kind; result = text)
	port.check_setup(path)
	await wait_until(func(): return setup_done)
	assert(setup_ready)
	port.send_request(1, {"message": "What is my health?", "context": {"health": 42}, "guidance": "Read-only", "history": []})
	await wait_until(func(): return not result_kind.is_empty())
	assert(result_kind == "completed" and result == "Health is 42", result)
	assert(port.process_id == -1 and port._directory.is_empty())
	assert(not port._event('{"type":"item.completed","item":{"type":"command_execution"}}'))
	# Cancel a real child while it is still alive, then reject late completion.
	port._launch(["--sleep"], "send")
	var pid := port.process_id
	var workspace := port._directory
	assert(pid > 0)
	await wait_until(func(): return FileAccess.file_exists(workspace.path_join("child-pid")))
	var child_pid := FileAccess.get_file_as_string(workspace.path_join("child-pid")).strip_edges()
	DirAccess.remove_absolute(workspace.path_join("child-pid"))
	port.cancel()
	assert(port.process_id == -1 and not DirAccess.dir_exists_absolute(workspace))
	var status: Array = []
	OS.execute("/bin/ps", ["-p", child_pid, "-o", "stat="], status)
	assert(str(status[0]).strip_edges().is_empty() or str(status[0]).strip_edges().begins_with("Z"), "Provider child survived cancellation")
	OS.unset_environment("AIFRONT_UNSAFE_TEST")
	DirAccess.remove_absolute(path)
	DirAccess.remove_absolute(temp)
	port.queue_free()
	await process_frame
	print("Godot native Codex process/readiness/environment/isolation/lifecycle checks passed")
	quit()
