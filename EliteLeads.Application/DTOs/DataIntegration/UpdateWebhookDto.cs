namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for updating an existing webhook configuration.
/// All fields are optional; only provided fields will be updated.
/// </summary>
public class UpdateWebhookDto
{
    /// <summary>
    /// The new webhook URL. Must be a valid HTTP/HTTPS URL if provided.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Array of event types to subscribe to. At least 1 event is required if provided.
    /// Valid values: LeadAcquired, StageChanged, TaskCompleted, CampaignStatusChanged, LeadImported
    /// </summary>
    public string[]? EventTypes { get; set; }

    /// <summary>
    /// Optional new HMAC secret for signing webhook payloads.
    /// If provided, will replace the existing secret.
    /// </summary>
    public string? Secret { get; set; }
}
