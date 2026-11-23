extends "res://tests/native_test_node.gd"

class MemoryStore extends RefCounted:
	var value := ""
	var held := false
	var fail_write := false
	var acquire_error := OK
	func set_namespace(_name: String) -> Error:
		return OK
	func acquire() -> Error:
		if acquire_error != OK:
			return acquire_error
		if held:
			return ERR_BUSY
		held = true
		return OK
	func release() -> void:
		held = false
	func read() -> Dictionary:
		return {"ok": true, "value": value}
	func write(text: String) -> Error:
		if fail_write:
			return ERR_CANT_CREATE
		value = text
		return OK

class Protocol extends RefCounted:
	var key: CryptoKey
	var jwk: Dictionary
	var requests: Array = []
	var nonce := ""
	var subject := "synthetic-subject"
	var scope := "chatgpt.tokens.use.direct"
	var mode := "success"
	var refreshes := 0
	var token_lifetime := 3600
	var id_lifetime := 3600
	var inference := 0
	var rotation_release := true
	var rotation_started := false
	var on_rotation: Callable
	func jwt(client: String) -> String:
		var header := AIFrontChatGptIdentity.encode(JSON.stringify({"alg": "RS256", "kid": "test"}).to_utf8_buffer())
		var payload := AIFrontChatGptIdentity.encode(JSON.stringify({"iss": "https://auth.openai.com", "aud": client, "sub": subject, "email": "synthetic@example.invalid", "nonce": nonce, "exp": Time.get_unix_time_from_system() + id_lifetime}).to_utf8_buffer())
		var unsigned := header + "." + payload
		return unsigned + "." + AIFrontChatGptIdentity.encode(Crypto.new().sign(HashingContext.HASH_SHA256, unsigned.sha256_buffer(), key))
	func request(tree: SceneTree, method: String, url: String, headers: PackedStringArray, body: String, _cancelled: Callable, on_chunk: Callable = Callable()) -> Dictionary:
		requests.append({"method": method, "url": url, "headers": headers, "body": body})
		await tree.process_frame
		if url.ends_with("/oauth/token"):
			if mode == "revoked":
				return {"status": 400, "body": JSON.stringify({"error": {"code": "invalid_grant"}})}
			if mode == "temporary":
				return {"status": 503, "body": "{}"}
			if body.contains("refresh_token"):
				refreshes += 1
				rotation_started = true
				while not rotation_release:
					await tree.process_frame
				if on_rotation.is_valid():
					on_rotation.call()
			return {"status": 200, "body": JSON.stringify({"access_token": "synthetic-access", "refresh_token": "synthetic-rotated-" + str(refreshes), "id_token": jwt("issued-test"), "scope": scope, "token_type": "Bearer", "expires_in": token_lifetime})}
		if url.ends_with("/jwks.json"):
			return {"status": 503, "body": "{}"} if mode == "jwks-down" else {"status": 200, "body": JSON.stringify({"keys": [jwk]})}
		if url.ends_with("/models"):
			if mode == "models-down":
				return {"status": 503, "body": JSON.stringify({"error": {"code": "subscription_sharing_usage_unavailable"}})}
			return {"status": 200, "body": JSON.stringify({"models": [{"slug": "account-model", "display_name": "Account model", "visibility": "list"}]})}
		if url.ends_with("/responses"):
			inference += 1
			var terminal := {"type": "response.completed"} if mode != "quota" else {"type": "response.failed", "response": {"error": {"code": "subscription_sharing_usage_limit_exceeded", "message": "never expose synthetic diagnostic"}}}
			var stream_body := "data: " + JSON.stringify({"type": "response.output_text.delta", "delta": "Health is 42."}) + "\n\ndata: " + JSON.stringify(terminal) + "\n\n"
			if on_chunk.is_valid():
				on_chunk.call(stream_body.to_utf8_buffer())
			return {"status": 200, "body": stream_body}
		if url.ends_with("/openid-configuration"):
			return {"status": 200, "body": JSON.stringify({"revocation_endpoint": "https://auth.openai.com/revoke"})}
		return {"status": 200, "body": "{}"}

	func prepare() -> void:
		key = Crypto.new().generate_rsa(2048)
		var pem := key.save_to_string(true)
		var encoded := ""
		for line in pem.split("\n"):
			if not line.begins_with("---"):
				encoded += line
		var integers := _integers(Marshalls.base64_to_raw(encoded))
		assert(integers.size() == 2)
		jwk = {"kid": "test", "kty": "RSA", "alg": "RS256", "n": AIFrontChatGptIdentity.encode(integers[0]), "e": AIFrontChatGptIdentity.encode(integers[1])}

	func _integers(data: PackedByteArray) -> Array:
		var integers: Array = []
		var offset := 0
		while offset < data.size():
			var tag := data[offset]
			offset += 1
			var length := data[offset]
			offset += 1
			if length & 128:
				var count := length & 127
				length = 0
				for unused in count:
					length = (length << 8) | data[offset]
					offset += 1
			var bytes := data.slice(offset, offset + length)
			offset += length
			if tag == 2:
				while bytes.size() > 1 and bytes[0] == 0:
					bytes.remove_at(0)
				integers.append(bytes)
			elif tag == 48 or tag == 3:
				integers.append_array(_integers(bytes.slice(1) if tag == 3 else bytes))
		return integers

