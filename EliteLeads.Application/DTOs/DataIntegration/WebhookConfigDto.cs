namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying a webhook configuration (without exposing the full secret).
/// </summary>
public class WebhookConfigDto
{
    /// <summary>
    /// The webhook configuration ID.
    /// </summary>
    public long WebhookId { get; set; }

    /// <summary>
    /// The webhook URL that will receive POST requests.
    /// </summary>
    public string Url { get; set; } = null!;

    /// <summary>
    /// Array of event types this webhook is subscribed to.
    /// Examples: LeadAcquired, StageChanged, TaskCompleted, CampaignStatusChanged, LeadImported
    /// </summary>
    public string[] EventTypes { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Whether the webhook is currently active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// When the webhook was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the webhook was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Masked secret for identification (e.g., "whk_***key123" showing last 6 chars).
    /// Null if secret was not provided or for security purposes.
    /// </summary>
    public string? SecretMask { get; set; }
}
