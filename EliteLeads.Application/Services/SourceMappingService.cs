using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing source mappings: CSV profiles and source tags for API keys and webhooks.
/// Handles serialization/deserialization of ConfigJson for flexible storage.
/// </summary>
public class SourceMappingService : ISourceMappingService
{
    private readonly IRepository<SourceMapping> _repository;
    private readonly ILogger<SourceMappingService> _logger;
    private readonly EliteLeadsDbContext _context;

    public SourceMappingService(
        IRepository<SourceMapping> repository,
        ILogger<SourceMappingService> logger,
        EliteLeadsDbContext context)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Saves a new CSV column mapping profile.
    /// </summary>
    public async Task<ApiResponse<CsvProfileDto>> SaveCsvProfileAsync(
        long? agencyId, long userId, string name, Dictionary<string, string> columnMap)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for SaveCsvProfileAsync: {UserId}", userId);
            return ApiResponse<CsvProfileDto>.Fail("UserId must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            _logger.LogWarning("Invalid name for SaveCsvProfileAsync: name is null or empty");
            return ApiResponse<CsvProfileDto>.Fail("Name cannot be null or empty.");
        }

        if (columnMap == null || columnMap.Count == 0)
        {
            _logger.LogWarning("Invalid columnMap for SaveCsvProfileAsync: map is null or empty");
            return ApiResponse<CsvProfileDto>.Fail("ColumnMap cannot be null or empty.");
        }

