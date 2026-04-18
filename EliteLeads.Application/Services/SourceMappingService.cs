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

    /// <summary>
    /// Retrieves a source mapping by ID with ownership validation.
    /// </summary>
    public async Task<SourceMapping> GetMappingByIdAsync(long mappingId, long userId, long? agencyId)
    {
        // Validate input
        if (mappingId <= 0)
        {
            _logger.LogWarning("Invalid mappingId for GetMappingByIdAsync: {MappingId}", mappingId);
            throw new ArgumentException("MappingId must be greater than 0.", nameof(mappingId));
        }

        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for GetMappingByIdAsync: {UserId}", userId);
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        try
        {
            // Get the mapping
            var mappings = await _repository.GetAsync(m =>
                m.MappingId == mappingId &&
                m.UserId == userId &&
                m.IsDeleted != true);

            var mapping = mappings.FirstOrDefault();

            if (mapping == null)
            {
                _logger.LogWarning("Mapping not found for retrieval: MappingId={MappingId}", mappingId);
                throw new KeyNotFoundException($"Mapping {mappingId} not found.");
            }

            // Validate agency ownership if applicable
            if (agencyId.HasValue && mapping.AgencyId != agencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency mapping retrieval attempt: MappingId={MappingId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    mappingId, agencyId, mapping.AgencyId);
                throw new UnauthorizedAccessException("User is not authorized to access this mapping.");
            }

            return mapping;
        }
        catch (KeyNotFoundException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving mapping: MappingId={MappingId}", mappingId);
            throw;
        }
    }

    /// <summary>
    /// Creates or updates a generic source mapping.
    /// </summary>
    public async Task<SourceMapping> UpsertMappingAsync(long? agencyId, long userId, long? mappingId, string mappingType, string name, long? targetId, string configJson)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for UpsertMappingAsync: {UserId}", userId);
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(mappingType))
        {
            _logger.LogWarning("Invalid mappingType for UpsertMappingAsync: mappingType is null or empty");
            throw new ArgumentException("MappingType cannot be null or empty.", nameof(mappingType));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            _logger.LogWarning("Invalid name for UpsertMappingAsync: name is null or empty");
            throw new ArgumentException("Name cannot be null or empty.", nameof(name));
        }

        try
        {
            SourceMapping mapping;

            if (mappingId.HasValue && mappingId.Value > 0)
            {
                // Update existing
                mapping = await GetMappingByIdAsync(mappingId.Value, userId, agencyId);

                mapping.Name = name;
                mapping.MappingType = mappingType;
                mapping.ConfigJson = configJson;
                mapping.TargetId = targetId;
                mapping.UpdatedAt = DateTime.UtcNow;

                _repository.Update(mapping);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Source mapping updated: MappingId={MappingId}, MappingType={MappingType}, Name={Name}, UserId={UserId}",
                    mapping.MappingId, mappingType, name, userId);
            }
            else
            {
                // Create new
                mapping = new SourceMapping
                {
                    AgencyId = agencyId,
                    UserId = userId,
                    MappingType = mappingType,
                    Name = name,
                    TargetId = targetId,
                    ConfigJson = configJson,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                await _repository.AddAsync(mapping);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Source mapping created: MappingId={MappingId}, MappingType={MappingType}, Name={Name}, UserId={UserId}",
                    mapping.MappingId, mappingType, name, userId);
            }

            return mapping;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error upserting source mapping: MappingType={MappingType}, Name={Name}, UserId={UserId}",
                mappingType, name, userId);
            throw;
        }
    }

    /// <summary>
    /// Soft-deletes a source mapping with ownership validation.
    /// </summary>
    public async Task DeleteMappingAsync(long mappingId, long userId, long? agencyId)
    {
        // Validate input
        if (mappingId <= 0)
        {
            _logger.LogWarning("Invalid mappingId for DeleteMappingAsync: {MappingId}", mappingId);
            throw new ArgumentException("MappingId must be greater than 0.", nameof(mappingId));
        }

        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for DeleteMappingAsync: {UserId}", userId);
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        try
        {
            // Get and validate mapping
            var mapping = await GetMappingByIdAsync(mappingId, userId, agencyId);

            // Soft delete
            mapping.IsDeleted = true;
            _repository.Update(mapping);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Source mapping deleted: MappingId={MappingId}, UserId={UserId}",
                mappingId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting source mapping: MappingId={MappingId}, UserId={UserId}",
                mappingId, userId);
            throw;
        }
    }

    /// <summary>
    /// Retrieves the first active source mapping by target ID and mapping type.
    /// Used for API connector mappings.
    /// </summary>
    public async Task<SourceMapping?> GetMappingByTargetAndTypeAsync(long targetId, string mappingType)
    {
        // Validate input
        if (targetId <= 0)
        {
            _logger.LogWarning("Invalid targetId for GetMappingByTargetAndTypeAsync: {TargetId}", targetId);
            throw new ArgumentException("TargetId must be greater than 0.", nameof(targetId));
        }

        if (string.IsNullOrWhiteSpace(mappingType))
        {
            _logger.LogWarning("Invalid mappingType for GetMappingByTargetAndTypeAsync: mappingType is null or empty");
            throw new ArgumentException("MappingType cannot be null or empty.", nameof(mappingType));
        }

        try
        {
            // Get mapping by target and type
            var mappings = await _repository.GetAsync(m =>
                m.TargetId == targetId &&
                m.MappingType == mappingType &&
                m.IsDeleted != true);

            return mappings.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving mapping by target and type: TargetId={TargetId}, MappingType={MappingType}",
                targetId, mappingType);
            throw;
        }
    }

    /// <summary>
    /// Retrieves all source mappings for a user/agency with optional type filter.
    /// </summary>
    public async Task<List<SourceMapping>> GetSourceMappingsAsync(long userId, long? agencyId, string? mappingType)
    {
        // Validate input
        if (userId <= 0)
        {
            _logger.LogWarning("Invalid userId for GetSourceMappingsAsync: {UserId}", userId);
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        try
        {
            // Build query with ownership validation
            var mappingsQuery = await _repository.GetAsync(m =>
                m.UserId == userId &&
                (agencyId == null || m.AgencyId == agencyId) &&
                m.IsDeleted != true);

            // Convert to list for filtering and return
            var mappingsList = mappingsQuery.ToList();

            // Filter by mapping type if provided
            if (!string.IsNullOrEmpty(mappingType))
            {
                mappingsList = mappingsList.Where(m => m.MappingType == mappingType).ToList();
            }

            _logger.LogInformation(
                "Source mappings retrieved: UserId={UserId}, AgencyId={AgencyId}, MappingType={MappingType}, Count={Count}",
                userId, agencyId, mappingType ?? "(all)", mappingsList.Count);

            return mappingsList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving source mappings: UserId={UserId}, AgencyId={AgencyId}, MappingType={MappingType}",
                userId, agencyId, mappingType);
            throw;
        }
    }
}
