class_name GameChatProviderSession
extends RefCounted

signal event(request_id: int, kind: String, text: String)

func is_available() -> bool:
	return false

func auth_state() -> String:
	return "unavailable"

func send(_request_id: int, _request: Dictionary) -> void:
	pass

func cancel(_request_id: int) -> void:
	pass
