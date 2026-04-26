using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Utilities;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing API key lifecycle.
/// Handles key generation, validation, revocation, and usage tracking.
/// </summary>
public class ApiKeyService : IApiKeyService
{
    private readonly IRepository<ApiKey> _repository;
    private readonly ILogger<ApiKeyService> _logger;
    private readonly EliteLeadsDbContext _context;

    public ApiKeyService(IRepository<ApiKey> repository, ILogger<ApiKeyService> logger, EliteLeadsDbContext context)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Generates a new API key for the specified agency/user.
    /// Returns tuple with entity and full key (shown only once).
    /// </summary>
    public async Task<(ApiKey ApiKey, string FullKey)> GenerateNewKeyAsync(long? agencyId, long userId, string keyName)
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
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "API key generated: KeyName={KeyName}, AgencyId={AgencyId}, UserId={UserId}",
            keyName, agencyId, userId);

        return (apiKey, fullKey);
    }

    /// <summary>
    /// Retrieves all active API keys for the user/agency.
    /// Filters at the database level for performance and applies ownership validation.
    /// </summary>
    public async Task<IReadOnlyList<ApiKey>> GetKeysAsync(long? agencyId, long userId, long requestingUserId)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Validate ownership: requesting user must own the keys being queried
        if (requestingUserId != userId)
        {
            _logger.LogWarning(
                "Unauthorized key query attempt: RequestingUserId={RequestingUserId}, QueryUserId={QueryUserId}",
                requestingUserId, userId);
            throw new UnauthorizedAccessException("User cannot query another user's keys");
        }

        // Build predicate for database-level filtering
        Expression<Func<ApiKey, bool>> predicate;

        if (agencyId.HasValue && agencyId > 0)
        {
            // Filter by agency and user, only active non-deleted keys
            predicate = k => k.UserId == userId && k.AgencyId == agencyId && k.IsDeleted != true && k.IsActive;
        }
        else
        {
            // Filter by user only, only active non-deleted keys
            predicate = k => k.UserId == userId && k.IsDeleted != true && k.IsActive;
        }

        // Execute query at database level
        var keys = await _repository.GetAsync(predicate);

        _logger.LogInformation(
            "API keys retrieved: UserId={UserId}, AgencyId={AgencyId}, KeyCount={KeyCount}",
            userId, agencyId, keys.Count);

        return keys;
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

        // Get the key using database-level filtering (single-key lookup)
        var keys = await _repository.GetAsync(k => k.ApiKeyId == keyId && k.IsDeleted != true);
        var apiKey = keys.FirstOrDefault();

        if (apiKey == null)
        {
            _logger.LogWarning("API key not found for revocation: KeyId={KeyId}", keyId);
            throw new KeyNotFoundException("API key not found");
        }

        // Validate ownership: key must belong to requesting user
        if (apiKey.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized revocation attempt: KeyId={KeyId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                keyId, requestingUserId, apiKey.UserId);
            throw new UnauthorizedAccessException("User cannot revoke another user's key");
        }

        // Validate agency ownership: if key is agency-scoped, requestor must be from same agency
        if (apiKey.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || apiKey.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency revocation attempt: KeyId={KeyId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    keyId, requestingAgencyId, apiKey.AgencyId);
                throw new UnauthorizedAccessException("User cannot revoke key from different agency");
            }
        }

        // Soft delete
        apiKey.IsDeleted = true;
        _repository.Update(apiKey);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "API key revoked: KeyId={KeyId}, UserId={UserId}, AgencyId={AgencyId}",
            keyId, requestingUserId, requestingAgencyId);

        return true;
    }

    /// <summary>
    /// Validates an API key by verifying its hash against stored keys.
    /// Filters active keys at database level for performance.
    /// Note: This method does not perform authorization checks, as it is called during
    /// API key authentication and receives untrusted input (the key value itself).
    /// </summary>
    public async Task<ApiKey?> ValidateKeyAsync(string keyValue)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(keyValue))
        {
            _logger.LogWarning("Validation attempted with null/empty key");
            return null;
        }

        // Get all active keys using database-level filtering
        var activeKeys = await _repository.GetAsync(k => k.IsActive && k.IsDeleted != true);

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

        // Get the key using database-level filtering (single-key lookup)
        var keys = await _repository.GetAsync(k => k.ApiKeyId == keyId && k.IsDeleted != true);
        var apiKey = keys.FirstOrDefault();

        if (apiKey == null)
        {
            _logger.LogWarning("API key not found for usage recording: KeyId={KeyId}", keyId);
            return false;
        }

        // Update last used time
        apiKey.LastUsedAt = DateTime.UtcNow;
        _repository.Update(apiKey);
        await _context.SaveChangesAsync();

        _logger.LogInformation("API key usage recorded: KeyId={KeyId}", keyId);

        return true;
    }
}
