class_name AIFrontChatGptIdentity
extends RefCounted

static func encode(bytes: PackedByteArray) -> String:
	return Marshalls.raw_to_base64(bytes).replace("+", "-").replace("/", "_").trim_suffix("=").trim_suffix("=")

static func decode(value: String) -> PackedByteArray:
	if value.is_empty() or not RegEx.create_from_string("^[A-Za-z0-9_-]+$").search(value):
		return PackedByteArray()
	return Marshalls.base64_to_raw(value.replace("-", "+").replace("_", "/") + "=".repeat((4 - value.length() % 4) % 4))

## Reject duplicate top-level JWT members before the engine JSON parser loses them.
static func object_json(text: String) -> Dictionary:
	var depth := 0
	var in_string := false
	var escaped := false
	var start := 0
	var last := ""
	var names: Dictionary = {}
	for i in text.length():
		var c := text[i]
		if in_string:
			if escaped:
				escaped = false
			elif c == "\\":
				escaped = true
			elif c == '"':
				in_string = false
				last = text.substr(start, i - start + 1)
		elif c == '"':
			in_string = true
			start = i
		elif c == "{" or c == "[":
			depth += 1
		elif c == "}" or c == "]":
			depth -= 1
		elif c == ":" and depth == 1:
			var key: Variant = JSON.parse_string(last)
			if not key is String or names.has(key):
				return {}
			names[key] = true
	var parsed: Variant = JSON.parse_string(text)
	return parsed if parsed is Dictionary else {}

static func verify(jwt: String, keys: Dictionary, client: String, nonce: String = "", subject: String = "", received_at: float = -1, require_nonce: bool = true) -> Dictionary:
	if jwt.length() > 65536:
		return {}
	var parts := jwt.split(".")
	if parts.size() != 3:
		return {}
	var header := object_json(decode(parts[0]).get_string_from_utf8())
	var claims := object_json(decode(parts[1]).get_string_from_utf8())
	var now := received_at if received_at >= 0 else Time.get_unix_time_from_system()
	if header.get("alg") != "RS256" or not header.get("kid") is String or header.has("crit"):
		return {}
	if claims.get("iss") != "https://auth.openai.com" or not claims.get("exp") is float or claims.exp <= now:
		return {}
	if claims.has("nbf") and (not claims.nbf is float or claims.nbf > now):
		return {}
	if claims.has("iat") and (not claims.iat is float or claims.iat > now + 60):
		return {}
	var aud: Variant = claims.get("aud")
	if not (aud == client or (aud is Array and client in aud)):
		return {}
	if (aud is Array and aud.size() > 1 and claims.get("azp") != client) or (claims.has("azp") and claims.azp != client):
		return {}
	if not claims.get("sub") is String or claims.sub.is_empty() or (not nonce.is_empty() and (require_nonce or claims.has("nonce")) and claims.get("nonce") != nonce) or (not subject.is_empty() and claims.sub != subject):
		return {}
	if not keys.get("keys") is Array:
		return {}
	var matching: Array = []
	for key in keys.keys:
		if key is Dictionary and key.get("kid") == header.kid and key.get("kty") == "RSA" and key.get("alg", "RS256") == "RS256" and key.get("use", "sig") == "sig":
			matching.append(key)
	if matching.size() != 1:
		return {}
	var key := CryptoKey.new()
	if key.load_from_string(_pem(matching[0]), true) != OK:
		return {}
	var digest := (parts[0] + "." + parts[1]).sha256_buffer()
	return claims if Crypto.new().verify(HashingContext.HASH_SHA256, digest, decode(parts[2]), key) else {}

static func _der(tag: int, bytes: PackedByteArray) -> PackedByteArray:
	var size := bytes.size()
	var length := PackedByteArray()
	if size < 128:
		length.append(size)
	else:
		while size > 0:
			length.insert(0, size & 255)
			size >>= 8
		length.insert(0, 128 | length.size())
	return PackedByteArray([tag]) + length + bytes

static func _integer(bytes: PackedByteArray) -> PackedByteArray:
	if bytes.is_empty():
		return PackedByteArray()
	if bytes[0] & 128:
		bytes.insert(0, 0)
	return _der(2, bytes)

static func _pem(jwk: Dictionary) -> String:
	var modulus := decode(str(jwk.get("n", "")))
	var exponent := decode(str(jwk.get("e", "")))
	if modulus.size() < 256 or modulus.size() > 1024 or exponent.is_empty() or exponent.size() > 8:
		return ""
	var rsa := _der(48, _integer(modulus) + _integer(exponent))
	var algorithm := PackedByteArray([48, 13, 6, 9, 42, 134, 72, 134, 247, 13, 1, 1, 1, 5, 0])
	var encoded := Marshalls.raw_to_base64(_der(48, algorithm + _der(3, PackedByteArray([0]) + rsa)))
	var lines := ""
	for offset in range(0, encoded.length(), 64):
		lines += encoded.substr(offset, 64) + "\n"
	return "-----BEGIN PUBLIC KEY-----\n" + lines + "-----END PUBLIC KEY-----\n"
