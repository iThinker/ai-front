class_name AIFrontChatGptStream
extends RefCounted

var delta_received: Callable
var safe_error: Callable
var done := false
var error := ""
var text := ""
var _line := PackedByteArray()
var _data := ""
var _total := 0

## Receives raw native HTTP bytes; UTF-8 is decoded only after a complete SSE line.
func feed(bytes: PackedByteArray) -> bool:
	if done:
		return false
	_total += bytes.size()
	if _total > 4194304:
		return _fail("ChatGPT's response exceeded the supported size.")
	for byte in bytes:
		if byte == 10:
			if not _line.is_empty() and _line[-1] == 13:
				_line.resize(_line.size() - 1)
			if not _valid_utf8(_line):
				return _fail("ChatGPT returned unreadable response text. Retry explicitly.")
			var line := _line.get_string_from_utf8()
			_line.clear()
			if not _parse_line(line):
				return false
		else:
			_line.append(byte)
			if _line.size() > 262144:
				return _fail("ChatGPT's response exceeded the supported size.")
	return not done

func _parse_line(line: String) -> bool:
	if line.begins_with("data:"):
		_data += line.substr(5).trim_prefix(" ") + "\n"
		if _data.to_utf8_buffer().size() > 262144:
			return _fail("ChatGPT's response exceeded the supported size.")
	elif line.is_empty() and not _data.is_empty():
		var event: Variant = JSON.parse_string(_data)
		_data = ""
		if not event is Dictionary:
			return _fail("ChatGPT returned an unreadable response. Retry explicitly.")
		match event.get("type", ""):
			"response.output_text.delta", "response.refusal.delta":
				if not event.get("delta") is String:
					return _fail("ChatGPT returned an unreadable response. Retry explicitly.")
				var delta: String = event.delta
				text += delta
				if text.to_utf8_buffer().size() > 65536:
					return _fail("ChatGPT's response exceeded the supported size.")
				if delta_received.is_valid():
					delta_received.call(delta)
			"response.completed":
				var result: Variant = event.get("response", {})
				if not result is Dictionary or result.get("status", "completed") != "completed":
					return _fail(safe_error.call(0, result) if result is Dictionary else "ChatGPT returned an unreadable response. Retry explicitly.")
				done = true
				return false
			"response.failed", "response.incomplete", "error":
				var result: Variant = event.get("response", event)
				return _fail(safe_error.call(0, result) if result is Dictionary else "ChatGPT could not complete the response. Retry explicitly.")
	return true

func finish() -> Dictionary:
	return {"ok": done and error.is_empty(), "text": text if done and error.is_empty() else error if not error.is_empty() else "ChatGPT's response was interrupted. Retry explicitly."}

func _fail(message: String) -> bool:
	error = message
	done = true
	return false

static func _valid_utf8(bytes: PackedByteArray) -> bool:
	var index := 0
	while index < bytes.size():
		var first := bytes[index]
		var count := 0
		var scalar := 0
		var minimum := 0
		if first <= 127:
			index += 1
			continue
		elif first >= 194 and first <= 223:
			count = 1
			scalar = first & 31
			minimum = 128
		elif first >= 224 and first <= 239:
			count = 2
			scalar = first & 15
			minimum = 2048
		elif first >= 240 and first <= 244:
			count = 3
			scalar = first & 7
			minimum = 65536
		else:
			return false
		if index + count >= bytes.size():
			return false
		for next in range(index + 1, index + count + 1):
			if bytes[next] < 128 or bytes[next] > 191:
				return false
			scalar = (scalar << 6) | (bytes[next] & 63)
		if scalar < minimum or scalar > 1114111 or (scalar >= 55296 and scalar <= 57343):
			return false
		index += count + 1
	return true
