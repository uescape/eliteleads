namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// Constants for available webhook event types.
/// These are the events that EliteLeads can fire and webhooks can subscribe to.
/// </summary>
public static class WebhookEventTypes
{
    /// <summary>
    /// Fired when a new lead is acquired.
    /// </summary>
    public const string LeadAcquired = "LeadAcquired";

    /// <summary>
    /// Fired when a lead's pipeline stage changes.
    /// </summary>
    public const string StageChanged = "StageChanged";

    /// <summary>
    /// Fired when a task associated with a lead is completed.
    /// </summary>
    public const string TaskCompleted = "TaskCompleted";

    /// <summary>
    /// Fired when a campaign's status changes.
    /// </summary>
    public const string CampaignStatusChanged = "CampaignStatusChanged";

    /// <summary>
    /// Fired when leads are imported (batch operation).
    /// </summary>
    public const string LeadImported = "LeadImported";

    /// <summary>
    /// Returns all valid event type constants as an array.
    /// </summary>
    public static readonly string[] AllEvents = new[]
    {
        LeadAcquired,
        StageChanged,
        TaskCompleted,
        CampaignStatusChanged,
        LeadImported
    };

    /// <summary>
    /// Checks if the provided event type is valid.
    /// </summary>
    public static bool IsValid(string eventType)
    {
        return AllEvents.Contains(eventType);
    }
}
