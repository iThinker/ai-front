extends Node

var failures := 0

func _ready() -> void:
	call_deferred("_run")

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures += 1
		push_error(message)

func _run() -> void:
	if not ClassDB.class_exists("AIFrontCredentialStore"):
		push_error("Native protected storage extension is missing")
		get_tree().quit(1)
		return
	var store: Object = ClassDB.instantiate("AIFrontCredentialStore")
	var args := OS.get_cmdline_user_args()
	if args.size() == 2 and args[0] == "--probe-busy":
		_expect(store.set_namespace(args[1]) == OK, "Child namespace setup")
		_expect(store.acquire() == ERR_BUSY, "Lock must exclude a second process")
		store.release()
		get_tree().quit(1 if failures else 0)
		return
	var app_id := "AI-front.synthetic.godot." + Crypto.new().generate_random_bytes(16).hex_encode()
	_expect(store.set_namespace("") == ERR_INVALID_PARAMETER, "Reject empty host identity")
	_expect(store.set_namespace(app_id) == OK, "Configure isolated host")
	_expect(not store.read().ok, "Read must require the lease")
	_expect(store.write("synthetic") == ERR_UNAUTHORIZED, "Write must require the lease")
	_expect(store.acquire() == OK, "Acquire isolated vault")
	_expect(store.acquire() == ERR_BUSY, "Lease cannot be reentered")
	_expect(store.set_namespace(app_id + ".other") == ERR_BUSY, "Namespace cannot change under a lease")
	_expect(store.read() == {"ok": true, "value": "", "error": ""}, "Missing vault must differ from a storage error")
	var value := JSON.stringify({"synthetic": "token-é".repeat(3000), "revision": 1})
	_expect(store.write(value) == OK, "Store a synthetic vault larger than 16 KiB")
	_expect(store.read().value == value, "Protected UTF-8 round trip")
	_expect(store.write(value + " replacement") == OK, "Atomically replace the vault")
	_expect(store.read().value == value + " replacement", "Read replacement")
	var competing: Object = ClassDB.instantiate("AIFrontCredentialStore")
	_expect(competing.set_namespace(app_id) == OK, "Configure second instance")
	_expect(competing.acquire() == ERR_BUSY, "Lock must exclude another instance")
	var output: Array = []
	var child_args := PackedStringArray(["--disable-crash-handler", "--headless"])
	if OS.has_feature("editor"):
		child_args.append_array(PackedStringArray(["--path", ProjectSettings.globalize_path("res://"), "--script", "res://native/store_test.gd"]))
	child_args.append_array(PackedStringArray(["--", "--probe-busy", app_id]))
	var child := OS.execute(OS.get_executable_path(), child_args, output, true)
	if child != 0:
		for message in output:
			print(message)
	_expect(child == 0, "Lock must exclude another process")
	store.release()
	_expect(competing.acquire() == OK, "Released lease becomes available")
	_expect(competing.read().value == value + " replacement", "Another instance sees committed state")
	_expect(competing.delete() == OK, "Delete isolated credentials")
	_expect(competing.read().value.is_empty(), "Deleted credentials are absent")
	competing = null
	_expect(store.acquire() == OK, "Destruction releases the lease")
	_expect(store.delete() == OK, "Deletion is idempotent")
	store.release()
	store = null
	if failures == 0:
		print("PASS native Keychain UTF-8 roundtrip, replacement, deletion and instance/process lease isolation")
	get_tree().quit(1 if failures else 0)
