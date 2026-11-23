extends "res://tests/native_test_node.gd"

const Fixture := preload("res://tests/chatgpt_test.gd")

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Teardown persistence timed out")
		await process_frame

func _provider(store: RefCounted, protocol: RefCounted) -> AIFrontChatGptProvider:
	var port := AIFrontChatGptProvider.new()
	port.application_id = "org.aifront.synthetic.teardown"
	port.application_name = "Synthetic scene teardown"
	port.credential_store = store
	port.transport = protocol
	root.add_child(port)
	port.activate_account("teardown")
	return port

func teardown(write_failure: bool) -> void:
	var store := Fixture.MemoryStore.new()
	var protocol := Fixture.Protocol.new()
	protocol.prepare()
	protocol.nonce = "synthetic-original-nonce"
	protocol.rotation_release = false
	store.value = JSON.stringify({"host_id": "urn:uuid:00000000-0000-4000-8000-000000000000", "profiles": [{"id": "teardown", "client_id": "issued-test", "subject": protocol.subject, "nonce": protocol.nonce, "scope": "chatgpt.tokens.use.direct", "verified": true, "access_token": "synthetic-old-access", "refresh_token": "synthetic-initial-refresh", "expires": 0}]})
	var provider := _provider(store, protocol)
	var events: Array = []
	provider.response.connect(func(id, kind, text, _format): events.append({"id": id, "kind": kind, "text": text}))
	var lifetime: WeakRef = weakref(provider._runtime)
	provider.send_request(1, {"message": "Synthetic", "context": {}, "history": [], "model": "account-model"})
	await wait_until(func(): return protocol.rotation_started)
	provider.queue_free()
	await process_frame
	assert(not is_instance_valid(provider) and lifetime.get_ref() != null and store.held)
	store.fail_write = write_failure
	protocol.rotation_release = true
	if write_failure:
		await wait_until(func(): return not lifetime.get_ref()._pending_vault.is_empty())
		assert(store.held and store.acquire() == ERR_BUSY)
		store.fail_write = false
	await wait_until(func():
		var vault: Dictionary = JSON.parse_string(store.value)
		return vault.profiles[0].get("refresh_token") == "synthetic-rotated-1" and not store.held
	)
	assert(events.is_empty() and protocol.inference == 0)
	for frame in 3:
		await process_frame
	assert(lifetime.get_ref() == null, "Finished detached work must release its runtime")
	var resumed := _provider(store, protocol)
	var setup: Array = []
	resumed.setup_checked.connect(func(ok, _error, _attempt): setup.append(ok))
	resumed.continue_account("teardown", 2)
	await wait_until(func(): return not setup.is_empty())
	assert(setup[0] and protocol.refreshes == 1 and protocol.inference == 0)
	resumed.queue_free()
	await process_frame

func run() -> void:
	await teardown(false)
	await teardown(true)
	print("Godot scene teardown persisted rotation/failed-write retry and released detached runtime; inference=0")
	quit()
