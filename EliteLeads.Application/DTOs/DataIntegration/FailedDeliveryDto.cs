namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for representing a failed webhook delivery that needs retrying.
/// </summary>
public class FailedDeliveryDto
{
    /// <summary>
    /// The webhook configuration ID.
    /// </summary>
    public long WebhookId { get; set; }

    /// <summary>
    /// When the last failed delivery attempt occurred.
    /// </summary>
    public DateTime LastFailedAt { get; set; }

    /// <summary>
    /// Number of failed delivery attempts for this webhook.
    /// </summary>
    public int FailureCount { get; set; }

    /// <summary>
    /// The webhook URL that failed to receive the delivery.
    /// </summary>
    public string Url { get; set; } = null!;
}
