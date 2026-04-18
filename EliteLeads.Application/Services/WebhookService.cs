using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using System.Buffers;
using System.Globalization;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing outbound webhooks that EliteLeads fires on events.
/// Handles webhook registration, updates, deletion, retrieval, and payload delivery with HMAC signing.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public class WebhookService : IWebhookService
{
    private readonly IRepository<WebhookConfig> _webhookRepository;
    private readonly IRepository<WebhookLog> _logRepository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebhookService> _logger;
    private readonly EliteLeadsDbContext _context;
    private const int MaxPayloadSizeBytes = 1024 * 1024; // 1 MB
    private const int MaxRetries = 3;

    public WebhookService(
        IRepository<WebhookConfig> webhookRepository,
        IRepository<WebhookLog> logRepository,
        IHttpClientFactory httpClientFactory,
        ILogger<WebhookService> logger,
        EliteLeadsDbContext context)
    {
        _webhookRepository = webhookRepository ?? throw new ArgumentNullException(nameof(webhookRepository));
        _logRepository = logRepository ?? throw new ArgumentNullException(nameof(logRepository));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Creates a new webhook configuration for the specified agency/user.
    /// Validates URL format and generates a random secret if not provided.
    /// </summary>
    public async Task<WebhookConfigDto> CreateWebhookAsync(long? agencyId, long userId, string url, string[] eventTypes, string? secret = null)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("Url cannot be null or empty.", nameof(url));
        }

        if (!IsValidUrl(url))
        {
            _logger.LogWarning("Invalid webhook URL format: {Url}", url);
            throw new ArgumentException("Url must be a valid HTTP/HTTPS URL.", nameof(url));
        }

        if (eventTypes == null || eventTypes.Length == 0)
        {
            throw new ArgumentException("At least one event type must be provided.", nameof(eventTypes));
        }

        // Validate all event types are valid
        foreach (var eventType in eventTypes)
        {
            if (!WebhookEventTypes.IsValid(eventType))
            {
                _logger.LogWarning("Invalid webhook event type: {EventType}", eventType);
                throw new ArgumentException($"Event type '{eventType}' is not valid.", nameof(eventTypes));
            }
        }

        // Generate secret if not provided
        var finalSecret = string.IsNullOrWhiteSpace(secret) ? GenerateRandomSecret(32) : secret;

        // Serialize event types as JSON array
        var eventTypesJson = JsonSerializer.Serialize(eventTypes);

        // Create entity
        var webhook = new WebhookConfig
        {
            AgencyId = agencyId,
            UserId = userId,
            Url = url,
            EventTypes = eventTypesJson,
            Secret = finalSecret,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        // Save to database
        await _webhookRepository.AddAsync(webhook);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Webhook created: WebhookId={WebhookId}, AgencyId={AgencyId}, UserId={UserId}, Url={Url}, EventCount={EventCount}",
            webhook.WebhookId, agencyId, userId, url, eventTypes.Length);

        return MapToDto(webhook);
    }

    /// <summary>
    /// Updates an existing webhook configuration.
    /// Validates ownership before updating. Only provided fields are updated.
    /// </summary>
    public async Task<WebhookConfigDto> UpdateWebhookAsync(long webhookId, long requestingUserId, long? requestingAgencyId,
        string? url = null, string[]? eventTypes = null, string? secret = null)
    {
        // Validate input
        if (webhookId <= 0)
        {
            throw new ArgumentException("WebhookId must be greater than 0.", nameof(webhookId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Validate URL if provided
        if (!string.IsNullOrWhiteSpace(url) && !IsValidUrl(url))
        {
            _logger.LogWarning("Invalid webhook URL format: {Url}", url);
            throw new ArgumentException("Url must be a valid HTTP/HTTPS URL.", nameof(url));
        }

        // Validate event types if provided
        if (eventTypes != null)
        {
            if (eventTypes.Length == 0)
            {
                throw new ArgumentException("At least one event type must be provided.", nameof(eventTypes));
            }

            foreach (var eventType in eventTypes)
            {
                if (!WebhookEventTypes.IsValid(eventType))
                {
                    _logger.LogWarning("Invalid webhook event type: {EventType}", eventType);
                    throw new ArgumentException($"Event type '{eventType}' is not valid.", nameof(eventTypes));
                }
            }
        }

        // Get the webhook using database-level filtering
        var webhooks = await _webhookRepository.GetAsync(w => w.WebhookId == webhookId && w.IsDeleted != true);
        var webhook = webhooks.FirstOrDefault();

        if (webhook == null)
        {
            _logger.LogWarning("Webhook not found for update: WebhookId={WebhookId}", webhookId);
            throw new KeyNotFoundException("Webhook not found");
        }

        // Validate ownership: webhook must belong to requesting user
        if (webhook.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized webhook update attempt: WebhookId={WebhookId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                webhookId, requestingUserId, webhook.UserId);
            throw new UnauthorizedAccessException("User cannot update another user's webhook");
        }

        // Validate agency ownership if applicable
        if (webhook.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || webhook.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency webhook update attempt: WebhookId={WebhookId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    webhookId, requestingAgencyId, webhook.AgencyId);
                throw new UnauthorizedAccessException("User cannot update webhook from different agency");
            }
        }

        // Update fields if provided
        if (!string.IsNullOrWhiteSpace(url))
        {
            webhook.Url = url;
        }

        if (eventTypes != null)
        {
            webhook.EventTypes = JsonSerializer.Serialize(eventTypes);
        }

        if (!string.IsNullOrWhiteSpace(secret))
        {
            webhook.Secret = secret;
        }

        webhook.UpdatedAt = DateTime.UtcNow;

        // Save changes
        _webhookRepository.Update(webhook);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Webhook updated: WebhookId={WebhookId}, UserId={UserId}, AgencyId={AgencyId}",
            webhookId, requestingUserId, requestingAgencyId);

        return MapToDto(webhook);
    }

    /// <summary>
    /// Soft-deletes a webhook by setting IsDeleted = true.
    /// Validates ownership before deletion.
    /// </summary>
    public async Task<bool> DeleteWebhookAsync(long webhookId, long requestingUserId, long? requestingAgencyId)
    {
        // Validate input
        if (webhookId <= 0)
        {
            throw new ArgumentException("WebhookId must be greater than 0.", nameof(webhookId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Get the webhook using database-level filtering
        var webhooks = await _webhookRepository.GetAsync(w => w.WebhookId == webhookId && w.IsDeleted != true);
        var webhook = webhooks.FirstOrDefault();

        if (webhook == null)
        {
            _logger.LogWarning("Webhook not found for deletion: WebhookId={WebhookId}", webhookId);
            throw new KeyNotFoundException("Webhook not found");
        }

        // Validate ownership: webhook must belong to requesting user
        if (webhook.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized webhook deletion attempt: WebhookId={WebhookId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                webhookId, requestingUserId, webhook.UserId);
            throw new UnauthorizedAccessException("User cannot delete another user's webhook");
        }

        // Validate agency ownership if applicable
        if (webhook.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || webhook.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency webhook deletion attempt: WebhookId={WebhookId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    webhookId, requestingAgencyId, webhook.AgencyId);
                throw new UnauthorizedAccessException("User cannot delete webhook from different agency");
            }
        }

        // Soft delete
        webhook.IsDeleted = true;
        _webhookRepository.Update(webhook);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Webhook deleted: WebhookId={WebhookId}, UserId={UserId}, AgencyId={AgencyId}",
            webhookId, requestingUserId, requestingAgencyId);

        return true;
    }

    /// <summary>
    /// Retrieves all active, non-deleted webhooks that are subscribed to a specific event type.
    /// Filters by AgencyId and UserId for multi-tenancy.
    /// </summary>
    public async Task<IReadOnlyList<WebhookConfig>> GetActiveWebhooksAsync(string eventType, long? agencyId = null, long? userId = null)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("EventType cannot be null or empty.", nameof(eventType));
        }

        if (!WebhookEventTypes.IsValid(eventType))
        {
            _logger.LogWarning("Invalid event type for webhook lookup: {EventType}", eventType);
            throw new ArgumentException($"Event type '{eventType}' is not valid.", nameof(eventType));
        }

        // Build predicate for database-level filtering
        Expression<Func<WebhookConfig, bool>> predicate;

        if (agencyId.HasValue && agencyId > 0)
        {
            // Filter by agency, user (if provided), active, and non-deleted
            if (userId.HasValue && userId > 0)
            {
                predicate = w => w.AgencyId == agencyId && w.UserId == userId && w.IsActive && w.IsDeleted != true;
            }
            else
            {
                predicate = w => w.AgencyId == agencyId && w.IsActive && w.IsDeleted != true;
            }
        }
        else if (userId.HasValue && userId > 0)
        {
            // Filter by user only, active, and non-deleted
            predicate = w => w.AgencyId == null && w.UserId == userId && w.IsActive && w.IsDeleted != true;
        }
        else
        {
            // Get all active non-deleted webhooks
            predicate = w => w.IsActive && w.IsDeleted != true;
        }

        // Get webhooks matching the predicate
        var webhooks = await _webhookRepository.GetAsync(predicate);

        // Filter in-memory for EventTypes JSON array containing the target event
        var activeWebhooks = webhooks.Where(w => ContainsEventType(w.EventTypes, eventType)).ToList();

        _logger.LogInformation(
            "Active webhooks retrieved: EventType={EventType}, AgencyId={AgencyId}, UserId={UserId}, Count={Count}",
            eventType, agencyId, userId, activeWebhooks.Count);

        return activeWebhooks.AsReadOnly();
    }

    /// <summary>
    /// Retrieves all active webhooks for the specified agency and user.
    /// Returns all webhooks without filtering by event type.
    /// </summary>
    public async Task<List<WebhookConfigDto>> GetAllWebhooksAsync(long? agencyId, long userId)
    {
        // Validate inputs
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        try
        {
            // Build predicate for database-level filtering
            Expression<Func<WebhookConfig, bool>> predicate;

            if (agencyId.HasValue && agencyId > 0)
            {
                // Filter by agency and user, active, and non-deleted
                predicate = w => w.AgencyId == agencyId && w.UserId == userId && w.IsActive && w.IsDeleted != true;
            }
            else
            {
                // Filter by user only (solo webhooks), active, and non-deleted
                predicate = w => w.AgencyId == null && w.UserId == userId && w.IsActive && w.IsDeleted != true;
            }

            // Database query: Get all active webhooks for the user/agency
            var webhooks = await _webhookRepository.GetAsync(predicate);

            // Convert to DTOs
            var dtos = webhooks.Select(w => MapToDto(w)).ToList();

            _logger.LogInformation(
                "Retrieved {Count} webhooks for user {UserId}, agency {AgencyId}",
                dtos.Count, userId, agencyId);

            return dtos;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving webhooks for user {UserId}, agency {AgencyId}",
                userId, agencyId);
            throw;
        }
    }

    /// <summary>
    /// Fires a webhook by sending an HTTP POST request with HMAC-SHA256 signed payload.
    /// Implements retry logic with exponential backoff and payload sanitization before logging.
    /// Logs the attempt (success/failure) in WebhookLog.
    /// </summary>
    public async Task<bool> FireWebhookAsync(long webhookId, string eventType, object payload)
    {
        // Validate input
        if (webhookId <= 0)
        {
            throw new ArgumentException("WebhookId must be greater than 0.", nameof(webhookId));
        }

        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("EventType cannot be null or empty.", nameof(eventType));
        }

        if (payload == null)
        {
            throw new ArgumentException("Payload cannot be null.", nameof(payload));
        }

        // Get the webhook
        var webhooks = await _webhookRepository.GetAsync(w => w.WebhookId == webhookId && w.IsDeleted != true && w.IsActive);
        var webhook = webhooks.FirstOrDefault();

        if (webhook == null)
        {
            _logger.LogWarning("Webhook not found or inactive for firing: WebhookId={WebhookId}", webhookId);
            return false;
        }

        try
        {
            // Serialize payload to JSON
            var payloadJson = payload is string ? (string)payload : JsonSerializer.Serialize(payload);

            // Validate payload size
            if (payloadJson.Length > MaxPayloadSizeBytes)
            {
                _logger.LogError("Webhook payload exceeds maximum size: WebhookId={WebhookId}, Size={Size}MB, MaxSize={MaxSize}MB",
                    webhookId, payloadJson.Length / (1024 * 1024), MaxPayloadSizeBytes / (1024 * 1024));

                var oversizedLog = new WebhookLog
                {
                    AgencyId = webhook.AgencyId,
                    UserId = webhook.UserId,
                    WebhookConfigId = webhookId,
                    Direction = "Outbound",
                    EventType = eventType,
                    Payload = "***PAYLOAD_SIZE_EXCEEDED***",
                    StatusCode = null,
                    IsSuccess = false,
                    CreatedAt = DateTime.UtcNow
                };
                await _logRepository.AddAsync(oversizedLog);
                await _context.SaveChangesAsync();
                return false;
            }

            // Calculate HMAC-SHA256 signature
            var signature = CalculateHmacSignature(payloadJson, webhook.Secret ?? string.Empty);

            // Fire webhook with retry logic
            var (success, statusCode) = await FireWebhookWithRetryAsync(webhook, eventType, payloadJson, signature);

            // Sanitize payload before logging
            var sanitizedPayload = SanitizePayload(payloadJson);

            // Log the webhook delivery attempt
            var log = new WebhookLog
            {
                WebhookConfigId = webhookId,
                AgencyId = webhook.AgencyId,
                UserId = webhook.UserId,
                Direction = "Outbound",
                EventType = eventType,
                Payload = sanitizedPayload,
                StatusCode = statusCode,
                IsSuccess = success,
                CreatedAt = DateTime.UtcNow
            };

            await _logRepository.AddAsync(log);
            await _context.SaveChangesAsync();

            if (success)
            {
                _logger.LogInformation(
                    "Webhook fired successfully: WebhookId={WebhookId}, EventType={EventType}, StatusCode={StatusCode}",
                    webhookId, eventType, statusCode);
            }
            else
            {
                _logger.LogWarning(
                    "Webhook delivery failed after {MaxAttempts} attempts: WebhookId={WebhookId}, EventType={EventType}, LastStatusCode={StatusCode}",
                    MaxRetries, webhookId, eventType, statusCode);
            }

            return success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error firing webhook: WebhookId={WebhookId}, EventType={EventType}",
                webhookId, eventType);

            // Log the failed attempt with sanitized payload
            try
            {
                var payloadJson = payload is string ? (string)payload : JsonSerializer.Serialize(payload);
                var sanitizedPayload = SanitizePayload(payloadJson);

                var log = new WebhookLog
                {
                    WebhookConfigId = webhookId,
                    AgencyId = webhook.AgencyId,
                    UserId = webhook.UserId,
                    Direction = "Outbound",
                    EventType = eventType,
                    Payload = sanitizedPayload,
                    StatusCode = null,
                    IsSuccess = false,
                    CreatedAt = DateTime.UtcNow
                };

                await _logRepository.AddAsync(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception logEx)
            {
                _logger.LogError(logEx, "Failed to log webhook delivery error");
            }

            return false;
        }
    }

    /// <summary>
    /// Fires a webhook with exponential backoff retry logic.
    /// Retries up to MaxRetries times on temporary errors (5xx, network errors).
    /// Does not retry on permanent client errors (4xx).
    /// </summary>
    private async Task<(bool Success, int? StatusCode)> FireWebhookWithRetryAsync(WebhookConfig webhook, string eventType, string payloadJson, string signature)
    {
        var delay = TimeSpan.FromSeconds(1);

        for (int attempt = 0; attempt < MaxRetries; attempt++)
        {
            try
            {
                var (success, statusCode) = await SendWebhookAsync(webhook, eventType, payloadJson, signature);

                // Success or permanent client error (4xx) - don't retry
                if (success || (statusCode.HasValue && statusCode.Value >= 400 && statusCode.Value < 500))
                {
                    return (success, statusCode);
                }

                // Temporary error (5xx, timeout, network) - retry
                if (attempt < MaxRetries - 1)
                {
                    _logger.LogInformation(
                        "Webhook delivery failed (attempt {Attempt}/{MaxAttempts}): StatusCode={StatusCode}. Retrying in {DelaySeconds}s...",
                        attempt + 1, MaxRetries, statusCode, delay.TotalSeconds);
                    await Task.Delay(delay);
                    delay = delay.Multiply(2); // exponential backoff
                }

                return (success, statusCode);
            }
            catch (HttpRequestException ex) when (attempt < MaxRetries - 1)
            {
                _logger.LogWarning(ex, "Network error firing webhook (attempt {Attempt}/{MaxAttempts}). Retrying in {DelaySeconds}s...",
                    attempt + 1, MaxRetries, delay.TotalSeconds);
                await Task.Delay(delay);
                delay = delay.Multiply(2);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Network error firing webhook (attempt {Attempt}/{MaxAttempts}). Max retries exceeded.",
                    attempt + 1, MaxRetries);
                return (false, null);
            }
            catch (TaskCanceledException ex) when (attempt < MaxRetries - 1)
            {
                _logger.LogWarning(ex, "Timeout firing webhook (attempt {Attempt}/{MaxAttempts}). Retrying in {DelaySeconds}s...",
                    attempt + 1, MaxRetries, delay.TotalSeconds);
                await Task.Delay(delay);
                delay = delay.Multiply(2);
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout firing webhook (attempt {Attempt}/{MaxAttempts}). Max retries exceeded.",
                    attempt + 1, MaxRetries);
                return (false, null);
            }
        }

        return (false, null);
    }

    /// <summary>
    /// Sends a single webhook HTTP POST request without retry logic.
    /// Returns tuple of (success, statusCode).
    /// </summary>
    private async Task<(bool Success, int? StatusCode)> SendWebhookAsync(WebhookConfig webhook, string eventType, string payloadJson, string signature)
    {
        using (var client = _httpClientFactory.CreateClient())
        {
            client.Timeout = TimeSpan.FromSeconds(30);

            using (var request = new HttpRequestMessage(HttpMethod.Post, webhook.Url))
            {
                request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
                request.Headers.Add("X-Signature", signature);
                request.Headers.Add("X-Event-Type", eventType);

                using (var response = await client.SendAsync(request))
                {
                    var isSuccess = response.IsSuccessStatusCode;
                    var statusCode = (int)response.StatusCode;
                    return (isSuccess, statusCode);
                }
            }
        }
    }

    /// <summary>
    /// Sanitizes webhook payload by redacting sensitive fields before logging.
    /// Removes or masks: password, token, secret, apikey, ssn, creditcard, email.
    /// </summary>
    private string SanitizePayload(string payloadJson)
    {
        try
        {
            using (JsonDocument doc = JsonDocument.Parse(payloadJson))
            {
                var buffer = new ArrayBufferWriter<byte>();
                using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = false }))
                {
                    var sensitiveFields = new[] { "password", "token", "secret", "apikey", "ssn", "creditcard", "email" };
                    SanitizeJsonElement(doc.RootElement, writer, sensitiveFields);
                    writer.Flush();
                }
                return Encoding.UTF8.GetString(buffer.WrittenMemory.Span);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to sanitize webhook payload. Returning masked payload.");
            return "***PAYLOAD_SANITIZATION_FAILED***";
        }
    }

    /// <summary>
    /// Recursively sanitizes JSON elements by redacting sensitive field values.
    /// </summary>
    private void SanitizeJsonElement(JsonElement element, Utf8JsonWriter writer, string[] sensitiveFields)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var prop in element.EnumerateObject())
                {
                    writer.WritePropertyName(prop.Name);
                    if (sensitiveFields.Contains(prop.Name.ToLowerInvariant()))
                    {
                        writer.WriteStringValue("***REDACTED***");
                    }
                    else
                    {
                        SanitizeJsonElement(prop.Value, writer, sensitiveFields);
                    }
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    SanitizeJsonElement(item, writer, sensitiveFields);
                }
                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    /// <summary>
    /// Calculates HMAC-SHA256 signature for webhook payload.
    /// </summary>
    private string CalculateHmacSignature(string payload, string secret)
    {
        using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }

    /// <summary>
    /// Generates a random secret string of the specified length.
    /// </summary>
    private string GenerateRandomSecret(int length)
    {
        const string validChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        using (var rng = new RNGCryptoServiceProvider())
        {
            var buffer = new byte[length];
            rng.GetBytes(buffer);

            var result = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                result.Append(validChars[buffer[i] % validChars.Length]);
            }

            return result.ToString();
        }
    }

    /// <summary>
    /// Validates that a URL is a valid HTTP/HTTPS URL.
    /// </summary>
    private bool IsValidUrl(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult) &&
               (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>
    /// Checks if the EventTypes JSON array contains the specified event type.
    /// </summary>
    private bool ContainsEventType(string eventTypesJson, string eventType)
    {
        try
        {
            var eventTypes = JsonSerializer.Deserialize<string[]>(eventTypesJson) ?? Array.Empty<string>();
            return eventTypes.Contains(eventType);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Retrieves a webhook by ID with ownership validation.
    /// </summary>
    public async Task<WebhookConfig> GetWebhookByIdAsync(long webhookId, long userId, long? agencyId)
    {
        // Validate input
        if (webhookId <= 0)
        {
            throw new ArgumentException("WebhookId must be greater than 0.", nameof(webhookId));
        }

        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        // Get the webhook
        var webhooks = await _webhookRepository.GetAsync(w => w.WebhookId == webhookId && w.IsDeleted != true);
        var webhook = webhooks.FirstOrDefault();

        if (webhook == null)
        {
            _logger.LogWarning("Webhook not found for retrieval: WebhookId={WebhookId}", webhookId);
            throw new KeyNotFoundException($"Webhook {webhookId} not found.");
        }

        // Validate ownership: webhook must belong to requesting user
        if (webhook.UserId != userId)
        {
            _logger.LogWarning(
                "Unauthorized webhook retrieval attempt: WebhookId={WebhookId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                webhookId, userId, webhook.UserId);
            throw new UnauthorizedAccessException("User cannot access another user's webhook");
        }

        // Validate agency ownership if applicable
        if (webhook.AgencyId.HasValue)
        {
            if (!agencyId.HasValue || webhook.AgencyId != agencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency webhook retrieval attempt: WebhookId={WebhookId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    webhookId, agencyId, webhook.AgencyId);
                throw new UnauthorizedAccessException("User cannot access webhook from different agency");
            }
        }

        return webhook;
    }

    /// <summary>
    /// Maps a WebhookConfig entity to a WebhookConfigDto.
    /// </summary>
    private WebhookConfigDto MapToDto(WebhookConfig webhook)
    {
        string[]? eventTypes = null;
        try
        {
            eventTypes = JsonSerializer.Deserialize<string[]>(webhook.EventTypes) ?? Array.Empty<string>();
        }
        catch
        {
            eventTypes = Array.Empty<string>();
        }

        // Create masked secret (show last 6 chars)
        string? secretMask = null;
        if (!string.IsNullOrWhiteSpace(webhook.Secret))
        {
            var secretLength = webhook.Secret.Length;
            if (secretLength > 6)
            {
                secretMask = "whk_" + new string('*', secretLength - 6) + webhook.Secret.Substring(secretLength - 6);
            }
            else
            {
                secretMask = "whk_" + new string('*', secretLength);
            }
        }

        return new WebhookConfigDto
        {
            WebhookId = webhook.WebhookId,
            Url = webhook.Url,
            EventTypes = eventTypes,
            IsActive = webhook.IsActive,
            CreatedAt = webhook.CreatedAt,
            UpdatedAt = webhook.UpdatedAt,
            SecretMask = secretMask
        };
    }
}
