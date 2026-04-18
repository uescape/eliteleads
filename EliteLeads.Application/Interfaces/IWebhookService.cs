using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing outbound webhooks that EliteLeads fires on events.
/// Handles webhook registration, updates, deletion, retrieval, and payload delivery with HMAC signing.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public interface IWebhookService
{
    /// <summary>
    /// Creates a new webhook configuration for the specified agency/user.
    /// Validates URL format and generates a random secret if not provided.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy; null if user-only webhook</param>
    /// <param name="userId">Required user ID who owns the webhook</param>
    /// <param name="url">The webhook URL (must be valid HTTP/HTTPS)</param>
    /// <param name="eventTypes">Array of event types to subscribe to (at least 1 required)</param>
    /// <param name="secret">Optional HMAC secret; if null, generates random 32-char secret</param>
    /// <returns>WebhookConfigDto with created webhook details</returns>
    /// <exception cref="ArgumentException">Thrown for invalid input (URL, eventTypes, userId)</exception>
    Task<WebhookConfigDto> CreateWebhookAsync(long? agencyId, long userId, string url, string[] eventTypes, string? secret = null);

    /// <summary>
    /// Updates an existing webhook configuration.
    /// Validates ownership before updating. Only provided fields are updated.
    /// </summary>
    /// <param name="webhookId">The webhook ID to update</param>
    /// <param name="requestingUserId">User ID requesting the update (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <param name="url">New webhook URL (optional)</param>
    /// <param name="eventTypes">New event types array (optional)</param>
    /// <param name="secret">New HMAC secret (optional)</param>
    /// <returns>Updated WebhookConfigDto</returns>
    /// <exception cref="KeyNotFoundException">Thrown when webhook is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to update this webhook</exception>
    /// <exception cref="ArgumentException">Thrown for invalid input</exception>
    Task<WebhookConfigDto> UpdateWebhookAsync(long webhookId, long requestingUserId, long? requestingAgencyId,
        string? url = null, string[]? eventTypes = null, string? secret = null);

    /// <summary>
    /// Soft-deletes a webhook by setting IsDeleted = true.
    /// Validates ownership before deletion.
    /// </summary>
    /// <param name="webhookId">The webhook ID to delete</param>
    /// <param name="requestingUserId">User ID requesting the deletion (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <returns>True if deletion succeeded</returns>
    /// <exception cref="KeyNotFoundException">Thrown when webhook is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to delete this webhook</exception>
    Task<bool> DeleteWebhookAsync(long webhookId, long requestingUserId, long? requestingAgencyId);

    /// <summary>
    /// Retrieves all active, non-deleted webhooks that are subscribed to a specific event type.
    /// Filters by AgencyId and UserId for multi-tenancy.
    /// </summary>
    /// <param name="eventType">The event type to filter by (e.g., "LeadAcquired")</param>
    /// <param name="agencyId">Optional agency ID filter; null for user-only webhooks</param>
    /// <param name="userId">Optional user ID filter</param>
    /// <returns>List of active WebhookConfig entities matching the criteria</returns>
    Task<IReadOnlyList<WebhookConfig>> GetActiveWebhooksAsync(string eventType, long? agencyId = null, long? userId = null);

    /// <summary>
    /// Retrieves all active webhooks for the specified agency and user.
    /// Returns all webhooks without filtering by event type.
    /// </summary>
    /// <param name="agencyId">Optional agency ID. If null, returns user's solo webhooks.</param>
    /// <param name="userId">User ID (required)</param>
    /// <returns>List of all active webhooks (not filtered by event type)</returns>
    /// <exception cref="ArgumentException">Thrown when userId is invalid</exception>
    Task<List<WebhookConfigDto>> GetAllWebhooksAsync(long? agencyId, long userId);

    /// <summary>
    /// Fires a webhook by sending an HTTP POST request with HMAC-SHA256 signed payload.
    /// Logs the attempt (success/failure) in WebhookLog.
    /// </summary>
    /// <param name="webhookId">The webhook ID to fire</param>
    /// <param name="eventType">The event type being fired (e.g., "LeadAcquired")</param>
    /// <param name="payload">The JSON payload to send (as string or serializable object)</param>
    /// <returns>True if the webhook was delivered successfully, false otherwise</returns>
    Task<bool> FireWebhookAsync(long webhookId, string eventType, object payload);

    /// <summary>
    /// Retrieves a webhook by ID with ownership validation.
    /// </summary>
    /// <param name="webhookId">The webhook ID to retrieve</param>
    /// <param name="userId">User ID requesting (for ownership check)</param>
    /// <param name="agencyId">Agency ID requesting (for ownership check)</param>
    /// <returns>The WebhookConfig entity</returns>
    /// <exception cref="KeyNotFoundException">Thrown when webhook is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to access this webhook</exception>
    Task<WebhookConfig> GetWebhookByIdAsync(long webhookId, long userId, long? agencyId);
}
