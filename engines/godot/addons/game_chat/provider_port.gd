class_name AIFrontProviderPort
extends Node

## Return the original attempt ID so cancelled setup callbacks cannot activate a later attempt.
signal setup_checked(ready: bool, error: String, attempt: int)
signal account_disconnected(ok: bool, warning: String, attempt: int)
signal catalog_received(connection_id: String, catalog: Array, error: String)
var setup_attempt := 0
## Emit one terminal completed/error event with safe text and its markdown/plain_text format.
signal response(request_id: int, kind: String, text: String, format: String)

## Returns nonsecret provider/setup capabilities for the native presenter.
func descriptor() -> Dictionary:
	return {}

## Checks setup without inference. Credentials remain with the provider client.
func check_setup(_path: String, attempt: int = 0) -> void:
	setup_attempt = attempt
	setup_checked.emit(false, "This provider route is unavailable on this target.", attempt)

## Sends a bounded request using the user's own entitlement.
func send_request(_request_id: int, _request: Dictionary) -> void:
	pass

func cancel() -> void:
	pass

func models() -> Array:
	return []

func accounts() -> Array:
	return []

func continue_account(_account_id: String, attempt: int = 0) -> void:
	setup_attempt = attempt
	setup_checked.emit(false, "Saved account reuse is not available for this provider route.", setup_attempt)

func begin_sign_in(_account_id: String = "", attempt: int = 0) -> void:
	setup_attempt = attempt
	setup_checked.emit(false, "Native sign-in is not available for this provider route.", setup_attempt)

func current_account() -> Dictionary:
	return {}

## Disconnects only the selected registration; adapters must report local and remote outcomes.
func disconnect_account(_account_id: String, attempt: int = 0) -> void:
	account_disconnected.emit(false, "Account sign-out is unavailable for this provider.", attempt)

## Commits a checked account only after the host has saved its nonsecret setup.
func activate_account(_account_id: String) -> void:
	pass

## Reloads metadata without inference.
func reload_models(connection_id: String) -> void:
	catalog_received.emit(connection_id, models(), "")
