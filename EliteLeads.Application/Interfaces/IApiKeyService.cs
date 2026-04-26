using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing API key lifecycle: generation, validation, revocation, and usage tracking.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public interface IApiKeyService
{
    /// <summary>
    /// Generates a new API key for the specified agency/user.
    /// Returns the created ApiKey entity with the full key (shown once).
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy; null if user-only key</param>
    /// <param name="userId">Required user ID who owns the key</param>
    /// <param name="keyName">Friendly name for the key</param>
    /// <returns>Tuple of (apiKey entity, fullKey) for response</returns>
    Task<(ApiKey ApiKey, string FullKey)> GenerateNewKeyAsync(long? agencyId, long userId, string keyName);

    /// <summary>
    /// Retrieves all active (non-deleted) API keys for the user/agency.
    /// Validates that the requesting user owns the keys being queried.
    /// </summary>
    /// <param name="agencyId">Optional agency ID filter</param>
    /// <param name="userId">User ID filter</param>
    /// <param name="requestingUserId">User ID requesting the keys (for ownership validation)</param>
    /// <returns>Task of IReadOnlyList of active ApiKey entities</returns>
    Task<IReadOnlyList<ApiKey>> GetKeysAsync(long? agencyId, long userId, long requestingUserId);

    /// <summary>
    /// Soft-deletes an API key by setting IsDeleted = true.
    /// Validates ownership before revocation. Throws exceptions for error conditions.
    /// </summary>
    /// <param name="keyId">The API key ID to revoke</param>
    /// <param name="requestingUserId">User ID requesting the revocation (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <returns>True if revocation succeeded</returns>
    /// <exception cref="KeyNotFoundException">Thrown when API key is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to revoke this key</exception>
    Task<bool> RevokeKeyAsync(long keyId, long requestingUserId, long? requestingAgencyId);

    /// <summary>
    /// Validates an API key by verifying its hash against stored keys.
    /// </summary>
    /// <param name="keyValue">The full API key to validate</param>
    /// <returns>The ApiKey entity if valid, null if not found or deleted</returns>
    Task<ApiKey?> ValidateKeyAsync(string keyValue);

    /// <summary>
    /// Records key usage by updating LastUsedAt to current UTC time.
    /// </summary>
    /// <param name="keyId">The API key ID to update</param>
    /// <returns>True if update succeeded, false if key not found</returns>
    Task<bool> RecordKeyUsageAsync(long keyId);
}
