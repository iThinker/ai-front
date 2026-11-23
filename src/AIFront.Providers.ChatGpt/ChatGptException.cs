using AIFront.Core;
using System.Net;
using System.Text.Json;

namespace AIFront.Providers.ChatGpt;

/// <summary>The recognized structure of a bounded provider error body.</summary>
public enum ChatGptErrorBodyKind { Unreadable, ErrorObject, OAuthError, Detail, OtherJson }

/// <summary>A bounded provider failure with safe recovery text and protocol identifiers, never raw diagnostics.</summary>
public sealed class ChatGptException : Exception
{
    public HttpStatusCode? StatusCode { get; }
    public string? Code { get; }
    public string? Parameter { get; }
    public string? RequestId { get; }
    public ChatGptErrorBodyKind BodyKind { get; }
    public bool UnusableRefreshToken => Code is "invalid_grant" or "invalid_refresh_token" or "token_expired" or "refresh_token_expired" or "refresh_token_invalidated" or "refresh_token_reused";

    internal ChatGptException(string message, HttpStatusCode? status = null, string? code = null, string? parameter = null, string? requestId = null, ChatGptErrorBodyKind bodyKind = ChatGptErrorBodyKind.Unreadable) : base(message)
    { StatusCode = status; Code = code; Parameter = parameter; RequestId = requestId; BodyKind = bodyKind; }

    internal static async Task<ChatGptException> FromResponse(HttpResponseMessage response, CancellationToken ct)
    {
        string? code = null, parameter = null;
        var bodyKind = ChatGptErrorBodyKind.Unreadable;
        try
        {
            var root = await ChatGptProviderService.ReadJson(response, ct);
            bodyKind = ChatGptErrorBodyKind.OtherJson;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var error))
            {
                bodyKind = error.ValueKind == JsonValueKind.String ? ChatGptErrorBodyKind.OAuthError : ChatGptErrorBodyKind.ErrorObject;
                code = error.ValueKind == JsonValueKind.String ? error.GetString() : ChatGptProviderService.String(error, "code");
                if (error.ValueKind == JsonValueKind.Object) parameter = ChatGptProviderService.String(error, "param");
            }
            else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("detail", out _)) bodyKind = ChatGptErrorBodyKind.Detail;
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        var requestId = response.Headers.TryGetValues("x-request-id", out var values) ? Identifier(values.FirstOrDefault()) : null;
        code = Identifier(code);
        parameter = Identifier(parameter);
        return new(MessageFor(response.StatusCode, code), response.StatusCode, code, parameter, requestId, bodyKind);
    }

    static string? Identifier(string? value) => value != null && value.Length <= 160 && value.All(c => char.IsLetterOrDigit(c) || c is '_' or '-' or '.') ? value : null;

    internal static ChatErrorCode RecoveryFor(HttpStatusCode? status, string? code = null, ChatErrorCode fallback = ChatErrorCode.ProviderUnavailable) => code switch
    {
        "subscription_sharing_user_not_eligible" => ChatErrorCode.ModelAccessDenied,
        "subscription_sharing_usage_limit_exceeded" => ChatErrorCode.RateLimited,
        "subscription_sharing_usage_unavailable" or "subscription_sharing_user_unavailable" => ChatErrorCode.ProviderUnavailable,
        "subscription_sharing_unsupported_capability" or "subscription_sharing_route_not_supported" or "chatpass_v2_scope_not_authorized" or "chatpass_v2_invalid_authorization_context" or "invalid_client" => ChatErrorCode.InvalidRequest,
        "subscription_sharing_invalid_user" or "invalid_grant" or "invalid_refresh_token" or "token_expired" or "refresh_token_expired" or "refresh_token_invalidated" or "refresh_token_reused" => ChatErrorCode.AuthenticationRequired,
        _ => status switch
        {
            HttpStatusCode.BadRequest => ChatErrorCode.InvalidRequest,
            HttpStatusCode.Unauthorized => ChatErrorCode.AuthenticationRequired,
            HttpStatusCode.PaymentRequired => ChatErrorCode.InsufficientCredits,
            HttpStatusCode.Forbidden => ChatErrorCode.ModelAccessDenied,
            HttpStatusCode.NotFound => ChatErrorCode.ModelUnavailable,
            HttpStatusCode.TooManyRequests => ChatErrorCode.RateLimited,
            _ => fallback
        }
    };

    internal static string MessageFor(HttpStatusCode? status, string? code = null) => code switch
    {
        "subscription_sharing_user_not_eligible" => "ChatGPT plan usage is unavailable for this account or workspace. Check eligibility in ChatGPT Settings.",
        "subscription_sharing_usage_limit_exceeded" => "ChatGPT plan usage is limited. Review app limits in ChatGPT Settings and retry later.",
        "subscription_sharing_usage_unavailable" or "subscription_sharing_user_unavailable" => "ChatGPT plan usage is temporarily unavailable. Retry later; your connection is saved.",
        "subscription_sharing_unsupported_capability" => "This request is not supported by your ChatGPT plan connection.",
        "subscription_sharing_route_not_supported" or "chatpass_v2_scope_not_authorized" or "chatpass_v2_invalid_authorization_context" or "invalid_client" => "This ChatGPT integration is not authorized for the request. Check the host application's configuration.",
        "invalid_grant" or "invalid_refresh_token" or "token_expired" or "refresh_token_expired" or "refresh_token_invalidated" or "refresh_token_reused" => "Your ChatGPT session has expired or been revoked. Reconnect in Settings.",
        "subscription_sharing_invalid_user" => "ChatGPT could not validate this account. Check the connection in Settings.",
        _ => status switch
        {
            HttpStatusCode.Unauthorized => "Your ChatGPT session is no longer accepted. Check the account and permissions in Settings.",
            HttpStatusCode.Forbidden => "ChatGPT plan usage is restricted. Check app permissions and integration eligibility.",
            HttpStatusCode.TooManyRequests => "ChatGPT usage is currently limited. Review your usage and retry later.",
            HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout => "ChatGPT is temporarily unavailable. Retry later; your connection is saved.",
            _ => "ChatGPT could not complete this request. Check your connection or retry later."
        }
    };
}
