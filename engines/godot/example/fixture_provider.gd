class_name AIFrontFixtureProvider
extends AIFrontProviderPort

var scenario := "success"
var requests: Array = []
var model_count := 6
var cancelled := 0
var _active := 0
var _timer: Timer

func descriptor() -> Dictionary:
	return {"id": "fixture", "name": "Offline example account", "iconKey": "fixture", "setupKind": "account", "instructions": "Simulated provider for development acceptance only. No account or inference service is contacted.", "links": []}

func check_setup(_path: String, attempt: int = 0) -> void:
	setup_attempt = attempt
	setup_checked.emit(scenario != "invalidsetup", "This example account is disconnected. Reconnect to continue." if scenario == "invalidsetup" else "", setup_attempt)

func models() -> Array:
	var result: Array = []
	for index in range(model_count):
		result.append({"id": "example-" + str(index), "displayName": "Example model " + str(index + 1), "publisher": "Offline Example Publisher", "description": "A realistic long example model description for native layout review. No real model, pricing or entitlement is implied.", "priceDescription": "Simulated account entitlement; no charges."})
	return result

func send_request(id: int, request: Dictionary) -> void:
	requests.append(request.duplicate(true))
	_active = id
	_timer = Timer.new()
	_timer.one_shot = true
	_timer.ignore_time_scale = true
	add_child(_timer)
	_timer.timeout.connect(func(): _complete(id, request), CONNECT_ONE_SHOT)
	_timer.start(4.0 if scenario == "slow" else 0.1)

func _complete(id: int, request: Dictionary) -> void:
	if _timer != null:
		_timer.queue_free()
		_timer = null
	if _active != id:
		return
	_active = 0
	if scenario == "error":
		response.emit(id, "error", "Your example provider has insufficient credits. Review your account usage or choose another provider; no billable fallback was used.", "plain_text")
	else:
		response.emit(id, "completed", "Your game's health is " + str(request.context.get("health", "unknown")) + ".\n<script>alert('literal unsafe markup')</script>", "markdown")

func cancel() -> void:
	if _timer != null:
		_timer.queue_free()
		_timer = null
	if _active > 0:
		cancelled += 1
	_active = 0

func accounts() -> Array:
	return [{"id": "offline-example", "label": "Saved offline example account", "connected": scenario != "invalidsetup"}]

func continue_account(_account_id: String, attempt: int = 0) -> void:
	check_setup("", attempt)

func begin_sign_in(_account_id: String = "", attempt: int = 0) -> void:
	scenario = "success" if scenario == "invalidsetup" else scenario
	check_setup("", attempt)

func current_account() -> Dictionary:
	return {"id": "offline-example", "label": "Offline example account"}

func disconnect_account(_account_id: String, attempt: int = 0) -> void:
	cancel()
	account_disconnected.emit(true, "", attempt)
