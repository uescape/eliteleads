namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating a new webhook log entry.
/// Used for logging inbound webhooks received from external systems.
/// </summary>
public class CreateWebhookLogDto
{
    /// <summary>
    /// Type of event that triggered the webhook (e.g., "LeadAcquired", "StageChanged").
    /// </summary>
    public string EventType { get; set; } = null!;

    /// <summary>
    /// The webhook payload as a JSON string.
    /// </summary>
    public string Payload { get; set; } = null!;
}
