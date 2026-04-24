namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// The top-level JSON object POSTed to a webhook recipient URL.
///
/// Example payload (LeadAcquired):
/// <code>
/// {
///   "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
///   "eventType": "LeadAcquired",
///   "timestamp": "2026-04-23T10:00:00Z",
///   "lead": {
///     "leadId": 1042,
///     "firstName": "Jane",
///     "lastName": "Smith",
///     "email": "jane@example.com",
///     "phone": "+1-555-0100",
///     "source": "API",
///     "status": "New",
///     "ownerId": 7,
///     "agencyId": 3,
///     "createdAt": "2026-04-23T10:00:00Z"
///   }
/// }
/// </code>
///
/// Signature header sent alongside:
/// <c>X-Webhook-Signature: sha256=&lt;hex-hmac-sha256&gt;</c>
/// </summary>
public class WebhookEventPayloadDto
{
    /// <summary>
    /// Unique identifier for this specific event delivery.
    /// Use this for idempotency checks on the recipient side.
    /// </summary>
    public string EventId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The event type string (e.g., "LeadAcquired", "StageChanged").
    /// Matches <see cref="WebhookEventTypes"/> constants.
    /// </summary>
    public string EventType { get; set; } = null!;

    /// <summary>UTC time when this event was generated.</summary>
    public DateTime Timestamp { get; set; }

    /// <summary>The lead data snapshot at the time the event was raised.</summary>
    public WebhookLeadDataDto Lead { get; set; } = null!;
}
