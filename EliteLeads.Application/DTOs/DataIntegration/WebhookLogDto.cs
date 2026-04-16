namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying a webhook activity log entry.
/// Shows inbound webhooks received and outbound delivery attempts.
/// </summary>
public class WebhookLogDto
{
    /// <summary>
    /// The unique log ID.
    /// </summary>
    public long LogId { get; set; }

    /// <summary>
    /// Direction of the webhook: "Inbound" (received) or "Outbound" (sent).
    /// </summary>
    public string Direction { get; set; } = null!;

    /// <summary>
    /// Type of event that triggered the webhook (e.g., "LeadAcquired", "StageChanged").
    /// </summary>
    public string EventType { get; set; } = null!;

    /// <summary>
    /// The webhook payload as a JSON string (already sanitized).
    /// </summary>
    public string Payload { get; set; } = null!;

    /// <summary>
    /// HTTP status code from the delivery attempt (for outbound only).
    /// Null for inbound webhooks.
    /// </summary>
    public int? StatusCode { get; set; }

    /// <summary>
    /// Whether the webhook was processed successfully.
    /// For inbound: true if received and parsed.
    /// For outbound: true if status code is 2xx.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// When the webhook was logged.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
