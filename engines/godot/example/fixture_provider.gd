extends GameChatProviderSession

func is_available() -> bool:
	return true

func send(request_id: int, request: Dictionary) -> void:
	event.emit.call_deferred(request_id, "completed", "Offline demo received: " + str(request.message))
