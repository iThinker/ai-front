class_name AIFrontContent
extends RefCounted

const ENTITIES := {"&amp;": "&", "&lt;": "<", "&gt;": ">", "&quot;": '"', "&#39;": "'"}

## Normalizes bounded assistant content for native rich or literal plain rendering.
static func normalize(text: String, question: String, format: String = "markdown") -> Dictionary:
	if text.to_utf8_buffer().size() > 65536:
		return {}
	var trimmed := text.strip_edges()
	if format not in ["markdown", "plain_text"]:
		format = "plain_text"
	var link_prefix := RegEx.new()
	link_prefix.compile("^\\[[^\\]\\n]*\\]\\(")
	if trimmed.begins_with("{") or trimmed.begins_with("[") and link_prefix.search(trimmed) == null:
		var explicit := RegEx.new()
		explicit.compile("(?i)\\b(json|code|schema|literal|verbatim)\\b|```")
		if format == "markdown" and explicit.search(question) == null:
			var envelope := RegEx.new()
			envelope.compile('^\\s*\\{\\s*"response"\\s*:\\s*("(?:[^"\\\\]|\\\\.)*")\\s*\\}\\s*$')
			var matched := envelope.search(text)
			if matched != null:
				var parser := JSON.new()
				if parser.parse(matched.get_string(1)) == OK and parser.data is String:
					text = parser.data
					return _message(text, "markdown", _plain(text))
		return _message(text, "plain_text", text)
	return _message(text, format, _plain(text) if format == "markdown" else text)

static func _message(text: String, format: String, plain: String) -> Dictionary:
	return {"role": "assistant", "text": text, "format": format, "plainText": plain}

static func _replace(text: String, pattern: String, replacement: String) -> String:
	var expression := RegEx.new()
	expression.compile(pattern)
	return expression.sub(text, replacement, true)

static func _plain(text: String) -> String:
	var lines := PackedStringArray()
	var fence := ""
	for line in text.split("\n"):
		var stripped := line.strip_edges()
		if stripped.begins_with("```") or stripped.begins_with("~~~"):
			var marker := stripped.substr(0, 3)
			if fence.is_empty():
				fence = marker
				continue
			if fence == marker:
				fence = ""
				continue
		if not fence.is_empty():
			lines.append(line)
			continue
		if RegEx.create_from_string("^ {0,3}#{1,6}[ \\t]+").search(line) != null:
			line = _replace(line, "^ {0,3}#{1,6}[ \\t]+", "")
			line = _replace(line, "[ \\t]+#+[ \\t]*$", "")
		line = _replace(line, "^([ \\t]*)[-+*][ \\t]+", "$1• ")
		line = _replace(line, "^ {0,3}>[ \\t]?", "")
		lines.append(_inline(line))
	return "\n".join(lines).strip_edges()

static func _inline(text: String) -> String:
	var code := RegEx.new()
	code.compile("`([^`]+)`")
	var output := ""
	var offset := 0
	for matched in code.search_all(text):
		output += _ordinary_inline(text.substr(offset, matched.get_start() - offset))
		output += matched.get_string(1)
		offset = matched.get_end()
	return output + _ordinary_inline(text.substr(offset))

static func _ordinary_inline(text: String) -> String:
	text = _replace(text, "!?\\[([^\\]]*)\\]\\((https?://[^\\s)]+)\\)", "$1 ($2)")
	text = _replace(text, "!?\\[([^\\]]*)\\]\\([^)]*\\)", "$1")
	text = _replace(text, "(\\*\\*|__)(?=\\S)(.+?)(?<=\\S)\\1", "$2")
	text = _replace(text, "(?<![a-zA-Z0-9])([*_])(?=\\S)(.+?)(?<=\\S)\\1(?![a-zA-Z0-9])", "$2")
	for entity in ENTITIES:
		text = text.replace(entity, ENTITIES[entity])
	return text
