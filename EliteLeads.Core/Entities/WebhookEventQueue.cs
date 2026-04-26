namespace EliteLeads.Domain.Entities;

/// <summary>
/// Represents a webhook event queued for reliable delivery.
/// Each row is one attempt-group: a single event targeting one WebhookConfig.
/// The background processor reads rows with Status = Pending and NextRetryAt &lt;= now,
/// fires the HTTP request, then either marks the row Completed or increments AttemptCount
/// and sets the next exponential backoff time.
/// </summary>
public class WebhookEventQueue
{
    /// <summary>Primary key.</summary>
    public long WebhookEventQueueId { get; set; }

    /// <summary>The target webhook configuration this event is destined for.</summary>
    public long WebhookConfigId { get; set; }

    /// <summary>String representation of WebhookEventType (e.g., "LeadAcquired").</summary>
    public string EventType { get; set; } = null!;

    /// <summary>
    /// JSON-serialized lead data payload for the event.
    /// Stored as text so the background worker can reconstruct the exact payload
    /// including EventId and Timestamp without relying on the original objects.
    /// </summary>
    public string LeadDataJson { get; set; } = null!;

    /// <summary>
    /// Number of delivery attempts made so far.
    /// Starts at 0; incremented each time a delivery fails.
    /// Max attempts: 5 (backoff schedule: 5s, 30s, 5m, 30m, 1h).
    /// </summary>
    public int AttemptCount { get; set; }

    /// <summary>
    /// UTC time when the next delivery attempt is permitted.
    /// Initially set to the queue insertion time (deliver immediately).
    /// After each failure, updated using exponential backoff.
    /// Indexed for efficient background job polling.
    /// </summary>
    public DateTime NextRetryAt { get; set; }

    /// <summary>
    /// Processing status of this queue item.
    /// Values: "Pending", "Completed", "Failed"
    /// </summary>
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// UTC timestamp when this queue item was inserted.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Navigation property to the target webhook configuration.</summary>
    public WebhookConfig WebhookConfig { get; set; } = null!;
}
