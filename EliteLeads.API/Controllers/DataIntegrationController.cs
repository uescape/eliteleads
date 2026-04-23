using EliteLeads.Application.Interfaces;
using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    private readonly ISourceMappingService _sourceMappingService;
    private readonly IUserService _userService;

    public DataIntegrationController(
        IApiKeyService apiKeyService,
        IOutboundCredentialService outboundCredentialService,
        IWebhookService webhookService,
        IWebhookLogService webhookLogService,
        ISourceMappingService sourceMappingService,
        IUserService userService)
    {
        _apiKeyService = apiKeyService ?? throw new ArgumentNullException(nameof(apiKeyService));
        _outboundCredentialService = outboundCredentialService ?? throw new ArgumentNullException(nameof(outboundCredentialService));
        _webhookService = webhookService ?? throw new ArgumentNullException(nameof(webhookService));
        _webhookLogService = webhookLogService ?? throw new ArgumentNullException(nameof(webhookLogService));
        _sourceMappingService = sourceMappingService ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
    }

    // API Key endpoints
    [HttpPost("api-keys")]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var (apiKey, fullKey) = await _apiKeyService.GenerateNewKeyAsync(null, userId, dto.KeyName);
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
        var credentials = await _outboundCredentialService.GetCredentialsAsync(null, userId);
        var dtos = credentials.Select(c => new OutboundCredentialDto
        {
            CredentialId = c.CredentialId,
            ServiceName = c.ServiceName,
            MaskedValue = "••••••••" + c.CredentialJson.Substring(Math.Max(0, c.CredentialJson.Length - 4)),
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt.ToString("O")
        }).ToList();
        return Ok(new { success = true, data = dtos, message = "" });
    }

    [HttpPost("credentials")]
    public async Task<IActionResult> UpsertCredential([FromBody] UpsertOutboundCredentialDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var credential = await _outboundCredentialService.UpsertAsync(null, userId, dto);
        return Ok(new { success = true, data = credential, message = dto.CredentialId.HasValue ? "Credential updated" : "Credential created" });
    }

    [HttpDelete("credentials/{id}")]
    public async Task<IActionResult> DeleteCredential(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _outboundCredentialService.DeleteAsync(null, userId, id);
        return Ok(new { success = true, data = true, message = "Credential deleted" });
    }

    // Webhook endpoints
    [HttpGet("webhooks")]
    public async Task<IActionResult> GetWebhooks()
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var webhooks = await _webhookService.GetAllAsync(null, userId);
        var dtos = webhooks.Select(w => new WebhookConfigDto
        {
            WebhookId = w.WebhookId,
            Url = w.Url,
            EventTypes = System.Text.Json.JsonSerializer.Deserialize<string[]>(w.EventTypes) ?? Array.Empty<string>(),
            HasSecret = !string.IsNullOrEmpty(w.Secret),
            IsActive = w.IsActive,
            CreatedAt = w.CreatedAt.ToString("O")
        }).ToList();
        return Ok(new { success = true, data = dtos, message = "" });
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> CreateWebhook([FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var webhook = await _webhookService.CreateAsync(null, userId, dto);
        return Ok(new { success = true, data = webhook, message = "Webhook created" });
    }

    [HttpPut("webhooks/{id}")]
    public async Task<IActionResult> UpdateWebhook(long id, [FromBody] UpsertWebhookConfigDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        dto.WebhookId = id;
        var webhook = await _webhookService.UpdateAsync(null, userId, dto);
        return Ok(new { success = true, data = webhook, message = "Webhook updated" });
    }

    [HttpDelete("webhooks/{id}")]
    public async Task<IActionResult> DeleteWebhook(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _webhookService.DeleteAsync(null, userId, id);
        return Ok(new { success = true, data = true, message = "Webhook deleted" });
    }

    [HttpPost("webhooks/{id}/test")]
    public async Task<IActionResult> TestWebhook(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _webhookService.TestAsync(null, userId, id);
        return Ok(new { success = true, data = true, message = "Test webhook sent" });
    }

    // Webhook Log endpoints
    [HttpGet("webhook-logs")]
    public async Task<IActionResult> GetWebhookLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var logs = await _webhookLogService.GetLogsAsync(null, userId, page, pageSize);
        return Ok(new { success = true, data = logs, message = "" });
    }

    // Source Mapping endpoints
    [HttpGet("source-mappings")]
    public async Task<IActionResult> GetSourceMappings([FromQuery] string? mappingType = null)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var mappings = await _sourceMappingService.GetAsync(null, userId, mappingType);
        return Ok(new { success = true, data = mappings, message = "" });
    }

    [HttpPost("source-mappings")]
    public async Task<IActionResult> UpsertSourceMapping([FromBody] UpsertSourceMappingDto dto)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var mapping = await _sourceMappingService.UpsertAsync(null, userId, dto);
        return Ok(new { success = true, data = mapping, message = dto.MappingId.HasValue ? "Mapping updated" : "Mapping created" });
    }

    [HttpDelete("source-mappings/{id}")]
    public async Task<IActionResult> DeleteSourceMapping(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        await _sourceMappingService.DeleteAsync(null, userId, id);
        return Ok(new { success = true, data = true, message = "Mapping deleted" });
    }
}
