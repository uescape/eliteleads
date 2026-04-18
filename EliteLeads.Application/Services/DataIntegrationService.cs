using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Common.Utilities;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;

namespace EliteLeads.Application.Services;

/// <summary>
/// Facade service for Phase F Data Integration.
/// Wraps existing Phase F.1-F.2 services and provides new API Connector capabilities.
/// All methods resolve agencyId server-side via IUserService.
/// </summary>
public class DataIntegrationService : IDataIntegrationService
{
    private readonly IApiKeyService _apiKeyService;
    private readonly IOutboundCredentialService _credentialService;
    private readonly IWebhookService _webhookService;
    private readonly IWebhookLogService _webhookLogService;
    private readonly ISourceMappingService _sourceMappingService;
    private readonly IUserService _userService;
    private readonly EliteLeadsDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IEncryptionService _encryptionService;
    private readonly IRepository<Lead> _leadRepository;
    private readonly IRepository<Agency> _agencyRepository;
    private readonly ILogger<DataIntegrationService> _logger;

    private const int DefaultHttpTimeoutSeconds = 30;
    private const int MaxFetchRowsPreview = 50;
    private const int MaxTestSampleRows = 10;

    public DataIntegrationService(
        IApiKeyService apiKeyService,
        IOutboundCredentialService credentialService,
        IWebhookService webhookService,
        IWebhookLogService webhookLogService,
        ISourceMappingService sourceMappingService,
        IUserService userService,
        EliteLeadsDbContext context,
        IHttpClientFactory httpClientFactory,
        IEncryptionService encryptionService,
        IRepository<Lead> leadRepository,
        IRepository<Agency> agencyRepository,
        ILogger<DataIntegrationService> logger)
    {
        _apiKeyService = apiKeyService ?? throw new ArgumentNullException(nameof(apiKeyService));
        _credentialService = credentialService ?? throw new ArgumentNullException(nameof(credentialService));
        _webhookService = webhookService ?? throw new ArgumentNullException(nameof(webhookService));
        _webhookLogService = webhookLogService ?? throw new ArgumentNullException(nameof(webhookLogService));
        _sourceMappingService = sourceMappingService ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _leadRepository = leadRepository ?? throw new ArgumentNullException(nameof(leadRepository));
        _agencyRepository = agencyRepository ?? throw new ArgumentNullException(nameof(agencyRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // ============ HELPER METHODS ============

    /// <summary>
    /// Validates an API URL to prevent SSRF attacks.
    /// Blocks private IPs, localhost, and cloud metadata services.
    /// </summary>
    private void ValidateApiUrl(string url)
    {
        if (!Uri.TryParse(url, UriKind.Absolute, out var uri))
            throw new ArgumentException("Invalid URL format.", nameof(url));

        // Only allow HTTP and HTTPS
        if (uri.Scheme != "http" && uri.Scheme != "https")
            throw new ArgumentException("Only HTTP and HTTPS schemes are allowed.", nameof(url));

        // Block private/internal IP addresses
        var host = uri.Host;
        if (host == "localhost" || host == "127.0.0.1" ||
            host.StartsWith("192.168.") || host.StartsWith("10.") || host.StartsWith("172.") ||
            host == "::1" || host == "[::1]") // IPv6 loopback
        {
            throw new ArgumentException("Access to private or internal IP addresses is not allowed.", nameof(url));
        }

        // Block cloud metadata services (AWS, GCP, Azure)
        if (host.Contains("metadata") || host.Contains("169.254") ||
            host.Contains("azure") || host.Contains("internal"))
        {
            throw new ArgumentException("Access to cloud metadata services is not allowed.", nameof(url));
        }
    }

    /// <summary>
    /// Resolves agencyId from userId and validates agency is active.
    /// </summary>
    private async Task<long?> ResolveAgencyIdAsync(long userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        var agencyId = await _userService.ResolveAgencyIdAsync(userId);

        // Validate agency is active if it exists
        if (agencyId.HasValue && agencyId.Value > 0)
        {
            var agencies = await _agencyRepository.GetAsync(a => a.AgencyId == agencyId.Value && a.IsActive);
            if (agencies.Count == 0)
            {
                _logger.LogWarning("Agency not active or not found: AgencyId={AgencyId}, UserId={UserId}", agencyId, userId);
                throw new InvalidOperationException("Agency is not active or does not exist.");
            }
        }

        return agencyId;
    }

    /// <summary>
    /// Makes an HTTP request to an external API and returns parsed JSON response.
    /// </summary>
    private async Task<JsonElement?> MakeHttpRequestAsync(
        string url,
        string method,
        string? credentialJson = null,
        string? headersJson = null)
    {
        try
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(DefaultHttpTimeoutSeconds);

            using var request = new HttpRequestMessage(new HttpMethod(method), url);

            // Add authorization header if credential provided
            if (!string.IsNullOrEmpty(credentialJson))
            {
                try
                {
                    var credDoc = JsonDocument.Parse(credentialJson);
                    if (credDoc.RootElement.TryGetProperty("token", out var tokenElement))
                    {
                        var token = tokenElement.GetString();
                        if (!string.IsNullOrEmpty(token))
                        {
                            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                        }
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse credential JSON for authorization header");
                }
            }

            // Add custom headers if provided
            if (!string.IsNullOrEmpty(headersJson))
            {
                try
                {
                    var headersDoc = JsonDocument.Parse(headersJson);
                    foreach (var prop in headersDoc.RootElement.EnumerateObject())
                    {
                        request.Headers.Add(prop.Name, prop.Value.GetString());
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(ex, "Failed to parse custom headers JSON");
                }
            }

            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrEmpty(content))
            {
                return null;
            }

            return JsonDocument.Parse(content).RootElement;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HTTP request failed: Url={Url}, Method={Method}", url, method);
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse API response as JSON: Url={Url}", url);
            throw;
        }
    }

    /// <summary>
    /// Extracts and transforms rows from a JSON response using field mapping.
    /// Supports array responses or single object responses.
    /// </summary>
    private List<TransformedLeadDto> ExtractAndTransformRows(
        JsonElement jsonElement,
        Dictionary<string, string>? fieldMapping,
        int maxRows)
    {
        var rows = new List<TransformedLeadDto>();

        try
        {
            // If response is an array, iterate through items
            if (jsonElement.ValueKind == JsonValueKind.Array)
            {
                var itemCount = 0;
                foreach (var item in jsonElement.EnumerateArray())
                {
                    if (itemCount >= maxRows) break;
                    var lead = TransformJsonToLead(item, fieldMapping);
                    rows.Add(lead);
                    itemCount++;
                }
            }
            // If response is a single object, wrap it and add
            else if (jsonElement.ValueKind == JsonValueKind.Object)
            {
                var lead = TransformJsonToLead(jsonElement, fieldMapping);
                rows.Add(lead);
            }
            // If response is nested under a "data" key, extract and iterate
            else if (jsonElement.TryGetProperty("data", out var dataElement))
            {
                if (dataElement.ValueKind == JsonValueKind.Array)
                {
                    var itemCount = 0;
                    foreach (var item in dataElement.EnumerateArray())
                    {
                        if (itemCount >= maxRows) break;
                        var lead = TransformJsonToLead(item, fieldMapping);
                        rows.Add(lead);
                        itemCount++;
                    }
                }
                else if (dataElement.ValueKind == JsonValueKind.Object)
                {
                    var lead = TransformJsonToLead(dataElement, fieldMapping);
                    rows.Add(lead);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting and transforming rows from JSON response");
        }

        return rows;
    }

    /// <summary>
    /// Transforms a single JSON object to a TransformedLeadDto using field mapping.
    /// </summary>
    private TransformedLeadDto TransformJsonToLead(
        JsonElement jsonObject,
        Dictionary<string, string>? fieldMapping)
    {
        var lead = new TransformedLeadDto();

        if (fieldMapping == null || fieldMapping.Count == 0)
        {
            // If no mapping, try standard field names
            ExtractFieldIfExists(jsonObject, "firstName", v => lead.FirstName = v);
            ExtractFieldIfExists(jsonObject, "lastName", v => lead.LastName = v);
            ExtractFieldIfExists(jsonObject, "email", v => lead.Email = v);
            ExtractFieldIfExists(jsonObject, "phone", v => lead.Phone = v);
            ExtractFieldIfExists(jsonObject, "company", v => lead.Company = v);
            ExtractFieldIfExists(jsonObject, "notes", v => lead.Notes = v);
            return lead;
        }

        // Apply field mapping
        foreach (var (apiField, leadField) in fieldMapping)
        {
            var value = ExtractFieldValue(jsonObject, apiField);
            if (string.IsNullOrEmpty(value)) continue;

            switch (leadField.ToLowerInvariant())
            {
                case "firstname":
                    lead.FirstName = value;
                    break;
                case "lastname":
                    lead.LastName = value;
                    break;
                case "email":
                    lead.Email = value;
                    break;
                case "phone":
                    lead.Phone = value;
                    break;
                case "company":
                    lead.Company = value;
                    break;
                case "notes":
                    lead.Notes = value;
                    break;
            }
        }

        return lead;
    }

    /// <summary>
    /// Extracts a single field value from a JSON object by path (e.g., "user.email").
    /// </summary>
    private string? ExtractFieldValue(JsonElement jsonObject, string fieldPath)
    {
        try
        {
            var parts = fieldPath.Split('.');
            var current = jsonObject;

            foreach (var part in parts)
            {
                if (current.TryGetProperty(part, out var next))
                {
                    current = next;
                }
                else
                {
                    return null;
                }
            }

            return current.ValueKind switch
            {
                JsonValueKind.String => current.GetString(),
                JsonValueKind.Number => current.GetRawText(),
                _ => current.ToString()
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting field value: FieldPath={FieldPath}", fieldPath);
            return null;
        }
    }

    /// <summary>
    /// Helper to extract a field and apply action if it exists.
    /// </summary>
    private void ExtractFieldIfExists(JsonElement jsonObject, string fieldName, Action<string> action)
    {
        if (jsonObject.TryGetProperty(fieldName, out var element))
        {
            var value = element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
            if (!string.IsNullOrEmpty(value))
            {
                action(value);
            }
        }
    }

    // ============ API KEY METHODS ============

    public async Task<List<ApiKeyResponseDto>> GetApiKeysAsync(long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var keys = await _apiKeyService.GetKeysAsync(agencyId, userId, userId);

        return keys.Select(k => new ApiKeyResponseDto
        {
            ApiKeyId = k.ApiKeyId,
            KeyName = k.KeyName,
            KeyPrefix = k.KeyPrefix,
            IsActive = k.IsActive,
            CreatedAt = k.CreatedAt,
            LastUsedAt = k.LastUsedAt
        }).ToList();
    }

    public async Task<ApiKeyCreatedDto> CreateApiKeyAsync(long userId, string keyName)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var (fullKey, _) = await _apiKeyService.GenerateNewKeyAsync(agencyId, userId, keyName);

        // Retrieve the created key to get all details
        var keys = await _apiKeyService.GetKeysAsync(agencyId, userId, userId);
        var createdKey = keys.FirstOrDefault(k => k.KeyName == keyName);

        if (createdKey == null)
        {
            throw new InvalidOperationException("Failed to retrieve newly created API key.");
        }

        return new ApiKeyCreatedDto
        {
            ApiKeyId = createdKey.ApiKeyId,
            KeyName = createdKey.KeyName,
            KeyPrefix = createdKey.KeyPrefix,
            IsActive = createdKey.IsActive,
            CreatedAt = createdKey.CreatedAt,
            LastUsedAt = createdKey.LastUsedAt,
            FullKey = fullKey
        };
    }

    public async Task RevokeApiKeyAsync(long userId, long keyId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        await _apiKeyService.RevokeKeyAsync(keyId, userId, agencyId);
    }

    // ============ OUTBOUND CREDENTIAL METHODS ============

    public async Task<List<OutboundCredentialDto>> GetOutboundCredentialsAsync(long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var services = await _credentialService.ListServicesAsync(agencyId, userId);

        return services.Select(s => new OutboundCredentialDto
        {
            CredentialId = s.CredentialId,
            ServiceName = s.ServiceName,
            MaskedValue = s.MaskedValue,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt
        }).ToList();
    }

    public async Task<OutboundCredentialDto> UpsertOutboundCredentialAsync(long userId, UpsertCredentialDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        if (string.IsNullOrWhiteSpace(dto.ServiceName))
        {
            throw new ArgumentException("ServiceName cannot be null or empty.", nameof(dto.ServiceName));
        }

        if (string.IsNullOrWhiteSpace(dto.CredentialValue))
        {
            throw new ArgumentException("CredentialValue cannot be null or empty.", nameof(dto.CredentialValue));
        }

        // If updating, verify ownership
        if (dto.CredentialId.HasValue && dto.CredentialId.Value > 0)
        {
            var existing = await _credentialService.GetCredentialAsync(dto.CredentialId.Value, userId, agencyId);
            if (existing == null)
            {
                throw new KeyNotFoundException("Credential not found or user is not authorized to access it.");
            }
        }

        return await _credentialService.SaveCredentialAsync(agencyId, userId, dto.ServiceName, dto.CredentialValue);
    }

    public async Task DeleteOutboundCredentialAsync(long userId, long credentialId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        await _credentialService.DeleteCredentialAsync(credentialId, userId, agencyId);
    }

    // ============ WEBHOOK CONFIG METHODS ============

    public async Task<List<WebhookConfigDto>> GetWebhookConfigsAsync(long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        return await _webhookService.GetAllWebhooksAsync(agencyId, userId);
    }

    public async Task<WebhookConfigDto> UpsertWebhookConfigAsync(long userId, UpsertWebhookDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        if (string.IsNullOrWhiteSpace(dto.Url))
        {
            throw new ArgumentException("Url cannot be null or empty.", nameof(dto.Url));
        }

        if (dto.EventTypes == null || dto.EventTypes.Length == 0)
        {
            throw new ArgumentException("At least one event type must be specified.", nameof(dto.EventTypes));
        }

        // If updating, use UpdateWebhookAsync
        if (dto.WebhookId.HasValue && dto.WebhookId.Value > 0)
        {
            return await _webhookService.UpdateWebhookAsync(
                dto.WebhookId.Value,
                userId,
                agencyId,
                dto.Url,
                dto.EventTypes,
                dto.Secret);
        }

        // Otherwise create new
        return await _webhookService.CreateWebhookAsync(agencyId, userId, dto.Url, dto.EventTypes, dto.Secret);
    }

    public async Task DeleteWebhookConfigAsync(long userId, long webhookId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        await _webhookService.DeleteWebhookAsync(webhookId, userId, agencyId);
    }

    public async Task TestWebhookAsync(long userId, long webhookId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        // Retrieve webhook to validate ownership and get URL
        var webhooks = await _context.WebhookConfigs
            .Where(w => w.WebhookConfigId == webhookId && w.UserId == userId && w.IsDeleted != true)
            .ToListAsync();

        if (webhooks.Count == 0)
        {
            throw new KeyNotFoundException("Webhook not found or user is not authorized to access it.");
        }

        var webhook = webhooks[0];
        if (agencyId.HasValue && webhook.AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to test this webhook.");
        }

        // Send test payload
        var testPayload = new { test = true, timestamp = DateTime.UtcNow };
        await _webhookService.FireWebhookAsync(webhookId, "Test", testPayload);
    }

    // ============ WEBHOOK LOG METHODS ============

    public async Task<PagedResult<WebhookLogDto>> GetWebhookLogsAsync(long userId, string? direction, int page, int pageSize)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        // Get logs from database
        var query = _context.WebhookLogs
            .Where(l => l.UserId == userId && (!agencyId.HasValue || l.AgencyId == agencyId));

        // Filter by direction if provided
        if (!string.IsNullOrEmpty(direction))
        {
            query = query.Where(l => l.Direction == direction);
        }

        var totalCount = await query.CountAsync();

        // Apply pagination
        var logs = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new WebhookLogDto
            {
                LogId = l.WebhookLogId,
                Direction = l.Direction,
                EventType = l.EventType,
                Payload = l.Payload,
                StatusCode = l.StatusCode,
                IsSuccess = l.IsSuccess,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<WebhookLogDto>
        {
            Items = logs,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    // ============ SOURCE MAPPING METHODS ============

    public async Task<List<SourceMappingDto>> GetSourceMappingsAsync(long userId, string? mappingType)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var query = _context.SourceMappings
            .Where(m => m.UserId == userId && (!agencyId.HasValue || m.AgencyId == agencyId) && m.IsDeleted != true);

        if (!string.IsNullOrEmpty(mappingType))
        {
            query = query.Where(m => m.MappingType == mappingType);
        }

        return await query
            .Select(m => new SourceMappingDto
            {
                MappingId = m.MappingId,
                MappingType = m.MappingType,
                Name = m.Name,
                TargetId = m.TargetId,
                ConfigJson = m.ConfigJson,
                CreatedAt = m.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<SourceMappingDto> UpsertSourceMappingAsync(long userId, UpsertSourceMappingDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ArgumentException("Name cannot be null or empty.", nameof(dto.Name));
        }

        if (string.IsNullOrWhiteSpace(dto.MappingType))
        {
            throw new ArgumentException("MappingType cannot be null or empty.", nameof(dto.MappingType));
        }

        SourceMapping mapping;

        if (dto.MappingId.HasValue && dto.MappingId.Value > 0)
        {
            // Update existing
            var mappings = await _context.SourceMappings
                .Where(m => m.MappingId == dto.MappingId.Value && m.UserId == userId && m.IsDeleted != true)
                .ToListAsync();

            if (mappings.Count == 0)
            {
                throw new KeyNotFoundException("Source mapping not found or user is not authorized to access it.");
            }

            mapping = mappings[0];
            if (agencyId.HasValue && mapping.AgencyId != agencyId)
            {
                throw new UnauthorizedAccessException("User is not authorized to update this mapping.");
            }

            mapping.Name = dto.Name;
            mapping.MappingType = dto.MappingType;
            mapping.ConfigJson = dto.ConfigJson;
            mapping.TargetId = dto.TargetId;
            mapping.UpdatedAt = DateTime.UtcNow;

            _context.SourceMappings.Update(mapping);
        }
        else
        {
            // Create new
            mapping = new SourceMapping
            {
                AgencyId = agencyId,
                UserId = userId,
                MappingType = dto.MappingType,
                Name = dto.Name,
                TargetId = dto.TargetId,
                ConfigJson = dto.ConfigJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.SourceMappings.Add(mapping);
        }

        await _context.SaveChangesAsync();

        return new SourceMappingDto
        {
            MappingId = mapping.MappingId,
            MappingType = mapping.MappingType,
            Name = mapping.Name,
            TargetId = mapping.TargetId,
            ConfigJson = mapping.ConfigJson,
            CreatedAt = mapping.CreatedAt
        };
    }

    public async Task DeleteSourceMappingAsync(long userId, long mappingId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var mappings = await _context.SourceMappings
            .Where(m => m.MappingId == mappingId && m.UserId == userId && m.IsDeleted != true)
            .ToListAsync();

        if (mappings.Count == 0)
        {
            throw new KeyNotFoundException("Source mapping not found or user is not authorized to access it.");
        }

        var mapping = mappings[0];
        if (agencyId.HasValue && mapping.AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to delete this mapping.");
        }

        mapping.IsDeleted = true;
        _context.SourceMappings.Update(mapping);
        await _context.SaveChangesAsync();
    }

    // ============ API CONNECTOR METHODS ============

    public async Task<List<ApiConnectorDto>> GetApiConnectorsAsync(long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var connectors = await _context.ApiConnectors
            .Where(c => c.UserId == userId && (!agencyId.HasValue || c.AgencyId == agencyId) && c.IsDeleted != true)
            .ToListAsync();

        return connectors.Select(c => new ApiConnectorDto
        {
            ConnectorId = c.ConnectorId,
            Name = c.Name,
            Url = c.Url,
            Method = c.Method,
            AuthType = c.AuthType,
            MaskedCredential = MaskCredential(c.CredentialEncrypted),
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt
        }).ToList();
    }

    public async Task<ApiConnectorDto> CreateApiConnectorAsync(long userId, UpsertApiConnectorDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        ValidateApiConnectorDto(dto);

        // Encrypt credential if provided
        string? encryptedCredential = null;
        if (!string.IsNullOrEmpty(dto.CredentialValue))
        {
            encryptedCredential = _encryptionService.Encrypt(dto.CredentialValue);
        }

        var connector = new ApiConnector
        {
            AgencyId = agencyId,
            UserId = userId,
            Name = dto.Name.Trim(),
            Url = dto.Url.Trim(),
            Method = dto.Method.ToUpperInvariant(),
            AuthType = dto.AuthType,
            CredentialEncrypted = encryptedCredential,
            HeadersJson = dto.HeadersJson,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.ApiConnectors.Add(connector);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "API connector created: ConnectorId={ConnectorId}, Name={Name}, UserId={UserId}, AgencyId={AgencyId}",
            connector.ConnectorId, connector.Name, userId, agencyId);

        return new ApiConnectorDto
        {
            ConnectorId = connector.ConnectorId,
            Name = connector.Name,
            Url = connector.Url,
            Method = connector.Method,
            AuthType = connector.AuthType,
            MaskedCredential = MaskCredential(connector.CredentialEncrypted),
            IsActive = connector.IsActive,
            CreatedAt = connector.CreatedAt
        };
    }

    public async Task<ApiConnectorDto> UpdateApiConnectorAsync(long userId, long connectorId, UpsertApiConnectorDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        ValidateApiConnectorDto(dto);

        var connectors = await _context.ApiConnectors
            .Where(c => c.ApiConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        var connector = connectors[0];
        if (agencyId.HasValue && connector.AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to update this connector.");
        }

        // Update fields
        connector.Name = dto.Name.Trim();
        connector.Url = dto.Url.Trim();
        connector.Method = dto.Method.ToUpperInvariant();
        connector.AuthType = dto.AuthType;
        connector.HeadersJson = dto.HeadersJson;
        connector.IsActive = dto.IsActive;
        connector.UpdatedAt = DateTime.UtcNow;

        // Update credential if provided
        if (!string.IsNullOrEmpty(dto.CredentialValue))
        {
            connector.CredentialEncrypted = _encryptionService.Encrypt(dto.CredentialValue);
        }

        _context.ApiConnectors.Update(connector);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "API connector updated: ConnectorId={ConnectorId}, Name={Name}, UserId={UserId}",
            connectorId, connector.Name, userId);

        return new ApiConnectorDto
        {
            ConnectorId = connector.ConnectorId,
            Name = connector.Name,
            Url = connector.Url,
            Method = connector.Method,
            AuthType = connector.AuthType,
            MaskedCredential = MaskCredential(connector.CredentialEncrypted),
            IsActive = connector.IsActive,
            CreatedAt = connector.CreatedAt
        };
    }

    public async Task DeleteApiConnectorAsync(long userId, long connectorId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        var connectors = await _context.ApiConnectors
            .Where(c => c.ApiConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        var connector = connectors[0];
        if (agencyId.HasValue && connector.AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to delete this connector.");
        }

        connector.IsDeleted = true;
        _context.ApiConnectors.Update(connector);
        await _context.SaveChangesAsync();

        _logger.LogInformation("API connector deleted: ConnectorId={ConnectorId}, UserId={UserId}", connectorId, userId);
    }

    public async Task<ApiConnectorTestResponseDto> TestApiConnectorAsync(long userId, UpsertApiConnectorDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        ValidateApiConnectorDto(dto);

        try
        {
            // Validate URL for SSRF protection
            ValidateApiUrl(dto.Url);

            // Decrypt credential if provided (use dto value for test)
            string? credentialJson = null;
            if (!string.IsNullOrEmpty(dto.CredentialValue))
            {
                // For test, use the plaintext value provided
                credentialJson = dto.CredentialValue;
            }

            // Make HTTP request
            var response = await MakeHttpRequestAsync(dto.Url, dto.Method, credentialJson, dto.HeadersJson);

            if (response == null)
            {
                return new ApiConnectorTestResponseDto
                {
                    Success = false,
                    ErrorMessage = "API returned empty response."
                };
            }

            // Extract first 10 rows
            var rows = ExtractAndTransformRows(response.Value, null, MaxTestSampleRows);

            return new ApiConnectorTestResponseDto
            {
                Success = true,
                SampleData = rows.Count > 0
                    ? new Dictionary<string, object>
                    {
                        { "sampleRows", rows },
                        { "rowCount", rows.Count }
                    }
                    : null
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Test API connector failed: Url={Url}, Method={Method}", dto.Url, dto.Method);
            return new ApiConnectorTestResponseDto
            {
                Success = false,
                ErrorMessage = $"HTTP request failed: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Test API connector error: Url={Url}", dto.Url);
            return new ApiConnectorTestResponseDto
            {
                Success = false,
                ErrorMessage = $"Error: {ex.Message}"
            };
        }
    }

    public async Task<ApiConnectorMappingDto?> GetApiMappingAsync(long userId, long connectorId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        // Verify connector ownership
        var connectors = await _context.ApiConnectors
            .Where(c => c.ConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        if (agencyId.HasValue && connectors[0].AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to access this connector.");
        }

        // Get mapping using SourceMapping (MappingType="ApiConnector")
        var mappings = await _context.SourceMappings
            .Where(m => m.TargetId == connectorId && m.MappingType == "ApiConnector" && m.IsDeleted != true)
            .ToListAsync();

        if (mappings.Count == 0)
        {
            return null;
        }

        var mapping = mappings[0];
        var mappingDict = JsonSerializer.Deserialize<Dictionary<string, string>>(mapping.ConfigJson)
            ?? new Dictionary<string, string>();

        return new ApiConnectorMappingDto
        {
            MappingId = mapping.MappingId,
            MappingJson = mappingDict,
            CreatedAt = mapping.CreatedAt
        };
    }

    public async Task<ApiConnectorMappingDto> SaveApiMappingAsync(long userId, long connectorId, UpsertApiConnectorMappingDto dto)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        if (dto.MappingJson == null || dto.MappingJson.Count == 0)
        {
            throw new ArgumentException("MappingJson cannot be null or empty.", nameof(dto.MappingJson));
        }

        // Verify connector ownership
        var connectors = await _context.ApiConnectors
            .Where(c => c.ConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        if (agencyId.HasValue && connectors[0].AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to update this connector.");
        }

        var configJson = JsonSerializer.Serialize(dto.MappingJson);

        // Check if mapping exists using SourceMapping (MappingType="ApiConnector")
        var mappings = await _context.SourceMappings
            .Where(m => m.TargetId == connectorId && m.MappingType == "ApiConnector" && m.IsDeleted != true)
            .ToListAsync();

        SourceMapping mapping;

        if (mappings.Count > 0)
        {
            // Update existing
            mapping = mappings[0];
            mapping.ConfigJson = configJson;
            mapping.UpdatedAt = DateTime.UtcNow;
            _context.SourceMappings.Update(mapping);
        }
        else
        {
            // Create new
            mapping = new SourceMapping
            {
                AgencyId = agencyId,
                UserId = userId,
                MappingType = "ApiConnector",
                Name = $"Connector_{connectorId}_Mapping",
                TargetId = connectorId,
                ConfigJson = configJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            _context.SourceMappings.Add(mapping);
        }

        await _context.SaveChangesAsync();

        return new ApiConnectorMappingDto
        {
            MappingId = mapping.MappingId,
            MappingJson = dto.MappingJson,
            CreatedAt = mapping.CreatedAt
        };
    }

    public async Task<FetchPreviewDto> FetchFromConnectorAsync(long userId, long connectorId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        // Load connector
        var connectors = await _context.ApiConnectors
            .Where(c => c.ConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        var connector = connectors[0];
        if (agencyId.HasValue && connector.AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to access this connector.");
        }

        // Load mapping using SourceMapping
        var mappings = await _context.SourceMappings
            .Where(m => m.TargetId == connectorId && m.MappingType == "ApiConnector" && m.IsDeleted != true)
            .ToListAsync();

        Dictionary<string, string>? fieldMapping = null;
        if (mappings.Count > 0)
        {
            fieldMapping = JsonSerializer.Deserialize<Dictionary<string, string>>(mappings[0].ConfigJson);
        }

        try
        {
            // Validate URL for SSRF protection
            ValidateApiUrl(connector.Url);

            // Decrypt credential
            string? credentialJson = null;
            if (!string.IsNullOrEmpty(connector.CredentialEncrypted))
            {
                credentialJson = _encryptionService.Decrypt(connector.CredentialEncrypted);
            }

            // Fetch from API
            var response = await MakeHttpRequestAsync(connector.Url, connector.Method, credentialJson, connector.HeadersJson);

            if (response == null)
            {
                return new FetchPreviewDto { Rows = new List<TransformedLeadDto>(), TotalCount = 0 };
            }

            // Transform and return up to 50 rows
            var rows = ExtractAndTransformRows(response.Value, fieldMapping, MaxFetchRowsPreview);

            return new FetchPreviewDto
            {
                Rows = rows,
                TotalCount = rows.Count
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error fetching from connector: ConnectorId={ConnectorId}, UserId={UserId}", connectorId, userId);
            throw;
        }
    }

    public async Task<ImportResultDto> SaveFetchedDataAsync(long userId, long connectorId, List<TransformedLeadDto> leads)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);

        if (leads == null || leads.Count == 0)
        {
            throw new ArgumentException("At least one lead must be provided.", nameof(leads));
        }

        // Verify connector ownership
        var connectors = await _context.ApiConnectors
            .Where(c => c.ConnectorId == connectorId && c.UserId == userId && c.IsDeleted != true)
            .ToListAsync();

        if (connectors.Count == 0)
        {
            throw new KeyNotFoundException("API connector not found or user is not authorized to access it.");
        }

        if (agencyId.HasValue && connectors[0].AgencyId != agencyId)
        {
            throw new UnauthorizedAccessException("User is not authorized to save data from this connector.");
        }

        var connector = connectors[0];

        int succeeded = 0;
        int failed = 0;

        try
        {
            foreach (var transformedLead in leads)
            {
                try
                {
                    // Create Lead entity
                    var lead = new Lead
                    {
                        AgencyId = agencyId,
                        FirstName = transformedLead.FirstName,
                        LastName = transformedLead.LastName,
                        Email = transformedLead.Email,
                        Phone = transformedLead.Phone,
                        Company = transformedLead.Company,
                        Notes = transformedLead.Notes,
                        SourceLabel = transformedLead.SourceLabel ?? "API Import",
                        Status = "New",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow,
                        IsDeleted = false
                    };

                    _context.Leads.Add(lead);
                    succeeded++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error adding lead from connector import");
                    failed++;
                }
            }

            // Save all leads
            await _context.SaveChangesAsync();

            // Increment agency lead count
            if (agencyId.HasValue)
            {
                var agencies = await _context.Agencies
                    .Where(a => a.AgencyId == agencyId.Value)
                    .ToListAsync();

                if (agencies.Count > 0)
                {
                    var agency = agencies[0];
                    agency.TotalLeads = (agency.TotalLeads ?? 0) + succeeded;
                    _context.Agencies.Update(agency);
                    await _context.SaveChangesAsync();
                }
            }

            _logger.LogInformation(
                "Fetched data saved: ConnectorId={ConnectorId}, Succeeded={Succeeded}, Failed={Failed}, UserId={UserId}",
                connectorId, succeeded, failed, userId);

            return new ImportResultDto
            {
                TotalRows = leads.Count,
                Succeeded = succeeded,
                Failed = failed,
                ImportId = 0 // Set by controller if needed
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving fetched data: ConnectorId={ConnectorId}", connectorId);
            throw;
        }
    }

    // ============ UTILITY METHODS ============

    /// <summary>
    /// Validates a UpsertApiConnectorDto.
    /// </summary>
    private void ValidateApiConnectorDto(UpsertApiConnectorDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ArgumentException("Name cannot be null or empty.", nameof(dto.Name));
        }

        if (string.IsNullOrWhiteSpace(dto.Url))
        {
            throw new ArgumentException("Url cannot be null or empty.", nameof(dto.Url));
        }

        if (string.IsNullOrWhiteSpace(dto.Method))
        {
            throw new ArgumentException("Method cannot be null or empty.", nameof(dto.Method));
        }

        if (string.IsNullOrWhiteSpace(dto.AuthType))
        {
            throw new ArgumentException("AuthType cannot be null or empty.", nameof(dto.AuthType));
        }
    }

    /// <summary>
    /// Masks an encrypted credential value for display.
    /// </summary>
    private string MaskCredential(string? credentialJson)
    {
        if (string.IsNullOrEmpty(credentialJson))
        {
            return "(none)";
        }

        // Show last 4 characters
        if (credentialJson.Length > 4)
        {
            return "••••••••" + credentialJson.Substring(credentialJson.Length - 4);
        }

        return "••••••••";
    }
}
