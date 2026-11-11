class_name AIFrontRuntimeClient
extends Node

signal state_changed(state: Dictionary)
signal failed(message: String)
signal command_finished(id: String, error: Variant)

var context_source: Callable
var process_id := -1
var _pipe: FileAccess
var _stderr: FileAccess
var _buffer := PackedByteArray()
var _sequence := 0
var _closing := false
var _started_at := 0
var _ready_received := false

func start(executable: String, arguments: PackedStringArray) -> bool:
	if process_id > 0:
		return true
	var process := OS.execute_with_pipe(executable, arguments, false)
	if process.is_empty():
		failed.emit("AI-front runtime could not start. Check the host runtime installation.")
		return false
	process_id = process.pid
	_pipe = process.stdio
	_stderr = process.stderr
	_started_at = Time.get_ticks_msec()
	set_process(true)
	return true

func command(action: String, fields: Dictionary = {}) -> String:
	_sequence += 1
	var id := str(_sequence)
	var packet := fields.duplicate()
	packet.merge({"type": "command", "id": id, "command": action}, true)
	_write(packet)
	return id

func _write(packet: Dictionary) -> void:
	if _pipe != null:
		_pipe.store_buffer((JSON.stringify(packet) + "\n").to_utf8_buffer())
		_pipe.flush()

func _process(_delta: float) -> void:
	if _pipe == null:
		return
	var chunk := _pipe.get_buffer(65536)
	if not chunk.is_empty():
		_buffer.append_array(chunk)
		if _buffer.size() > 4194304:
			failed.emit("AI-front runtime response exceeded its safety limit.")
			shutdown()
			return
		var newline := _buffer.find(10)
		while newline >= 0:
			var line := _buffer.slice(0, newline).get_string_from_utf8()
			_buffer = _buffer.slice(newline + 1)
			_receive(line)
			newline = _buffer.find(10)
	if _stderr != null:
		_stderr.get_buffer(8192)
	if not _closing and not OS.is_process_running(process_id):
		failed.emit("AI-front runtime stopped. Close and reopen AI-front to reconnect; your saved setup is preserved.")
		shutdown()
	elif not _ready_received and Time.get_ticks_msec() - _started_at > 20000:
		failed.emit("AI-front runtime did not become ready. Check its installation and reopen AI-front.")
		shutdown()

func _receive(line: String) -> void:
	var packet: Variant = JSON.parse_string(line)
	if not packet is Dictionary:
		failed.emit("AI-front runtime returned an invalid response.")
		return
	match packet.get("type", ""):
		"ready":
			if packet.get("protocolVersion") != 1:
				failed.emit("AI-front runtime version is incompatible with this addon.")
				shutdown()
				return
			_ready_received = true
			state_changed.emit(packet.state)
		"state":
			state_changed.emit(packet.state)
		"capture":
			var response := {"type": "context", "captureId": packet.captureId}
			if not context_source.is_valid():
				response.error = "Host context is unavailable."
			else:
				var context: Variant = context_source.call()
				if not context is Dictionary or not context.get("state") is Dictionary and not context.get("state") is Array:
					response.error = "Host context capture failed."
				else:
					response.json = JSON.stringify(context.state)
					response.guidance = str(context.get("guidance", ""))
					if response.json.to_utf8_buffer().size() + response.guidance.to_utf8_buffer().size() > 16384:
						response = {"type": "context", "captureId": packet.captureId, "error": "Host context exceeds 16 KiB."}
			_write(response)
		"result":
			command_finished.emit(str(packet.id), packet.get("error"))

func shutdown() -> void:
	_closing = true
	if _pipe != null:
		command("shutdown")
		_pipe.close()
		_pipe = null
	if _stderr != null:
		_stderr.close()
		_stderr = null
	if process_id > 0 and OS.is_process_running(process_id):
		OS.kill(process_id)
	process_id = -1
	set_process(false)

func _exit_tree() -> void:
	shutdown()