        try
        {
            // Serialize column map to JSON
            var configJson = JsonSerializer.Serialize(columnMap);

            // Create entity
            var mapping = new SourceMapping
            {
                AgencyId = agencyId,
                UserId = userId,
                MappingType = "CsvProfile",
                Name = name.Trim(),
                TargetId = null,
                ConfigJson = configJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Save to database
            await _repository.AddAsync(mapping);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "CSV profile saved: MappingId={MappingId}, Name={Name}, UserId={UserId}, AgencyId={AgencyId}",
                mapping.MappingId, name, userId, agencyId);

            // Return DTO
            var dto = new CsvProfileDto
            {
                MappingId = mapping.MappingId,
                Name = mapping.Name,
                ColumnMap = columnMap,
                CreatedAt = mapping.CreatedAt,
                UpdatedAt = mapping.UpdatedAt
            };

            return ApiResponse<CsvProfileDto>.Ok(dto, "CSV profile saved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving CSV profile: Name={Name}, UserId={UserId}", name, userId);
            return ApiResponse<CsvProfileDto>.Fail("Failed to save CSV profile.");
        }
    }

    /// <summary>
    /// Retrieves all saved CSV column mapping profiles for the user/agency.
    /// </summary>
    public async Task<ApiResponse<List<CsvProfileDto>>> GetCsvProfilesAsync(long? agencyId, long userId)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for GetCsvProfilesAsync: {UserId}", userId);
            return ApiResponse<List<CsvProfileDto>>.Fail("UserId must be greater than 0.");
        }

        try
        {
            // Build predicate for filtering
            var predicate = agencyId.HasValue && agencyId > 0
                ? (m) => m.UserId == userId && m.AgencyId == agencyId && m.MappingType == "CsvProfile" && m.IsDeleted != true
                : (m) => m.UserId == userId && m.MappingType == "CsvProfile" && m.IsDeleted != true;

            // Get from database
            var mappings = await _repository.GetAsync(m =>
                m.UserId == userId &&
                m.MappingType == "CsvProfile" &&
                m.IsDeleted != true &&
                (!agencyId.HasValue || agencyId.Value <= 0 || m.AgencyId == agencyId));

            // Deserialize and convert to DTO
            var dtos = mappings.Select(m =>
            {
                var columnMap = new Dictionary<string, string>();
                try
                {
                    columnMap = JsonSerializer.Deserialize<Dictionary<string, string>>(m.ConfigJson)
                        ?? new Dictionary<string, string>();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error deserializing ConfigJson for MappingId={MappingId}", m.MappingId);
                }

                return new CsvProfileDto
                {
                    MappingId = m.MappingId,
                    Name = m.Name,
                    ColumnMap = columnMap,
                    CreatedAt = m.CreatedAt,
                    UpdatedAt = m.UpdatedAt
                };
            }).ToList();

            _logger.LogInformation(
                "CSV profiles retrieved: UserId={UserId}, AgencyId={AgencyId}, Count={Count}",
                userId, agencyId, dtos.Count);

            return ApiResponse<List<CsvProfileDto>>.Ok(dtos, "CSV profiles retrieved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving CSV profiles: UserId={UserId}, AgencyId={AgencyId}", userId, agencyId);
            return ApiResponse<List<CsvProfileDto>>.Fail("Failed to retrieve CSV profiles.");
        }
    }

    /// <summary>
    /// Tags an API key with a source label.
    /// </summary>
    public async Task<ApiResponse<SourceTagDto>> TagApiKeyAsync(
        long? agencyId, long userId, long apiKeyId, string sourceLabel)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for TagApiKeyAsync: {UserId}", userId);
            return ApiResponse<SourceTagDto>.Fail("UserId must be greater than 0.");
        }

        if (apiKeyId <= 0)
        {
            _logger.LogWarning("Invalid apiKeyId for TagApiKeyAsync: {ApiKeyId}", apiKeyId);
            return ApiResponse<SourceTagDto>.Fail("ApiKeyId must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(sourceLabel))
        {
            _logger.LogWarning("Invalid sourceLabel for TagApiKeyAsync: label is null or empty");
            return ApiResponse<SourceTagDto>.Fail("SourceLabel cannot be null or empty.");
        }

        try
        {
            // Create config JSON with source label
            var configJson = JsonSerializer.Serialize(new { sourceLabel = sourceLabel.Trim() });

            // Create entity
            var mapping = new SourceMapping
            {
                AgencyId = agencyId,
                UserId = userId,
                MappingType = "ApiKeyTag",
                Name = $"ApiKey-{apiKeyId}-Tag",
                TargetId = apiKeyId,
                ConfigJson = configJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Save to database
            await _repository.AddAsync(mapping);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "API key tagged: MappingId={MappingId}, ApiKeyId={ApiKeyId}, SourceLabel={SourceLabel}, UserId={UserId}",
                mapping.MappingId, apiKeyId, sourceLabel, userId);

            // Return DTO
            var dto = new SourceTagDto
            {
                MappingId = mapping.MappingId,
                MappingType = "ApiKeyTag",
                Name = mapping.Name,
                SourceLabel = sourceLabel.Trim(),
                TargetId = apiKeyId,
                CreatedAt = mapping.CreatedAt
            };

            return ApiResponse<SourceTagDto>.Ok(dto, "API key tagged successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error tagging API key: ApiKeyId={ApiKeyId}, SourceLabel={SourceLabel}", apiKeyId, sourceLabel);
            return ApiResponse<SourceTagDto>.Fail("Failed to tag API key.");
        }
    }

    /// <summary>
    /// Tags a webhook with a source label.
    /// </summary>
    public async Task<ApiResponse<SourceTagDto>> TagWebhookAsync(
        long? agencyId, long userId, long webhookId, string sourceLabel)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for TagWebhookAsync: {UserId}", userId);
            return ApiResponse<SourceTagDto>.Fail("UserId must be greater than 0.");
        }

        if (webhookId <= 0)
        {
            _logger.LogWarning("Invalid webhookId for TagWebhookAsync: {WebhookId}", webhookId);
            return ApiResponse<SourceTagDto>.Fail("WebhookId must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(sourceLabel))
        {
            _logger.LogWarning("Invalid sourceLabel for TagWebhookAsync: label is null or empty");
            return ApiResponse<SourceTagDto>.Fail("SourceLabel cannot be null or empty.");
        }

        try
        {
            // Create config JSON with source label
            var configJson = JsonSerializer.Serialize(new { sourceLabel = sourceLabel.Trim() });

            // Create entity
            var mapping = new SourceMapping
            {
                AgencyId = agencyId,
                UserId = userId,
                MappingType = "WebhookTag",
                Name = $"Webhook-{webhookId}-Tag",
                TargetId = webhookId,
                ConfigJson = configJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            // Save to database
            await _repository.AddAsync(mapping);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Webhook tagged: MappingId={MappingId}, WebhookId={WebhookId}, SourceLabel={SourceLabel}, UserId={UserId}",
                mapping.MappingId, webhookId, sourceLabel, userId);

            // Return DTO
            var dto = new SourceTagDto
            {
                MappingId = mapping.MappingId,
                MappingType = "WebhookTag",
                Name = mapping.Name,
                SourceLabel = sourceLabel.Trim(),
                TargetId = webhookId,
                CreatedAt = mapping.CreatedAt
            };

            return ApiResponse<SourceTagDto>.Ok(dto, "Webhook tagged successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error tagging webhook: WebhookId={WebhookId}, SourceLabel={SourceLabel}", webhookId, sourceLabel);
            return ApiResponse<SourceTagDto>.Fail("Failed to tag webhook.");
        }
    }

    /// <summary>
    /// Retrieves all source tags for a specific API key or webhook.
    /// </summary>
    public async Task<ApiResponse<List<SourceTagDto>>> GetMappingByTargetAsync(long targetId, long? agencyId)
    {
        // Validate input
        if (targetId <= 0)
        {
            _logger.LogWarning("Invalid targetId for GetMappingByTargetAsync: {TargetId}", targetId);
            return ApiResponse<List<SourceTagDto>>.Fail("TargetId must be greater than 0.");
        }

        try
        {
            // Get mappings by target ID
            var mappings = await _repository.GetAsync(m =>
                m.TargetId == targetId &&
                m.IsDeleted != true &&
                (!agencyId.HasValue || agencyId.Value <= 0 || m.AgencyId == agencyId));

            // Convert to DTO
            var dtos = mappings.Select(m =>
            {
                var sourceLabel = string.Empty;
                try
                {
                    var configObj = JsonSerializer.Deserialize<Dictionary<string, string>>(m.ConfigJson);
                    if (configObj != null && configObj.TryGetValue("sourceLabel", out var label))
                    {
                        sourceLabel = label;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error deserializing ConfigJson for MappingId={MappingId}", m.MappingId);
                }

                return new SourceTagDto
                {
                    MappingId = m.MappingId,
                    MappingType = m.MappingType,
                    Name = m.Name,
                    SourceLabel = sourceLabel,
                    TargetId = m.TargetId,
                    CreatedAt = m.CreatedAt
                };
            }).ToList();

            _logger.LogInformation(
                "Mappings retrieved by target: TargetId={TargetId}, AgencyId={AgencyId}, Count={Count}",
                targetId, agencyId, dtos.Count);

            return ApiResponse<List<SourceTagDto>>.Ok(dtos, "Mappings retrieved successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving mappings by target: TargetId={TargetId}", targetId);
            return ApiResponse<List<SourceTagDto>>.Fail("Failed to retrieve mappings.");
        }
    }
}
