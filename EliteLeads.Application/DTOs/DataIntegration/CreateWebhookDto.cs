namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating a new webhook configuration.
/// </summary>
public class CreateWebhookDto
{
    /// <summary>
    /// The webhook URL that will receive POST requests.
    /// Must be a valid HTTP/HTTPS URL.
    /// </summary>
    public string Url { get; set; } = null!;

    /// <summary>
    /// Array of event types this webhook should subscribe to.
    /// At least 1 event type must be provided.
    /// Valid values: LeadAcquired, StageChanged, TaskCompleted, CampaignStatusChanged, LeadImported
    /// </summary>
    public string[] EventTypes { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Optional HMAC secret for signing webhook payloads.
    /// If not provided, a random 32-character secret will be generated.
    /// </summary>
    public string? Secret { get; set; }
}
