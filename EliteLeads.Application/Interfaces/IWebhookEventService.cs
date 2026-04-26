using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Enums;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Orchestrates reliable webhook event delivery.
///
/// <para>
/// Callers (controllers, services) call <see cref="RaiseEventAsync"/> which is
/// fire-and-forget from their perspective — it inserts queue items and returns
/// immediately without blocking on HTTP delivery.
/// </para>
///
/// <para>
/// A background job (Hangfire, Week 2) calls <see cref="ProcessPendingEventsAsync"/>
/// on a schedule to drain the queue. Retry logic with exponential backoff is
/// encapsulated here; the background job just calls the method without caring
/// about retries.
/// </para>
///
/// <para>Retry schedule (max 5 attempts):</para>
/// <list type="table">
///   <item><term>Attempt 1 (initial)</term><description>Immediate</description></item>
///   <item><term>Attempt 2</term><description>+5 seconds</description></item>
///   <item><term>Attempt 3</term><description>+30 seconds</description></item>
///   <item><term>Attempt 4</term><description>+5 minutes</description></item>
///   <item><term>Attempt 5</term><description>+30 minutes</description></item>
///   <item><term>After attempt 5</term><description>Status = "Failed", no more retries</description></item>
/// </list>
/// </summary>
public interface IWebhookEventService
{
    /// <summary>
    /// Enqueues a webhook event for reliable delivery to all matching active webhooks.
    /// Non-blocking: inserts queue rows and returns. Delivery happens asynchronously.
    /// Never throws to the caller — all errors are caught and logged.
    /// </summary>
    /// <param name="eventType">The type of event being raised.</param>
    /// <param name="lead">The lead entity that triggered the event.</param>
    Task RaiseEventAsync(WebhookEventType eventType, Lead lead);

    /// <summary>
    /// Processes all pending queue items whose <c>NextRetryAt</c> is in the past.
    /// Called by the background job (Week 2). Handles delivery, retry, and backoff.
    /// Safe to call concurrently; each item is claimed before processing.
    /// </summary>
    /// <param name="batchSize">Maximum number of items to process in one invocation.</param>
    Task ProcessPendingEventsAsync(int batchSize = 50);

    /// <summary>
    /// Sends a single test webhook delivery. No retry on failure.
    /// Returns detailed result for UI feedback.
    /// </summary>
    /// <param name="webhookId">The webhook configuration ID to test.</param>
    /// <returns>Test result with status code, response body, and success flag.</returns>
    Task<(bool Success, int? StatusCode, string? ResponseBody, string Message)> TestWebhookAsync(long webhookId);
}
