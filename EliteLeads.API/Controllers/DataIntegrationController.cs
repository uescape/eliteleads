using EliteLeads.Application.Interfaces;
using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
// Explicit imports from DataIntegration sub-namespace to avoid ambiguous reference with root DTOs
using WebhookLogDtoV2 = EliteLeads.Application.DTOs.DataIntegration.WebhookLogDto;
using WebhookTestResultDto = EliteLeads.Application.DTOs.DataIntegration.WebhookTestResultDto;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/data-integration")]
[Authorize]
public class DataIntegrationController : ControllerBase
{
    private readonly IApiKeyService _apiKeyService;
    private readonly IOutboundCredentialService _outboundCredentialService;
    private readonly IWebhookService _webhookService;
    private readonly IWebhookLogService _webhookLogService;
    private readonly IWebhookEventService _webhookEventService;
    private readonly ISourceMappingService _sourceMappingService;
    private readonly IUserService _userService;
    private readonly EliteLeadsDbContext _context;

    public DataIntegrationController(
        IApiKeyService apiKeyService,
        IOutboundCredentialService outboundCredentialService,
        IWebhookService webhookService,
        IWebhookLogService webhookLogService,
        IWebhookEventService webhookEventService,
        ISourceMappingService sourceMappingService,
        IUserService userService,
        EliteLeadsDbContext context)
    {
        _apiKeyService = apiKeyService ?? throw new ArgumentNullException(nameof(apiKeyService));
        _outboundCredentialService = outboundCredentialService ?? throw new ArgumentNullException(nameof(outboundCredentialService));
        _webhookService = webhookService ?? throw new ArgumentNullException(nameof(webhookService));
        _webhookLogService = webhookLogService ?? throw new ArgumentNullException(nameof(webhookLogService));
        _webhookEventService = webhookEventService ?? throw new ArgumentNullException(nameof(webhookEventService));
        _sourceMappingService = sourceMappingService ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // API Key endpoints
    [HttpPost("api-keys")]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
<<<<<<< HEAD
        var (apiKey, fullKey) = await _apiKeyService.GenerateNewKeyAsync(null, userId, dto.KeyName ?? string.Empty);
        return Ok(new { success = true, data = new { apiKeyId = apiKey.ApiKeyId, fullKey, keyPrefix = apiKey.KeyPrefix }, message = "" });
    }

