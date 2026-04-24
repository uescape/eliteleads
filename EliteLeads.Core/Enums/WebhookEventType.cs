namespace EliteLeads.Domain.Enums;

/// <summary>
/// Defines the types of events that EliteLeads can fire to configured webhooks.
/// Each event type corresponds to a significant business action within the system.
/// </summary>
public enum WebhookEventType
{
    /// <summary>
    /// A new lead has been acquired from any inbound source (API, form, etc.).
    /// Fired immediately after lead creation in the inbound pipeline.
    /// </summary>
    LeadAcquired = 1,

    /// <summary>
    /// One or more leads were created via a bulk CSV import operation.
    /// Fired once per lead after the import completes.
    /// </summary>
    LeadImported = 2,

    /// <summary>
    /// A lead's pipeline stage or status was updated.
    /// Fired when the stage/status field changes, not on other field edits.
    /// </summary>
    StageChanged = 3,

    /// <summary>
    /// A lead has been reassigned to a different owner/agent.
    /// Fired when the OwnerId field changes.
    /// </summary>
    AssignmentChanged = 4,

    /// <summary>
    /// A lead was soft-deleted (IsDeleted set to true).
    /// Note: this event fires for the logical deletion, not physical removal.
    /// </summary>
    LeadDeleted = 5
}
