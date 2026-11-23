extends "res://tests/native_test_node.gd"

const Fixture := preload("res://tests/chatgpt_test.gd")

func _initialize() -> void:
	call_deferred("run")

func wait_until(predicate: Callable) -> void:
	var deadline := Time.get_ticks_msec() + 10000
	while not predicate.call():
		assert(Time.get_ticks_msec() < deadline, "Protected provider journey timed out")
		await process_frame

func run() -> void:
	assert(ClassDB.class_exists("AIFrontCredentialStore"))
	var app_id := "org.aifront.synthetic.provider." + Crypto.new().generate_random_bytes(16).hex_encode()
	var store: Object = ClassDB.instantiate("AIFrontCredentialStore")
	assert(store.set_namespace(app_id) == OK and store.acquire() == OK)
	assert(store.write(JSON.stringify({"host_id": "urn:uuid:00000000-0000-4000-8000-000000000000", "profiles": [{"id": "native-profile", "client_id": "issued-test", "subject": "synthetic-subject", "nonce": "synthetic-nonce", "scope": "chatgpt.tokens.use.direct", "verified": true, "access_token": "synthetic-old-access", "refresh_token": "synthetic-old-refresh", "expires": 0}]})) == OK)
	store.release()
	var protocol := Fixture.Protocol.new()
	protocol.prepare()
	protocol.nonce = "synthetic-nonce"
	var provider := AIFrontChatGptProvider.new()
	provider.application_id = app_id
	provider.application_name = "Synthetic protected provider"
	provider.credential_store = store
	provider.transport = protocol
	var setup: Array = []
	var disconnected: Array = []
	provider.setup_checked.connect(func(ok, _error, _attempt): setup.append(ok))
	provider.account_disconnected.connect(func(ok, _warning, _attempt): disconnected.append(ok))
	root.add_child(provider)
	provider.continue_account("native-profile", 1)
	await wait_until(func(): return not setup.is_empty())
	assert(setup[0] and protocol.refreshes == 1 and protocol.inference == 0)
	assert(store.acquire() == OK)
	var vault: Dictionary = JSON.parse_string(store.read().value)
	assert(vault.profiles[0].refresh_token == "synthetic-rotated-1" and vault.profiles[0].verified)
	store.release()
	provider.activate_account("native-profile")
	provider.disconnect_account("native-profile", 2)
	await wait_until(func(): return not disconnected.is_empty())
	assert(disconnected[0] and store.acquire() == OK)
	vault = JSON.parse_string(store.read().value)
	assert(vault.profiles[0].client_id == "issued-test" and not vault.profiles[0].has("refresh_token"))
	assert(store.delete() == OK)
	store.release()
	provider.queue_free()
	await process_frame
	print("Godot direct provider rotated/revoked synthetic account through actual Keychain; inference=0")
	quit()