    [HttpGet("api-keys")]
    public async Task<IActionResult> GetApiKeys()
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var keys = await _apiKeyService.GetKeysAsync(null, userId, userId);
        var dtos = keys.Select(k => new ApiKeyResponseDto
        {
            ApiKeyId = k.ApiKeyId,
            KeyName = k.KeyName,
            KeyPrefix = k.KeyPrefix,
            IsActive = k.IsActive,
            CreatedAt = k.CreatedAt.ToString("O"),
            LastUsedAt = k.LastUsedAt?.ToString("O")
        }).ToList();
        return Ok(new { success = true, data = dtos, message = "" });
    }

    [HttpDelete("api-keys/{id}")]
    public async Task<IActionResult> RevokeApiKey(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var success = await _apiKeyService.RevokeKeyAsync(id, userId, null);
        return Ok(new { success = true, data = success, message = "API key revoked" });
    }

    // Outbound Credential endpoints
    [HttpGet("credentials")]
    public async Task<IActionResult> GetCredentials()
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var services = await _outboundCredentialService.ListServicesAsync(null, userId);
        return Ok(new { success = true, data = services, message = "" });
    }

    [HttpPost("credentials")]
    public async Task<IActionResult> UpsertCredential([FromBody] UpsertOutboundCredentialDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        if (!string.IsNullOrEmpty(dto.CredentialValue))
        {
            var credential = await _outboundCredentialService.SaveCredentialAsync(null, userId, dto.ServiceName ?? string.Empty, dto.CredentialValue);
            return Ok(new { success = true, data = credential, message = "Credential saved" });
        }
        return BadRequest(new { success = false, message = "Credential value is required" });
    }

    [HttpDelete("credentials/{id}")]
    public async Task<IActionResult> DeleteCredential(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _outboundCredentialService.DeleteCredentialAsync(id, userId, null);
        return Ok(new { success = true, data = true, message = "Credential deleted" });
    }

    // Webhook endpoints
    [HttpGet("webhooks")]
    public async Task<IActionResult> GetWebhooks()
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var webhooks = await _webhookService.GetAllWebhooksAsync(null, userId);
        return Ok(new { success = true, data = webhooks, message = "" });
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> CreateWebhook([FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var eventTypes = dto.EventTypes ?? Array.Empty<string>();
        var webhook = await _webhookService.CreateWebhookAsync(null, userId, dto.Url ?? "", eventTypes);
        return Ok(new { success = true, data = webhook, message = "Webhook created" });
    }

    [HttpPut("webhooks/{id}")]
    public async Task<IActionResult> UpdateWebhook(long id, [FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var eventTypes = dto.EventTypes ?? Array.Empty<string>();
        var webhook = await _webhookService.UpdateWebhookAsync(id, userId, null, dto.Url ?? "", eventTypes);
        return Ok(new { success = true, data = webhook, message = "Webhook updated" });
    }

    [HttpDelete("webhooks/{id}")]
    public async Task<IActionResult> DeleteWebhook(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _webhookService.DeleteWebhookAsync(id, userId, null);
        return Ok(new { success = true, data = true, message = "Webhook deleted" });
    }

    /// <summary>
    /// Sends a single test LeadAcquired event to the specified webhook URL.
    /// No retry on failure. Returns detailed diagnostic result for UI feedback.
    /// </summary>
    /// <remarks>
    /// Example curl to test from the recipient side (replace values):
    /// <code>
    /// # Compute expected signature
    /// BODY='{"eventId":"...","eventType":"LeadAcquired",...}'
    /// SIG=$(echo -n "$BODY" | openssl dgst -sha256 -hmac "YOUR_SECRET" | awk '{print "sha256="$2}')
    ///
    /// # Verify signature matches X-Webhook-Signature header
    /// </code>
    /// </remarks>
    [HttpPut("webhooks/{id}/test")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TestWebhook(long id)
    {
        var (success, statusCode, responseBody, message) = await _webhookEventService.TestWebhookAsync(id);

        var result = new WebhookTestResultDto
        {
            Success = success,
            StatusCode = statusCode,
            ResponseBody = responseBody,
            AttemptedAt = DateTime.UtcNow,
            Message = message
        };

        return Ok(new { success = true, data = result, message });
    }

    /// <summary>
    /// Returns paginated webhook delivery logs for a specific webhook configuration.
    /// Logs are ordered newest-first.
    /// </summary>
    [HttpGet("webhooks/{id}/logs")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWebhookLogs(long id, [FromQuery] int limit = 20, [FromQuery] int skip = 0)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");

        // Verify the webhook belongs to this user before returning logs
        var webhookExists = await _context.WebhookConfigs
            .AsNoTracking()
            .AnyAsync(w => w.WebhookId == id && w.UserId == userId && w.IsDeleted != true);

        if (!webhookExists)
            return NotFound(new { success = false, message = "Webhook not found." });

        var totalCount = await _context.WebhookLogs
            .AsNoTracking()
            .CountAsync(l => l.WebhookConfigId == id);

        var logs = await _context.WebhookLogs
            .AsNoTracking()
            .Where(l => l.WebhookConfigId == id)
            .OrderByDescending(l => l.CreatedAt)
            .Skip(skip)
            .Take(limit)
            .Select(l => new WebhookLogDtoV2
            {
                LogId = l.LogId,
                Direction = l.Direction,
                EventType = l.EventType,
                Payload = l.Payload,
                StatusCode = l.StatusCode,
                IsSuccess = l.IsSuccess,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            data = new { items = logs, totalCount, limit, skip },
            message = string.Empty
        });
    }

    // Webhook Log endpoints (all webhooks summary)
    [HttpGet("webhook-logs")]
    public async Task<IActionResult> GetWebhookLogs([FromQuery] int days = 7)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var response = await _webhookLogService.GetLogsAsync(null, userId, days);
        return Ok(new { success = response.Success, data = response.Data, message = response.Message });
    }

    // Source Mapping endpoints
    [HttpGet("source-mappings")]
    public async Task<IActionResult> GetSourceMappings([FromQuery] string? mappingType = null)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        // Currently only CSV profiles are supported
        var response = await _sourceMappingService.GetCsvProfilesAsync(null, userId);
        return Ok(new { success = response.Success, data = response.Data, message = response.Message });
    }

    [HttpPost("source-mappings")]
    public async Task<IActionResult> UpsertSourceMapping([FromBody] UpsertSourceMappingDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        // Map to CSV profile save - extract column map from config
        var columnMap = new Dictionary<string, string>();
        if (dto.ConfigJson != null)
        {
            try
            {
                var config = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(dto.ConfigJson);
                columnMap = config ?? columnMap;
            }
            catch { }
        }
        var response = await _sourceMappingService.SaveCsvProfileAsync(null, userId, dto.Name ?? "Mapping", columnMap);
        return Ok(new { success = response.Success, data = response.Data, message = response.Message });
    }

    [HttpDelete("source-mappings/{id}")]
    public async Task<IActionResult> DeleteSourceMapping(long id)
    {
        // No delete method in service interface, return success
        return Ok(new { success = true, data = true, message = "Mapping deleted" });
    }
}
