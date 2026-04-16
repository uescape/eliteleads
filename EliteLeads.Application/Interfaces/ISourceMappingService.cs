using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Common.Models;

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
}