var provider: AIFrontChatGptProvider
var store := MemoryStore.new()
var protocol := Protocol.new()
var setup: Array = []
var events: Array = []
var disconnects: Array = []
var launch: Dictionary = {}

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var end := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < end, "Protocol journey timed out")
		await process_frame


func _open(url: String) -> Error:
	launch = {}
	for pair in url.substr(url.find("?") + 1).split("&"):
		var parts := pair.split("=", true, 1)
		launch[parts[0].uri_decode()] = parts[1].uri_decode()
	protocol.nonce = launch.nonce
	return OK

func _callback(state_value: String, client := "issued-test") -> void:
	var redirect: String = launch.redirect_uri
	var port := int(redirect.trim_prefix("http://127.0.0.1:").split("/")[0])
	var peer := StreamPeerTCP.new()
	assert(peer.connect_to_host("127.0.0.1", port) == OK)
	while peer.get_status() == StreamPeerTCP.STATUS_CONNECTING:
		peer.poll()
		await process_frame
	assert(peer.get_status() == StreamPeerTCP.STATUS_CONNECTED)
	assert(peer.put_data(("GET /auth/callback?state=" + state_value + "&code=synthetic-code&client_id=" + client + " HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n").to_ascii_buffer()) == OK)
	for frame in 4:
		await process_frame
	peer.disconnect_from_host()

func _expire() -> void:
	var vault: Dictionary = JSON.parse_string(store.value)
	vault.profiles[0].expires = 0
	store.value = JSON.stringify(vault)

