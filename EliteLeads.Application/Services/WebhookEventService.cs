using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Enums;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace EliteLeads.Application.Services;

/// <summary>
/// Orchestrates reliable webhook event delivery with exponential backoff retry.
///
/// <para>
/// Delivery is fire-and-forget from the caller's perspective.
/// <see cref="RaiseEventAsync"/> inserts queue rows; the background processor
/// (Week 2 Hangfire job) calls <see cref="ProcessPendingEventsAsync"/> to drain them.
/// </para>
///
/// <para>Retry schedule (max 5 attempts):</para>
/// <list type="table">
///   <item><term>After attempt 1</term><description>+5 seconds</description></item>
///   <item><term>After attempt 2</term><description>+30 seconds</description></item>
///   <item><term>After attempt 3</term><description>+5 minutes</description></item>
///   <item><term>After attempt 4</term><description>+30 minutes</description></item>
///   <item><term>After attempt 5 (max)</term><description>Status = "Failed"</description></item>
/// </list>
/// </summary>
public class WebhookEventService : IWebhookEventService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWebhookSignatureService _signatureService;
    private readonly ILogger<WebhookEventService> _logger;

    private const int MaxAttempts = 5;
    private const int MaxResponseBodyChars = 2048;
    private static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(30);

    // Exponential backoff delays indexed by AttemptCount (0-based: after attempt 0 = 5s, etc.)
    private static readonly TimeSpan[] RetryDelays = new[]
    {
        TimeSpan.FromSeconds(5),    // After attempt 1
        TimeSpan.FromSeconds(30),   // After attempt 2
        TimeSpan.FromMinutes(5),    // After attempt 3
        TimeSpan.FromMinutes(30),   // After attempt 4
        TimeSpan.FromHours(1)       // After attempt 5 (would be attempt 6, but we cap at 5)
    };

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public WebhookEventService(
        EliteLeadsDbContext context,
        IHttpClientFactory httpClientFactory,
        IWebhookSignatureService signatureService,
        ILogger<WebhookEventService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _signatureService = signatureService ?? throw new ArgumentNullException(nameof(signatureService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task RaiseEventAsync(WebhookEventType eventType, Lead lead)
    {
        // Never throw to caller — graceful failure
        try
        {
            var eventTypeName = eventType.ToString();

            // Find all active webhooks for this agency/user that subscribe to this event type
            var activeWebhooks = await _context.WebhookConfigs
                .AsNoTracking()
                .Where(w => w.IsActive
                         && w.IsDeleted != true
                         && (w.AgencyId == lead.AgencyId || (lead.AgencyId == null && w.AgencyId == null)))
                .ToListAsync();

            // Filter in-memory for EventTypes JSON array (already established pattern in WebhookService)
            var matchingWebhooks = activeWebhooks
                .Where(w => ContainsEventType(w.EventTypes, eventTypeName))
                .ToList();

            if (matchingWebhooks.Count == 0)
            {
                _logger.LogDebug(
                    "No active webhooks subscribed to {EventType} for AgencyId={AgencyId}",
                    eventTypeName, lead.AgencyId);
                return;
            }

            // Build the lead data DTO
            var leadData = MapLeadToDto(lead);
            var leadDataJson = JsonSerializer.Serialize(leadData, JsonOpts);

            // Create one queue item per matching webhook
            var now = DateTime.UtcNow;
            var queueItems = matchingWebhooks.Select(w => new WebhookEventQueue
            {
                WebhookConfigId = w.WebhookId,
                EventType = eventTypeName,
                LeadDataJson = leadDataJson,
                AttemptCount = 0,
                NextRetryAt = now,  // Process immediately
                Status = "Pending",
                CreatedAt = now
            }).ToList();

            _context.WebhookEventQueues.AddRange(queueItems);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Queued {Count} webhook events: EventType={EventType}, LeadId={LeadId}, AgencyId={AgencyId}",
                queueItems.Count, eventTypeName, lead.LeadId, lead.AgencyId);
        }
        catch (Exception ex)
        {
            // Log but never rethrow — webhook queueing must not fail the caller
            _logger.LogError(ex,
                "Failed to queue webhook events: EventType={EventType}, LeadId={LeadId}",
                eventType, lead.LeadId);
        }
    }

    /// <inheritdoc />
    public async Task ProcessPendingEventsAsync(int batchSize = 50)
    {
        try
        {
            var now = DateTime.UtcNow;

            // Fetch a batch of pending items ready for delivery
            var pendingItems = await _context.WebhookEventQueues
                .Include(q => q.WebhookConfig)
                .Where(q => q.Status == "Pending" && q.NextRetryAt <= now)
                .OrderBy(q => q.NextRetryAt)
                .Take(batchSize)
                .ToListAsync();

            if (pendingItems.Count == 0)
                return;

            _logger.LogInformation(
                "Processing {Count} pending webhook queue items", pendingItems.Count);

            foreach (var item in pendingItems)
            {
                await ProcessQueueItemAsync(item);
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending webhook events");
        }
    }

    /// <inheritdoc />
    public async Task<(bool Success, int? StatusCode, string? ResponseBody, string Message)> TestWebhookAsync(long webhookId)
    {
        try
        {
            var webhook = await _context.WebhookConfigs
                .AsNoTracking()
                .Where(w => w.WebhookId == webhookId && w.IsDeleted != true)
                .FirstOrDefaultAsync();

            if (webhook == null)
            {
                return (false, null, null, "Webhook configuration not found.");
            }

            // Build a sample LeadAcquired test payload
            var testPayload = new WebhookEventPayloadDto
            {
                EventId = Guid.NewGuid().ToString(),
                EventType = WebhookEventTypes.LeadAcquired,
                Timestamp = DateTime.UtcNow,
                Lead = new WebhookLeadDataDto
                {
                    LeadId = 0,
                    FirstName = "Test",
                    LastName = "Lead",
                    Email = "test@example.com",
                    Phone = "+1-555-0100",
                    Source = "API",
                    Status = "New",
                    OwnerId = webhook.UserId,
                    AgencyId = webhook.AgencyId,
                    CreatedAt = DateTime.UtcNow
                }
            };

            var payloadJson = JsonSerializer.Serialize(testPayload, JsonOpts);
            var signature = _signatureService.ComputeSignature(payloadJson, webhook.Secret);

            var (success, statusCode, responseBody) = await SendWebhookRequestAsync(
                webhook.Url, payloadJson, signature, WebhookEventTypes.LeadAcquired);

            // Log the test attempt
            var log = new WebhookLog
            {
                WebhookConfigId = webhookId,
                AgencyId = webhook.AgencyId,
                UserId = webhook.UserId,
                Direction = "Outbound",
                EventType = "test",
                Payload = payloadJson,
                StatusCode = statusCode,
                IsSuccess = success,
                CreatedAt = DateTime.UtcNow
            };
            _context.WebhookLogs.Add(log);
            await _context.SaveChangesAsync();

            var message = success
                ? $"Delivered successfully ({statusCode} OK)"
                : statusCode.HasValue
                    ? $"Recipient returned {statusCode}"
                    : "Network error or timeout";

            return (success, statusCode, responseBody, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing webhook WebhookId={WebhookId}", webhookId);
            return (false, null, null, $"Internal error: {ex.Message}");
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Processes a single queue item: attempts delivery, updates status/retry fields.
    /// </summary>
    private async Task ProcessQueueItemAsync(WebhookEventQueue item)
    {
        var webhook = item.WebhookConfig;

        // Skip if webhook config was soft-deleted or deactivated since enqueue
        if (webhook == null || !webhook.IsActive || webhook.IsDeleted == true)
        {
            item.Status = "Failed";
            _logger.LogWarning(
                "Skipping webhook event queue item {QueueId}: webhook {WebhookId} is inactive or deleted",
                item.WebhookEventQueueId, item.WebhookConfigId);
            return;
        }

        try
        {
            // Rebuild the full payload from stored JSON
            var leadData = JsonSerializer.Deserialize<WebhookLeadDataDto>(item.LeadDataJson, JsonOpts)
                ?? throw new InvalidOperationException("Failed to deserialize lead data from queue item.");

            var payload = new WebhookEventPayloadDto
            {
                EventId = Guid.NewGuid().ToString(),
                EventType = item.EventType,
                Timestamp = DateTime.UtcNow,
                Lead = leadData
            };

            var payloadJson = JsonSerializer.Serialize(payload, JsonOpts);
            var signature = _signatureService.ComputeSignature(payloadJson, webhook.Secret);

            var (success, statusCode, _) = await SendWebhookRequestAsync(
                webhook.Url, payloadJson, signature, item.EventType);

            item.AttemptCount++;

            // Log every attempt
            _context.WebhookLogs.Add(new WebhookLog
            {
                WebhookConfigId = item.WebhookConfigId,
                AgencyId = webhook.AgencyId,
                UserId = webhook.UserId,
                Direction = "Outbound",
                EventType = item.EventType,
                Payload = payloadJson,
                StatusCode = statusCode,
                IsSuccess = success,
                CreatedAt = DateTime.UtcNow
            });

            if (success)
            {
                item.Status = "Completed";
                _logger.LogInformation(
                    "Webhook delivered: QueueId={QueueId}, WebhookId={WebhookId}, EventType={EventType}, Attempt={Attempt}",
                    item.WebhookEventQueueId, item.WebhookConfigId, item.EventType, item.AttemptCount);
            }
            else
            {
                // Permanent client errors (4xx) — don't retry
                if (statusCode.HasValue && statusCode.Value >= 400 && statusCode.Value < 500)
                {
                    item.Status = "Failed";
                    _logger.LogWarning(
                        "Webhook permanent failure (4xx): QueueId={QueueId}, WebhookId={WebhookId}, StatusCode={StatusCode}",
                        item.WebhookEventQueueId, item.WebhookConfigId, statusCode);
                }
                else
                {
                    // Temporary error — schedule retry or fail if max attempts reached
                    ScheduleRetryOrFail(item);
                }
            }
        }
        catch (Exception ex)
        {
            item.AttemptCount++;
            _logger.LogError(ex,
                "Exception delivering webhook: QueueId={QueueId}, WebhookId={WebhookId}, Attempt={Attempt}",
                item.WebhookEventQueueId, item.WebhookConfigId, item.AttemptCount);

            ScheduleRetryOrFail(item);
        }
    }

    /// <summary>
    /// Either schedules the next retry with exponential backoff or marks the item as Failed
    /// if max attempts have been exhausted.
    /// </summary>
    private void ScheduleRetryOrFail(WebhookEventQueue item)
    {
        if (item.AttemptCount >= MaxAttempts)
        {
            item.Status = "Failed";
            _logger.LogError(
                "Webhook event permanently failed after {MaxAttempts} attempts: QueueId={QueueId}, WebhookId={WebhookId}, EventType={EventType}",
                MaxAttempts, item.WebhookEventQueueId, item.WebhookConfigId, item.EventType);
        }
        else
        {
            // Use the attempt count (already incremented) to look up delay
            var delayIndex = Math.Min(item.AttemptCount - 1, RetryDelays.Length - 1);
            var delay = RetryDelays[delayIndex];
            item.NextRetryAt = DateTime.UtcNow.Add(delay);
            item.Status = "Pending";

            _logger.LogWarning(
                "Webhook delivery failed (attempt {Attempt}/{Max}): QueueId={QueueId}, retrying in {Delay}",
                item.AttemptCount, MaxAttempts, item.WebhookEventQueueId, delay);
        }
    }

    /// <summary>
    /// Sends a single HTTP POST to the webhook URL with the given payload and signature.
    /// Returns (success, statusCode, responseBody). Never throws.
    /// </summary>
    private async Task<(bool Success, int? StatusCode, string? ResponseBody)> SendWebhookRequestAsync(
        string url, string payloadJson, string signature, string eventType)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = HttpTimeout;

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

            // HMAC-SHA256 signature header
            request.Headers.TryAddWithoutValidation("X-Webhook-Signature", signature);
            request.Headers.TryAddWithoutValidation("X-Event-Type", eventType);
            request.Headers.TryAddWithoutValidation("User-Agent", "EliteLeads-Webhook/1.0");

            using var response = await client.SendAsync(request);
            var statusCode = (int)response.StatusCode;
            var body = await response.Content.ReadAsStringAsync();

            // Trim response body to avoid storing huge payloads
            if (body.Length > MaxResponseBodyChars)
                body = body[..MaxResponseBodyChars] + "...[truncated]";

            return (response.IsSuccessStatusCode, statusCode, body);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException || !ex.CancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Webhook HTTP timeout for URL={Url}", url);
            return (false, null, "Timeout");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Webhook HTTP network error for URL={Url}", url);
            return (false, null, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error sending webhook to URL={Url}", url);
            return (false, null, ex.Message);
        }
    }

    /// <summary>
    /// Maps a Lead entity to WebhookLeadDataDto for the event payload.
    /// Company and Source/Status labels are resolved if navigation properties are loaded;
    /// otherwise the raw IDs are omitted (the caller may load them if needed).
    /// </summary>
    private static WebhookLeadDataDto MapLeadToDto(Lead lead) => new()
    {
        LeadId = lead.LeadId,
        FirstName = lead.FirstName,
        LastName = lead.LastName,
        Email = lead.Email,
        Phone = lead.Phone,
        Company = lead.Company?.CompanyName,
        Source = lead.Source?.DisplayText,
        Status = lead.Status?.DisplayText,
        OwnerId = lead.OwnerId,
        AgencyId = lead.AgencyId,
        CreatedAt = lead.CreatedAt
    };

    /// <summary>
    /// Checks whether the EventTypes JSON array stored on WebhookConfig includes
    /// the given event type. Identical to the pattern used in WebhookService.
    /// </summary>
    private bool ContainsEventType(string eventTypesJson, string eventType)
    {
        try
        {
            var types = JsonSerializer.Deserialize<string[]>(eventTypesJson) ?? Array.Empty<string>();
            return types.Contains(eventType, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
