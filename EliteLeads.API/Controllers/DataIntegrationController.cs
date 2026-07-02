using EliteLeads.Application.Interfaces;
using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
// Explicit imports from DataIntegration sub-namespace to avoid ambiguous reference with root DTOs
using WebhookLogDtoV2 = EliteLeads.Application.DTOs.DataIntegration.WebhookLogDto;
using WebhookTestResultDto = EliteLeads.Application.DTOs.DataIntegration.WebhookTestResultDto;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/data-integration")]
[Authorize(Roles = "Admin")]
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

    private long GetCurrentUserId() =>
        long.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value,
            out var id) ? id : 0;

    // ── API Key endpoints ─────────────────────────────────────────────────────

    [HttpPost("api-keys")]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyDto dto)
    {
        var userId = GetCurrentUserId();
        var (apiKey, fullKey) = await _apiKeyService.GenerateNewKeyAsync(null, userId, dto.KeyName ?? string.Empty);
        var result = new ApiKeyCreatedDto
        {
            ApiKeyId = apiKey.ApiKeyId,
            KeyName = apiKey.KeyName,
            KeyPrefix = apiKey.KeyPrefix,
            IsActive = apiKey.IsActive,
            CreatedAt = apiKey.CreatedAt.ToString("O"),
            LastUsedAt = apiKey.LastUsedAt?.ToString("O"),
            FullKey = fullKey
        };
        return Ok(new { success = true, data = result, message = "" });
    }

    [HttpGet("api-keys")]
    public async Task<IActionResult> GetApiKeys()
    {
        var userId = GetCurrentUserId();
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
        var userId = GetCurrentUserId();
        var success = await _apiKeyService.RevokeKeyAsync(id, userId, null);
        return Ok(new { success = true, data = success, message = "API key revoked" });
    }

    // ── Outbound Credential endpoints ─────────────────────────────────────────

    [HttpGet("credentials")]
    public async Task<IActionResult> GetCredentials()
    {
        var userId = GetCurrentUserId();
        var rows = await _context.OutboundCredentials
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.IsDeleted != true)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
        var credentials = rows.Select(c => new OutboundCredentialDto
        {
            CredentialId = c.CredentialId,
            ServiceName = c.ServiceName,
            MaskedValue = "••••••••",
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt.ToString("O")
        }).ToList();
        return Ok(new { success = true, data = credentials, message = "" });
    }

    [HttpPost("credentials")]
    public async Task<IActionResult> UpsertCredential([FromBody] UpsertOutboundCredentialDto dto)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(dto.CredentialValue))
            return BadRequest(new { success = false, message = "Credential value is required" });

        var credential = await _outboundCredentialService.SaveCredentialAsync(
            null, userId, dto.ServiceName ?? string.Empty, dto.CredentialValue);
        return Ok(new { success = true, data = credential, message = "Credential saved" });
    }

    [HttpDelete("credentials/{id}")]
    public async Task<IActionResult> DeleteCredential(long id)
    {
        var userId = GetCurrentUserId();
        await _outboundCredentialService.DeleteCredentialAsync(id, userId, null);
        return Ok(new { success = true, data = true, message = "Credential deleted" });
    }

    // ── Webhook endpoints ─────────────────────────────────────────────────────

    [HttpGet("webhooks")]
    public async Task<IActionResult> GetWebhooks()
    {
        var userId = GetCurrentUserId();
        var webhooks = await _webhookService.GetAllWebhooksAsync(null, userId);
        return Ok(new { success = true, data = webhooks, message = "" });
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> CreateWebhook([FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = GetCurrentUserId();
        var eventTypes = dto.EventTypes ?? Array.Empty<string>();
        var webhook = await _webhookService.CreateWebhookAsync(null, userId, dto.Url ?? "", eventTypes);
        return Ok(new { success = true, data = webhook, message = "Webhook created" });
    }

    [HttpPut("webhooks/{id}")]
    public async Task<IActionResult> UpdateWebhook(long id, [FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = GetCurrentUserId();
        var eventTypes = dto.EventTypes ?? Array.Empty<string>();
        var webhook = await _webhookService.UpdateWebhookAsync(id, userId, null, dto.Url ?? "", eventTypes);
        return Ok(new { success = true, data = webhook, message = "Webhook updated" });
    }

    [HttpDelete("webhooks/{id}")]
    public async Task<IActionResult> DeleteWebhook(long id)
    {
        var userId = GetCurrentUserId();
        await _webhookService.DeleteWebhookAsync(id, userId, null);
        return Ok(new { success = true, data = true, message = "Webhook deleted" });
    }

    [HttpPost("webhooks/{id}/test")]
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

    [HttpGet("webhooks/{id}/logs")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWebhookLogsById(long id, [FromQuery] int limit = 20, [FromQuery] int skip = 0)
    {
        var userId = GetCurrentUserId();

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

    // ── Webhook Log endpoints (all webhooks summary) ──────────────────────────

    [HttpGet("webhook-logs")]
    public async Task<IActionResult> GetAllWebhookLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();

        var userWebhookIds = await _context.WebhookConfigs
            .AsNoTracking()
            .Where(w => w.UserId == userId && w.IsDeleted != true)
            .Select(w => w.WebhookId)
            .ToListAsync();

        var query = _context.WebhookLogs
            .AsNoTracking()
            .Where(l => l.WebhookConfigId.HasValue && userWebhookIds.Contains(l.WebhookConfigId.Value))
            .OrderByDescending(l => l.CreatedAt);

        var totalCount = await query.CountAsync();
        var skip = (page - 1) * pageSize;

        var rawItems = await query.Skip(skip).Take(pageSize).ToListAsync();
        var items = rawItems.Select(l => new WebhookLogDto
        {
            LogId = l.LogId,
            Direction = l.Direction,
            EventType = l.EventType,
            Payload = l.Payload,
            StatusCode = l.StatusCode,
            IsSuccess = l.IsSuccess,
            CreatedAt = l.CreatedAt.ToString("O")
        }).ToList();

        return Ok(new
        {
            success = true,
            data = new { items, totalCount, page, pageSize },
            message = string.Empty
        });
    }

    // ── Source Mapping endpoints ──────────────────────────────────────────────

    [HttpGet("source-mappings")]
    public async Task<IActionResult> GetSourceMappings([FromQuery] string? mappingType = null)
    {
        var userId = GetCurrentUserId();
        var query = _context.SourceMappings
            .AsNoTracking()
            .Where(m => m.UserId == userId && m.IsDeleted != true);

        if (!string.IsNullOrEmpty(mappingType))
            query = query.Where(m => m.MappingType == mappingType);

        var rawMappings = await query.OrderByDescending(m => m.CreatedAt).ToListAsync();
        var mappings = rawMappings.Select(m => new SourceMappingDto
        {
            MappingId = m.MappingId,
            MappingType = m.MappingType,
            Name = m.Name,
            TargetId = m.TargetId,
            ConfigJson = m.ConfigJson,
            CreatedAt = m.CreatedAt.ToString("O")
        }).ToList();

        return Ok(new { success = true, data = mappings, message = "" });
    }

    [HttpPost("source-mappings")]
    public async Task<IActionResult> UpsertSourceMapping([FromBody] UpsertSourceMappingDto dto)
    {
        var userId = GetCurrentUserId();
        SourceMappingDto result;

        if (dto.MappingId.HasValue)
        {
            var existing = await _context.SourceMappings
                .FirstOrDefaultAsync(m => m.MappingId == dto.MappingId.Value
                                       && m.UserId == userId
                                       && m.IsDeleted != true);

            if (existing == null)
                return NotFound(new { success = false, message = "Mapping not found." });

            existing.MappingType = dto.MappingType ?? existing.MappingType;
            existing.Name = dto.Name ?? existing.Name;
            existing.TargetId = dto.TargetId ?? existing.TargetId;
            existing.ConfigJson = dto.ConfigJson ?? existing.ConfigJson;
            existing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            result = new SourceMappingDto
            {
                MappingId = existing.MappingId,
                MappingType = existing.MappingType,
                Name = existing.Name,
                TargetId = existing.TargetId,
                ConfigJson = existing.ConfigJson,
                CreatedAt = existing.CreatedAt.ToString("O")
            };
        }
        else
        {
            var mapping = new EliteLeads.Domain.Entities.SourceMapping
            {
                UserId = userId,
                MappingType = dto.MappingType ?? "CsvProfile",
                Name = dto.Name ?? "Mapping",
                TargetId = dto.TargetId,
                ConfigJson = dto.ConfigJson ?? "{}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _context.SourceMappings.Add(mapping);
            await _context.SaveChangesAsync();

            result = new SourceMappingDto
            {
                MappingId = mapping.MappingId,
                MappingType = mapping.MappingType,
                Name = mapping.Name,
                TargetId = mapping.TargetId,
                ConfigJson = mapping.ConfigJson,
                CreatedAt = mapping.CreatedAt.ToString("O")
            };
        }

        return Ok(new { success = true, data = result, message = "Mapping saved" });
    }

    [HttpDelete("source-mappings/{id}")]
    public async Task<IActionResult> DeleteSourceMapping(long id)
    {
        var userId = GetCurrentUserId();
        var mapping = await _context.SourceMappings
            .FirstOrDefaultAsync(m => m.MappingId == id
                                   && m.UserId == userId
                                   && m.IsDeleted != true);

        if (mapping == null)
            return NotFound(new { success = false, message = "Mapping not found." });

        mapping.IsDeleted = true;
        mapping.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { success = true, data = true, message = "Mapping deleted" });
    }
}
