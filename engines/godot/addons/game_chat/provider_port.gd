class_name AIFrontProviderPort
extends Node

signal setup_checked(ready: bool, error: String)
signal response(request_id: int, kind: String, text: String)

## Returns nonsecret provider/setup capabilities for the native presenter.
func descriptor() -> Dictionary:
	return {}

## Checks setup without inference. Credentials remain with the provider client.
func check_setup(_path: String) -> void:
	setup_checked.emit(false, "This provider route is unavailable on this target.")

## Sends a bounded request using the user's own entitlement.
func send_request(_request_id: int, _request: Dictionary) -> void:
	pass

func cancel() -> void:
	pass

func models() -> Array:
	return []

func accounts() -> Array:
	return []

func continue_account(_account_id: String) -> void:
	setup_checked.emit(false, "Saved account reuse is not available for this provider route.")

func begin_sign_in(_account_id: String = "") -> void:
	setup_checked.emit(false, "Native sign-in is not available for this provider route.")
