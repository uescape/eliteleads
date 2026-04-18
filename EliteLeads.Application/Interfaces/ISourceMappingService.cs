using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing source mappings: CSV profiles and source tags for API keys and webhooks.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public interface ISourceMappingService
{
    /// <summary>
    /// Saves a new CSV column mapping profile or updates an existing one.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy; null if user-only</param>
    /// <param name="userId">Required user ID who owns the profile</param>
    /// <param name="name">User-assigned name for the profile</param>
    /// <param name="columnMap">Dictionary of CSV columns to entity fields (e.g., { "firstName": "First Name" })</param>
    /// <returns>ApiResponse containing the saved CsvProfileDto</returns>
    Task<ApiResponse<CsvProfileDto>> SaveCsvProfileAsync(long? agencyId, long userId, string name, Dictionary<string, string> columnMap);

    /// <summary>
    /// Retrieves all saved CSV column mapping profiles for the user/agency.
    /// </summary>
    /// <param name="agencyId">Optional agency ID filter</param>
    /// <param name="userId">User ID filter</param>
    /// <returns>ApiResponse containing a list of CsvProfileDto</returns>
    Task<ApiResponse<List<CsvProfileDto>>> GetCsvProfilesAsync(long? agencyId, long userId);

    /// <summary>
    /// Tags an API key with a source label for lead source identification.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns the tag</param>
    /// <param name="apiKeyId">The API key ID to tag</param>
    /// <param name="sourceLabel">The source label (e.g., "Facebook Ads")</param>
    /// <returns>ApiResponse containing the created SourceTagDto</returns>
    Task<ApiResponse<SourceTagDto>> TagApiKeyAsync(long? agencyId, long userId, long apiKeyId, string sourceLabel);

    /// <summary>
    /// Tags a webhook with a source label for lead source identification.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns the tag</param>
    /// <param name="webhookId">The webhook ID to tag</param>
    /// <param name="sourceLabel">The source label (e.g., "LinkedIn Leads")</param>
    /// <returns>ApiResponse containing the created SourceTagDto</returns>
    Task<ApiResponse<SourceTagDto>> TagWebhookAsync(long? agencyId, long userId, long webhookId, string sourceLabel);

    /// <summary>
    /// Retrieves all source tags (both API key and webhook tags) for a specific target.
    /// </summary>
    /// <param name="targetId">The API key ID or webhook ID to find tags for</param>
    /// <param name="agencyId">Optional agency ID filter</param>
    /// <returns>ApiResponse containing a list of SourceTagDto</returns>
    Task<ApiResponse<List<SourceTagDto>>> GetMappingByTargetAsync(long targetId, long? agencyId);

    /// <summary>
    /// Retrieves a source mapping by ID with ownership validation.
    /// </summary>
    /// <param name="mappingId">The mapping ID to retrieve</param>
    /// <param name="userId">User ID requesting (for ownership check)</param>
    /// <param name="agencyId">Agency ID requesting (for ownership check)</param>
    /// <returns>The SourceMapping entity</returns>
    /// <exception cref="KeyNotFoundException">Thrown when mapping is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to access this mapping</exception>
    Task<SourceMapping> GetMappingByIdAsync(long mappingId, long userId, long? agencyId);

    /// <summary>
    /// Creates or updates a generic source mapping.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns the mapping</param>
    /// <param name="mappingId">Mapping ID if updating; null if creating</param>
    /// <param name="mappingType">Type of mapping (e.g., "ApiConnector")</param>
    /// <param name="name">Name of the mapping</param>
    /// <param name="targetId">Target ID (API key, webhook, connector, etc.)</param>
    /// <param name="configJson">Configuration JSON string</param>
    /// <returns>The created/updated SourceMapping entity</returns>
    Task<SourceMapping> UpsertMappingAsync(long? agencyId, long userId, long? mappingId, string mappingType, string name, long? targetId, string configJson);

    /// <summary>
    /// Soft-deletes a source mapping with ownership validation.
    /// </summary>
    /// <param name="mappingId">Mapping ID to delete</param>
    /// <param name="userId">User ID requesting (for ownership check)</param>
    /// <param name="agencyId">Agency ID requesting (for ownership check)</param>
    /// <exception cref="KeyNotFoundException">Thrown when mapping is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to delete this mapping</exception>
    Task DeleteMappingAsync(long mappingId, long userId, long? agencyId);

    /// <summary>
    /// Retrieves the first active source mapping by target ID and mapping type.
    /// Used for API connector mappings.
    /// </summary>
    /// <param name="targetId">The target ID (e.g., connector ID)</param>
    /// <param name="mappingType">The mapping type (e.g., "ApiConnector")</param>
    /// <returns>The SourceMapping entity, or null if not found</returns>
    Task<SourceMapping?> GetMappingByTargetAndTypeAsync(long targetId, string mappingType);

    /// <summary>
    /// Retrieves all source mappings for a user/agency with optional type filter.
    /// </summary>
    /// <param name="userId">User ID to filter mappings</param>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="mappingType">Optional mapping type filter (e.g., "CsvProfile", "ApiKeyTag", "WebhookTag")</param>
    /// <returns>List of SourceMapping entities</returns>
    Task<List<SourceMapping>> GetSourceMappingsAsync(long userId, long? agencyId, string? mappingType);
}
