namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// Response returned by PUT /api/data-integration/webhooks/{id}/test.
/// Provides the caller with full diagnostic information about the test delivery.
/// No retry is attempted for test requests — this is a single-shot fire.
/// </summary>
public class WebhookTestResultDto
{
    /// <summary>
    /// Whether the test delivery was accepted by the recipient (HTTP 2xx response).
    /// False for network errors, timeouts, or non-2xx status codes.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// HTTP status code returned by the recipient URL.
    /// Null if the request never reached the server (network error / timeout).
    /// </summary>
    public int? StatusCode { get; set; }

    /// <summary>
    /// The raw response body returned by the recipient (trimmed to 2048 chars).
    /// Null if there was a network error before receiving a response.
    /// </summary>
    public string? ResponseBody { get; set; }

    /// <summary>UTC time when the test was attempted.</summary>
    public DateTime AttemptedAt { get; set; }

    /// <summary>
    /// Human-readable status message explaining the result.
    /// Examples: "Delivered successfully (200 OK)", "Timeout after 30s", "Connection refused"
    /// </summary>
    public string Message { get; set; } = string.Empty;
}
