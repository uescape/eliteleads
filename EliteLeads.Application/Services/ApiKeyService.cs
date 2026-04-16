using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Utilities;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing API key lifecycle.
/// Handles key generation, validation, revocation, and usage tracking.
/// </summary>
public class ApiKeyService : IApiKeyService
{
    private readonly IRepository<ApiKey> _repository;
    private readonly ILogger<ApiKeyService> _logger;

    public ApiKeyService(IRepository<ApiKey> repository, ILogger<ApiKeyService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates a new API key for the specified agency/user.
    /// </summary>
    public async Task<(string FullKey, string KeyHash)> GenerateNewKeyAsync(long? agencyId, long userId, string keyName)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(keyName))
        {
            throw new ArgumentException("KeyName cannot be null or empty.", nameof(keyName));
        }

        // Generate new key
        var (fullKey, prefix, hash) = ApiKeyGenerator.GenerateNewKey();

        // Create entity
        var apiKey = new ApiKey
        {
            AgencyId = agencyId,
            UserId = userId,
            KeyName = keyName,
            KeyPrefix = prefix,
            KeyHash = hash,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastUsedAt = null,
            IsDeleted = false
        };

        // Save to database
        await _repository.AddAsync(apiKey);

        _logger.LogInformation(
            "API key generated: KeyName={KeyName}, AgencyId={AgencyId}, UserId={UserId}",
            keyName, agencyId, userId);

        return (fullKey, hash);
    }

    /// <summary>
    /// Retrieves all active API keys for the user/agency.
    /// </summary>
    public IQueryable<ApiKey> GetKeysAsync(long? agencyId, long userId)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        // Filter by agency if provided, otherwise by user only
        IQueryable<ApiKey> query = _repository.GetAllAsync().Result.AsQueryable();

        // Apply filters: active keys only
        query = query
            .Where(k => k.UserId == userId)
            .Where(k => k.IsDeleted != true)
            .Where(k => k.IsActive);

        // Filter by agency if provided
        if (agencyId.HasValue && agencyId > 0)
        {
            query = query.Where(k => k.AgencyId == agencyId);
        }

        return query;
    }

    /// <summary>
    /// Soft-deletes an API key by setting IsDeleted = true.
    /// </summary>
    public async Task<bool> RevokeKeyAsync(long keyId, long requestingUserId, long? requestingAgencyId)
    {
        // Validate input
        if (keyId <= 0)
        {
            throw new ArgumentException("KeyId must be greater than 0.", nameof(keyId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Get the key
        var allKeys = await _repository.GetAllAsync();
        var apiKey = allKeys.FirstOrDefault(k => k.ApiKeyId == keyId);

        if (apiKey == null)
        {
            _logger.LogWarning("API key not found for revocation: KeyId={KeyId}", keyId);
            return false;
        }

        // Validate ownership: key must belong to requesting user
        if (apiKey.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized revocation attempt: KeyId={KeyId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                keyId, requestingUserId, apiKey.UserId);
            return false;
        }

        // If agency-scoped, validate agency ownership
        if (requestingAgencyId.HasValue && apiKey.AgencyId.HasValue)
        {
            if (apiKey.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency revocation attempt: KeyId={KeyId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    keyId, requestingAgencyId, apiKey.AgencyId);
                return false;
            }
        }

        // Soft delete
        apiKey.IsDeleted = true;
        _repository.Update(apiKey);

        _logger.LogInformation(
            "API key revoked: KeyId={KeyId}, UserId={UserId}, AgencyId={AgencyId}",
            keyId, requestingUserId, requestingAgencyId);

        return true;
    }

    /// <summary>
    /// Validates an API key by verifying its hash against stored keys.
    /// </summary>
    public async Task<ApiKey?> ValidateKeyAsync(string keyValue)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(keyValue))
        {
            _logger.LogWarning("Validation attempted with null/empty key");
            return null;
        }

        // Get all active keys
        var allKeys = await _repository.GetAllAsync();
        var activeKeys = allKeys
            .Where(k => k.IsActive && k.IsDeleted != true)
            .ToList();

        // Check each key's hash
        foreach (var apiKey in activeKeys)
        {
            if (ApiKeyGenerator.VerifyKey(keyValue, apiKey.KeyHash))
            {
                _logger.LogInformation("API key validated successfully: KeyId={KeyId}", apiKey.ApiKeyId);
                return apiKey;
            }
        }

        _logger.LogWarning("API key validation failed: invalid key provided");
        return null;
    }

    /// <summary>
    /// Records key usage by updating LastUsedAt.
    /// </summary>
    public async Task<bool> RecordKeyUsageAsync(long keyId)
    {
        // Validate input
        if (keyId <= 0)
        {
            throw new ArgumentException("KeyId must be greater than 0.", nameof(keyId));
        }

        // Get the key
        var allKeys = await _repository.GetAllAsync();
        var apiKey = allKeys.FirstOrDefault(k => k.ApiKeyId == keyId);

        if (apiKey == null)
        {
            _logger.LogWarning("API key not found for usage recording: KeyId={KeyId}", keyId);
            return false;
        }

        // Update last used time
        apiKey.LastUsedAt = DateTime.UtcNow;
        _repository.Update(apiKey);

        _logger.LogInformation("API key usage recorded: KeyId={KeyId}", keyId);

        return true;
    }
}