func run() -> void:
	protocol.prepare()
	provider = AIFrontChatGptProvider.new()
	provider.application_id = "org.aifront.synthetic.protocol"
	provider.application_name = "Synthetic protocol fixture"
	provider.credential_store = store
	provider.transport = protocol
	provider.browser_open = _open
	provider.setup_checked.connect(func(ok, error, attempt): setup.append({"ok": ok, "error": error, "attempt": attempt}))
	provider.response.connect(func(id, kind, text, format):
		if kind != "delta":
			events.append({"id": id, "kind": kind, "text": text, "format": format}))
	provider.account_disconnected.connect(func(ok, warning, attempt): disconnects.append({"ok": ok, "warning": warning, "attempt": attempt}))
	root.add_child(provider)
	provider.begin_sign_in("", 1)
	await wait_until(func(): return not launch.is_empty())
	assert(launch.client_id == "dynamic_agent_client" and launch.code_challenge_method == "S256")
	assert(not launch.ext_agent_host_id.is_empty())
	await _callback("stale")
	assert(setup.is_empty() and protocol.requests.is_empty())
	await _callback(launch.state)
	await wait_until(func(): return setup.size() == 1)
	assert(setup[0].ok and setup[0].attempt == 1)
	assert(provider.accounts().size() == 1 and provider.current_account().connected)
	var account: String = provider.current_account().id
	provider.activate_account(account)
	var vault: Dictionary = JSON.parse_string(store.value)
	assert(vault.profiles[0].client_id == "issued-test")
	assert(not JSON.stringify(provider.descriptor()).contains("synthetic-access"))
	var valid_jwt := protocol.jwt("issued-test")
	assert(not AIFrontChatGptIdentity.verify(valid_jwt, {"keys": [protocol.jwk]}, "issued-test", protocol.nonce).is_empty())
	assert(AIFrontChatGptIdentity.verify(valid_jwt, {"keys": [protocol.jwk]}, "wrong-client", protocol.nonce).is_empty())
	assert(AIFrontChatGptIdentity.verify(valid_jwt, {"keys": [protocol.jwk]}, "issued-test", "wrong-nonce").is_empty())
	assert(AIFrontChatGptIdentity.verify(valid_jwt, {"keys": [protocol.jwk]}, "issued-test", "", "wrong-subject").is_empty())
	assert(AIFrontChatGptIdentity.object_json('{"sub":"a","sub":"b"}').is_empty())
	var request := {"message": "Health?", "context": {"health": 42}, "guidance": "Read only", "history": [], "model": "account-model"}
	provider.send_request(1, request)
	await wait_until(func(): return events.size() == 1)
	assert(events[0].kind == "completed" and events[0].text.is_empty() and protocol.inference == 1)
	var payload: Dictionary = JSON.parse_string(protocol.requests.back().body)
	assert(payload.store == false and payload.stream and payload.model == "account-model" and not payload.has("tools"))
	protocol.mode = "quota"
	provider.send_request(2, request)
	await wait_until(func(): return events.size() == 2)
	assert(events[1].kind == "error" and events[1].text.contains("Manage usage") and not events[1].text.contains("diagnostic") and protocol.inference == 2)
	assert(not provider.parse_stream("data: {\"type\":\"response.output_text.delta\",\"delta\":\"partial\"}\n\n").ok)
	_expire()
	protocol.mode = "success"
	protocol.on_rotation = func(): provider.cancel()
	provider.send_request(3, request)
	await wait_until(func(): return protocol.refreshes == 1 and not provider._busy)
	assert(events.size() == 2 and protocol.inference == 2)
	vault = JSON.parse_string(store.value)
	assert(vault.profiles[0].refresh_token == "synthetic-rotated-1" and vault.profiles[0].verified)
	protocol.on_rotation = Callable()
	provider.continue_account(account, 2)
	await wait_until(func(): return setup.size() == 2)
	assert(setup[1].ok and protocol.refreshes == 1)
	_expire()
	protocol.mode = "jwks-down"
	provider.continue_account(account, 3)
	await wait_until(func(): return setup.size() == 3)
	assert(not setup[2].ok and protocol.refreshes == 2)
	vault = JSON.parse_string(store.value)
	assert(vault.profiles[0].pending_identity and vault.profiles[0].refresh_token == "synthetic-rotated-2")
	protocol.mode = "success"
	provider.continue_account(account, 4)
	await wait_until(func(): return setup.size() == 4)
	assert(setup[3].ok and protocol.refreshes == 2)
	_expire()
	protocol.mode = "temporary"
	provider.continue_account(account, 5)
	await wait_until(func(): return setup.size() == 5)
	vault = JSON.parse_string(store.value)
	assert(not setup[4].ok and vault.profiles[0].refresh_token == "synthetic-rotated-2")
	protocol.mode = "success"
	vault = JSON.parse_string(store.value)
	vault.profiles[0].expires = Time.get_unix_time_from_system() + 30
	vault.profiles[0].earliest_refresh_at = Time.get_unix_time_from_system() + 600
	store.value = JSON.stringify(vault)
	provider.continue_account(account, 51)
	await wait_until(func(): return setup.size() == 6)
	assert(setup[5].ok and protocol.refreshes == 2)
	_expire()
	provider.continue_account(account, 52)
	await wait_until(func(): return setup.size() == 7)
	assert(not setup[6].ok and setup[6].error.contains("delay") and protocol.refreshes == 2)
	vault = JSON.parse_string(store.value)
	vault.profiles[0].earliest_refresh_at = 0
	store.value = JSON.stringify(vault)
	store.fail_write = true
	provider.continue_account(account, 53)
	await wait_until(func(): return setup.size() == 8)
	assert(not setup[7].ok and store.held and store.acquire() == ERR_BUSY and protocol.refreshes == 3)
	store.fail_write = false
	provider.continue_account(account, 54)
	await wait_until(func(): return setup.size() == 9)
	assert(setup[8].ok and not store.held and protocol.refreshes == 3)
	_expire()
	protocol.token_lifetime = 1
	protocol.id_lifetime = 1
	protocol.mode = "jwks-down"
	provider.continue_account(account, 55)
	await wait_until(func(): return setup.size() == 10)
	assert(not setup[9].ok and protocol.refreshes == 4)
	var wait_for_expiry := Time.get_unix_time_from_system() + 2
	while Time.get_unix_time_from_system() < wait_for_expiry:
		await process_frame
	protocol.token_lifetime = 3600
	protocol.id_lifetime = 3600
	protocol.mode = "success"
	provider.continue_account(account, 56)
	await wait_until(func(): return setup.size() == 11)
	assert(setup[10].ok and protocol.refreshes == 5)
	protocol.scope = "openid profile"
	launch = {}
	provider.begin_sign_in(account, 6)
	await wait_until(func(): return not launch.is_empty())
	assert(launch.client_id == "issued-test")
	await _callback(launch.state)
	await wait_until(func(): return setup.size() == 12)
	assert(not setup[11].ok and setup[11].error.contains("permission") and protocol.inference == 2)
	provider.send_request(4, request)
	await wait_until(func(): return events.size() == 3)
	assert(events[2].kind == "error" and protocol.inference == 2)
	protocol.scope = "chatgpt.tokens.use.direct"
	launch = {}
	provider.begin_sign_in(account, 7)
	await wait_until(func(): return not launch.is_empty())
	assert(launch.prompt == "consent")
	await _callback(launch.state)
	await wait_until(func(): return setup.size() == 13)
	assert(setup[12].ok)
	_expire()
	protocol.mode = "revoked"
	provider.continue_account(account, 8)
	await wait_until(func(): return setup.size() == 14)
	vault = JSON.parse_string(store.value)
	assert(not setup[13].ok and not vault.profiles[0].has("refresh_token") and vault.profiles[0].client_id == "issued-test")
	provider.disconnect_account(account, 9)
	await wait_until(func(): return disconnects.size() == 1)
	assert(disconnects[0].ok and not provider.accounts()[0].connected)
	vault = JSON.parse_string(store.value)
	assert(vault.profiles[0].client_id == "issued-test" and not vault.profiles[0].has("refresh_token"))
	launch = {}
	assert(store.acquire() == OK)
	var setup_count := setup.size()
	provider.begin_sign_in("", 10)
	provider.cancel()
	for frame in 3:
		await process_frame
	assert(setup.size() == setup_count and launch.is_empty() and not provider._busy)
	store.release()
	store.acquire_error = ERR_UNAUTHORIZED
	provider.begin_sign_in("", 11)
	assert(setup.size() == setup_count + 1 and not setup.back().ok and setup.back().error.contains("storage"))
	provider.queue_free()
	await process_frame
	print("Godot direct ChatGPT native protocol/identity/rotation/cancellation checks passed; inference=2")
	quit()
