using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing webhook activity logs.
/// Tracks inbound webhooks from external systems and outbound webhook deliveries.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public interface IWebhookLogService
{
    /// <summary>
    /// Logs an inbound webhook received from an external system.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns or received this webhook</param>
    /// <param name="eventType">Type of event that triggered the webhook (e.g., "LeadAcquired")</param>
    /// <param name="payload">The webhook payload as JSON string</param>
    /// <returns>ApiResponse containing the created webhook log DTO</returns>
    Task<ApiResponse<WebhookLogDto>> LogInboundWebhookAsync(long? agencyId, long userId, string eventType, string payload);

    /// <summary>
    /// Logs an outbound webhook delivery attempt.
    /// This is a consistency wrapper; WebhookService creates entries directly.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID associated with the webhook</param>
    /// <param name="webhookConfigId">The webhook configuration ID</param>
    /// <param name="statusCode">HTTP status code from delivery attempt</param>
    /// <param name="isSuccess">Whether the delivery was successful (2xx status)</param>
    /// <param name="payload">The webhook payload as JSON string</param>
    /// <returns>ApiResponse containing the created webhook log DTO</returns>
    Task<ApiResponse<WebhookLogDto>> LogOutboundWebhookAsync(long? agencyId, long userId, long? webhookConfigId, int? statusCode, bool isSuccess, string payload);

    /// <summary>
    /// Retrieves recent webhook activity logs for an agency and user.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID to filter logs</param>
    /// <param name="days">Number of days of history to retrieve (default: 7)</param>
    /// <returns>ApiResponse containing list of webhook logs ordered by most recent first</returns>
    Task<ApiResponse<List<WebhookLogDto>>> GetLogsAsync(long? agencyId, long userId, int days = 7);

    /// <summary>
    /// Retrieves failed outbound webhook deliveries that need retrying.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID to filter failures</param>
    /// <returns>ApiResponse containing list of failed deliveries with retry information</returns>
    Task<ApiResponse<List<FailedDeliveryDto>>> GetFailedDeliveriesAsync(long? agencyId, long userId);
}
