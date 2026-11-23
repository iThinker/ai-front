class_name AIFrontChatGptHttp
extends RefCounted

## Optional connector injection is for isolated loopback transport tests only.
var connect_client: Callable

## Bounded native HTTPS without redirects. Cancellation only affects the supplied request.
func request(tree: SceneTree, method: String, url: String, headers: PackedStringArray, body: String, cancelled: Callable, on_chunk: Callable = Callable()) -> Dictionary:
	if not url.begins_with("https://"):
		return {"status": 0, "body": ""}
	var address := url.trim_prefix("https://")
	var slash := address.find("/")
	if slash < 0:
		return {"status": 0, "body": ""}
	var host := address.left(slash)
	if host.contains(":") or host.contains("@"):
		return {"status": 0, "body": ""}
	var client := HTTPClient.new()
	var connected: int = connect_client.call(client, host) if connect_client.is_valid() else client.connect_to_host(host, 443, TLSOptions.client())
	if connected != OK:
		return {"status": 0, "body": ""}
	var deadline := Time.get_ticks_msec() + 120000
	var sent := false
	var status := 0
	var bytes := PackedByteArray()
	while Time.get_ticks_msec() < deadline and not cancelled.call():
		if client.poll() != OK:
			break
		if client.has_response():
			status = client.get_response_code()
		match client.get_status():
			HTTPClient.STATUS_CONNECTED:
				if sent:
					client.close()
					return {"status": status, "body": bytes.get_string_from_utf8()}
				if client.request(HTTPClient.METHOD_POST if method == "POST" else HTTPClient.METHOD_GET, address.substr(slash), headers, body) != OK:
					break
				sent = true
			HTTPClient.STATUS_BODY:
				status = client.get_response_code()
				var chunk := client.read_response_body_chunk()
				if status == 200 and on_chunk.is_valid():
					if not on_chunk.call(chunk):
						client.close()
						return {"status": status, "body": ""}
				else:
					bytes.append_array(chunk)
				if bytes.size() > 4194304:
					break
			HTTPClient.STATUS_DISCONNECTED:
				client.close()
				return {"status": status, "body": bytes.get_string_from_utf8()}
			HTTPClient.STATUS_CANT_RESOLVE, HTTPClient.STATUS_CANT_CONNECT, HTTPClient.STATUS_CONNECTION_ERROR, HTTPClient.STATUS_TLS_HANDSHAKE_ERROR:
				break
		await tree.process_frame
	client.close()
	return {"status": 0, "body": ""}
