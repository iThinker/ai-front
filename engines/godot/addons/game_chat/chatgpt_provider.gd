class_name AIFrontChatGptProvider
extends AIFrontProviderPort

## Supply the embedding application's stable, truthful identity before adding this port.
var application_id := ""
var application_name := ""
## Protocol and protected-store injection are for isolated native fixtures.
var transport: RefCounted = AIFrontChatGptHttp.new()
var credential_store: Object
var browser_open: Callable = func(url: String): return OS.shell_open(url)
var _runtime := AIFrontChatGptRuntime.new()
var _account_id: String:
	get: return _runtime._account_id
var _busy: bool:
	get: return _runtime._busy

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	_runtime.application_id = application_id
	_runtime.application_name = application_name
	_runtime.transport = transport
	_runtime.credential_store = credential_store
	_runtime.browser_open = browser_open
	_runtime.setup_checked.connect(_setup)
	_runtime.response.connect(_response)
	_runtime.account_disconnected.connect(_disconnected)
	_runtime.catalog_received.connect(_catalog)
	_runtime.initialize(get_tree())

func descriptor() -> Dictionary:
	return _runtime.descriptor()

func accounts() -> Array:
	return _runtime.accounts()

func current_account() -> Dictionary:
	return _runtime.current_account()

func models() -> Array:
	return _runtime.models()

func check_setup(path: String, attempt: int = 0) -> void:
	_runtime.check_setup(path, attempt)

func continue_account(account_id: String, attempt: int = 0) -> void:
	_runtime.launch("continue", [account_id, attempt])

func begin_sign_in(account_id: String = "", attempt: int = 0) -> void:
	_runtime.launch("sign-in", [account_id, attempt])

func send_request(id: int, request: Dictionary) -> void:
	_runtime.launch("send", [id, request])

func disconnect_account(account_id: String, attempt: int = 0) -> void:
	_runtime.launch("disconnect", [account_id, attempt])

func reload_models(connection_id: String) -> void:
	_runtime.launch("models", [connection_id])

func activate_account(account_id: String) -> void:
	_runtime.activate_account(account_id)

func cancel() -> void:
	_runtime.cancel()

func _exit_tree() -> void:
	cancel()

func _setup(ready: bool, error: String, attempt: int) -> void:
	setup_checked.emit(ready, error, attempt)

func _response(id: int, kind: String, text: String, format: String) -> void:
	response.emit(id, kind, text, format)

func _disconnected(ok: bool, warning: String, attempt: int) -> void:
	account_disconnected.emit(ok, warning, attempt)

func _catalog(connection_id: String, catalog: Array, error: String) -> void:
	catalog_received.emit(connection_id, catalog, error)

static func parse_callback(headers: String, state_token: String) -> Dictionary:
	return AIFrontChatGptRuntime.parse_callback(headers, state_token)

static func parse_stream(body: String) -> Dictionary:
	return AIFrontChatGptRuntime.parse_stream(body)

static func _error(status: int, root: Dictionary) -> String:
	return AIFrontChatGptRuntime._error(status, root)
