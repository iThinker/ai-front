extends "res://tests/native_test_node.gd"

const Fixture := preload("res://tests/chatgpt_test.gd")
class Hybrid extends RefCounted:
	var native := AIFrontChatGptHttp.new()
	var protocol := Fixture.Protocol.new()
	func request(tree: SceneTree, method: String, url: String, headers: PackedStringArray, body: String, cancelled: Callable, on_chunk: Callable = Callable()) -> Dictionary:
		if url.ends_with("/responses"):
			return await native.request(tree, method, url, headers, body, cancelled, on_chunk)
		return await protocol.request(tree, method, url, headers, body, cancelled, on_chunk)

var provider: AIFrontChatGptProvider
var server := TCPServer.new()
var transport := Hybrid.new()
var events: Array = []
var count := 0
var phase := ""
var peer: StreamPeerTCP
var hold := true

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Native HTTP fixture timed out")
		await process_frame

func chunk(bytes: PackedByteArray) -> void:
	assert(peer.put_data(("%x\r\n" % bytes.size()).to_ascii_buffer() + bytes + "\r\n".to_ascii_buffer()) == OK)

func serve() -> void:
	await wait_until(func(): return server.is_connection_available())
	peer = server.take_connection()
	var request := ""
	while not request.contains("\r\n\r\n"):
		peer.poll()
		if peer.get_available_bytes() > 0:
			request += peer.get_data(peer.get_available_bytes())[1].get_string_from_utf8()
		await process_frame
	assert(request.begins_with("POST /v1/responses HTTP/1.1"))
	count += 1
	peer.put_data("HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nTransfer-Encoding: chunked\r\nConnection: keep-alive\r\n\r\n".to_ascii_buffer())
	var delta := ("data: " + JSON.stringify({"type": "response.output_text.delta", "delta": "Héalth 42 🐱"}) + "\r\n\r\n").to_utf8_buffer()
	var split := 0
	for index in delta.size():
		if delta[index] == 195:
			split = index + 1
			break
	assert(split > 0)
	chunk(delta.slice(0, split))
	for frame in 3:
		await process_frame
	assert(events.is_empty(), "Split UTF8/SSE must not emit partial characters or lines")
	chunk(delta.slice(split))
	await wait_until(func(): return events.size() == 1)
	assert(events[0].kind == "delta" and events[0].text == "Héalth 42 🐱")
	assert(peer.get_status() == StreamPeerTCP.STATUS_CONNECTED, "Delta must arrive before stream connection completes")
	phase = "delta-open"
	while hold:
		await process_frame
	if phase == "cancel":
		return
	var terminal := {"type": "response.completed"} if phase == "complete" else {"type": "response.failed", "response": {"error": {"code": "subscription_sharing_usage_limit_exceeded", "message": "private diagnostic"}}}
	chunk(("data: " + JSON.stringify(terminal) + "\n\n").to_utf8_buffer())
	# The fixture deliberately leaves the connection and chunked body open.

func run() -> void:
	assert(server.listen(0, "127.0.0.1") == OK)
	transport.native.connect_client = func(client: HTTPClient, _host: String): return client.connect_to_host("127.0.0.1", server.get_local_port())
	provider = AIFrontChatGptProvider.new()
	provider.application_id = "org.aifront.synthetic.transport"
	provider.application_name = "Native transport fixture"
	var store := Fixture.MemoryStore.new()
	store.value = JSON.stringify({"host_id": "urn:uuid:00000000-0000-4000-8000-000000000000", "profiles": [{"id": "transport", "client_id": "issued-test", "subject": "synthetic", "scope": "chatgpt.tokens.use.direct", "verified": true, "access_token": "synthetic-access", "expires": Time.get_unix_time_from_system() + 3600}]})
	provider.credential_store = store
	provider.transport = transport
	root.add_child(provider)
	provider.activate_account("transport")
	provider.response.connect(func(id, kind, text, _format): events.append({"id": id, "kind": kind, "text": text}))
	var request := {"message": "Health?", "context": {"health": 42}, "history": [], "model": "account-model"}
	for index in 3:
		events.clear()
		phase = ""
		hold = true
		serve()
		provider.send_request(index + 1, request)
		await wait_until(func(): return phase == "delta-open")
		if index == 1:
			phase = "cancel"
			provider.cancel()
			hold = false
			for frame in 6:
				await process_frame
			assert(events.size() == 1, "Cancelled stream must not emit a stale terminal")
		else:
			phase = "complete" if index == 0 else "fail"
			hold = false
			await wait_until(func(): return events.size() == 2)
			assert(events[1].kind == ("completed" if index == 0 else "error"))
			if index == 2:
				assert(events[1].text.contains("Manage usage") and not events[1].text.contains("diagnostic"))
		peer.disconnect_from_host()
	assert(count == 3 and transport.protocol.inference == 0)
	var parser := AIFrontChatGptStream.new()
	parser.safe_error = AIFrontChatGptProvider._error
	assert(not parser.feed(PackedByteArray([100, 97, 116, 97, 58, 32, 192, 175, 10])))
	assert(not parser.finish().ok)
	server.stop()
	provider.queue_free()
	await process_frame
	print("Godot actual HTTPClient incremental UTF8/SSE/open-stream cancellation passed; inference=3")
	quit()
