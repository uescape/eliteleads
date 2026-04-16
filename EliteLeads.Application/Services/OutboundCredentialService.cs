using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Utilities;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;
using System.Text.Json;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing outbound credentials for external service integrations.
/// Handles encryption, storage, and access control for sensitive credential data.
/// </summary>
public class OutboundCredentialService : IOutboundCredentialService
{
    private readonly IRepository<OutboundCredential> _repository;
    private readonly IEncryptionService _encryptionService;
    private readonly ILogger<OutboundCredentialService> _logger;
    private readonly EliteLeadsDbContext _context;

    public OutboundCredentialService(
        IRepository<OutboundCredential> repository,
        IEncryptionService encryptionService,
        ILogger<OutboundCredentialService> logger,
        EliteLeadsDbContext context)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Saves a new outbound credential with encryption.
    /// </summary>
    public async Task<OutboundCredentialDto> SaveCredentialAsync(long? agencyId, long userId, string serviceName, string credentialJson)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(serviceName) || serviceName.Length > 50 || serviceName.Length < 1)
        {
            throw new ArgumentException("ServiceName must be between 1 and 50 characters.", nameof(serviceName));
        }

        if (string.IsNullOrWhiteSpace(credentialJson))
        {
            throw new ArgumentException("CredentialJson cannot be null or empty.", nameof(credentialJson));
        }

        // Validate JSON format
        try
        {
            JsonDocument.Parse(credentialJson);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException("CredentialJson must be valid JSON.", nameof(credentialJson), ex);
        }

        // Encrypt the credential
        string encryptedJson;
        try
        {
            encryptedJson = _encryptionService.Encrypt(credentialJson);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to encrypt credential for service: {ServiceName}", serviceName);
            throw new InvalidOperationException("Failed to encrypt credential.", ex);
        }

        // Create and save the entity
        var credential = new OutboundCredential
        {
            AgencyId = agencyId,
            UserId = userId,
            ServiceName = serviceName,
            CredentialJson = encryptedJson,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _repository.AddAsync(credential);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Credential saved: ServiceName={ServiceName}, UserId={UserId}, AgencyId={AgencyId}",
            serviceName, userId, agencyId);

        return new OutboundCredentialDto
        {
            CredentialId = credential.CredentialId,
            ServiceName = credential.ServiceName,
            MaskedValue = MaskCredential(credentialJson),
            IsActive = credential.IsActive,
            CreatedAt = credential.CreatedAt,
            UpdatedAt = credential.UpdatedAt
        };
    }

    /// <summary>
    /// Retrieves a credential for display purposes (masked value only).
    /// </summary>
    public async Task<OutboundCredentialDto?> GetCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId)
    {
        // Validate input
        if (credentialId <= 0)
        {
            throw new ArgumentException("CredentialId must be greater than 0.", nameof(credentialId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Get credential using database-level filtering
        var credentials = await _repository.GetAsync(c => c.CredentialId == credentialId && c.IsDeleted != true);
        var credential = credentials.FirstOrDefault();

        if (credential == null)
        {
            _logger.LogWarning("Credential not found for retrieval: CredentialId={CredentialId}", credentialId);
            return null;
        }

        // Validate ownership: credential must belong to requesting user
        if (credential.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized credential access attempt: CredentialId={CredentialId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                credentialId, requestingUserId, credential.UserId);
            throw new UnauthorizedAccessException("User cannot access another user's credential");
        }

        // Validate agency ownership if credential is agency-scoped
        if (credential.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || credential.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency credential access attempt: CredentialId={CredentialId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    credentialId, requestingAgencyId, credential.AgencyId);
                throw new UnauthorizedAccessException("User cannot access credential from different agency");
            }
        }

        _logger.LogInformation(
            "Credential retrieved: CredentialId={CredentialId}, UserId={UserId}",
            credentialId, requestingUserId);

        // Decrypt just for masking (don't expose decrypted value)
        string decryptedJson;
        try
        {
            decryptedJson = _encryptionService.Decrypt(credential.CredentialJson);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to decrypt credential for display: CredentialId={CredentialId}", credentialId);
            // Return masked without exposing decryption error details
            return new OutboundCredentialDto
            {
                CredentialId = credential.CredentialId,
                ServiceName = credential.ServiceName,
                MaskedValue = "••••••••",
                IsActive = credential.IsActive,
                CreatedAt = credential.CreatedAt,
                UpdatedAt = credential.UpdatedAt
            };
        }

        return new OutboundCredentialDto
        {
            CredentialId = credential.CredentialId,
            ServiceName = credential.ServiceName,
            MaskedValue = MaskCredential(decryptedJson),
            IsActive = credential.IsActive,
            CreatedAt = credential.CreatedAt,
            UpdatedAt = credential.UpdatedAt
        };
    }

    /// <summary>
    /// Soft-deletes a credential.
    /// </summary>
    public async Task<bool> DeleteCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId)
    {
        // Validate input
        if (credentialId <= 0)
        {
            throw new ArgumentException("CredentialId must be greater than 0.", nameof(credentialId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Get credential using database-level filtering
        var credentials = await _repository.GetAsync(c => c.CredentialId == credentialId && c.IsDeleted != true);
        var credential = credentials.FirstOrDefault();

        if (credential == null)
        {
            _logger.LogWarning("Credential not found for deletion: CredentialId={CredentialId}", credentialId);
            throw new KeyNotFoundException("Credential not found");
        }

        // Validate ownership
        if (credential.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized credential deletion attempt: CredentialId={CredentialId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                credentialId, requestingUserId, credential.UserId);
            throw new UnauthorizedAccessException("User cannot delete another user's credential");
        }

        // Validate agency ownership if credential is agency-scoped
        if (credential.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || credential.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency credential deletion attempt: CredentialId={CredentialId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    credentialId, requestingAgencyId, credential.AgencyId);
                throw new UnauthorizedAccessException("User cannot delete credential from different agency");
            }
        }

        // Soft delete
        credential.IsDeleted = true;
        credential.UpdatedAt = DateTime.UtcNow;
        _repository.Update(credential);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Credential deleted: CredentialId={CredentialId}, UserId={UserId}, AgencyId={AgencyId}",
            credentialId, requestingUserId, requestingAgencyId);

        return true;
    }

    /// <summary>
    /// Internal method to decrypt a credential for backend-to-backend API calls.
    /// Never expose this via API endpoint.
    /// </summary>
    public async Task<string?> DecryptCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId)
    {
        // Validate input
        if (credentialId <= 0)
        {
            throw new ArgumentException("CredentialId must be greater than 0.", nameof(credentialId));
        }

        if (requestingUserId <= 0)
        {
            throw new ArgumentException("RequestingUserId must be greater than 0.", nameof(requestingUserId));
        }

        // Get credential using database-level filtering
        var credentials = await _repository.GetAsync(c => c.CredentialId == credentialId && c.IsDeleted != true);
        var credential = credentials.FirstOrDefault();

        if (credential == null)
        {
            _logger.LogWarning("Credential not found for decryption: CredentialId={CredentialId}", credentialId);
            return null;
        }

        // Validate ownership
        if (credential.UserId != requestingUserId)
        {
            _logger.LogWarning(
                "Unauthorized credential decryption attempt: CredentialId={CredentialId}, RequestingUserId={UserId}, ActualUserId={ActualUserId}",
                credentialId, requestingUserId, credential.UserId);
            throw new UnauthorizedAccessException("User cannot decrypt another user's credential");
        }

        // Validate agency ownership if credential is agency-scoped
        if (credential.AgencyId.HasValue)
        {
            if (!requestingAgencyId.HasValue || credential.AgencyId != requestingAgencyId)
            {
                _logger.LogWarning(
                    "Unauthorized agency credential decryption attempt: CredentialId={CredentialId}, RequestingAgencyId={AgencyId}, ActualAgencyId={ActualAgencyId}",
                    credentialId, requestingAgencyId, credential.AgencyId);
                throw new UnauthorizedAccessException("User cannot decrypt credential from different agency");
            }
        }

        // Decrypt for actual use
        try
        {
            var decryptedJson = _encryptionService.Decrypt(credential.CredentialJson);
            _logger.LogInformation("Credential decrypted: CredentialId={CredentialId}, UserId={UserId}", credentialId, requestingUserId);
            return decryptedJson;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Failed to decrypt credential: CredentialId={CredentialId}", credentialId);
            throw new InvalidOperationException("Failed to decrypt credential.", ex);
        }
    }

    /// <summary>
    /// Lists all configured external services for the user/agency.
    /// </summary>
    public async Task<IReadOnlyList<ListServicesResponseDto>> ListServicesAsync(long? agencyId, long userId)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        // Build predicate for database-level filtering
        Expression<Func<OutboundCredential, bool>> predicate;

        if (agencyId.HasValue && agencyId > 0)
        {
            // Filter by agency and user, only active non-deleted credentials
            predicate = c => c.UserId == userId && c.AgencyId == agencyId && c.IsDeleted != true;
        }
        else
        {
            // Filter by user only, only active non-deleted credentials
            predicate = c => c.UserId == userId && c.IsDeleted != true;
        }

        // Execute query at database level
        var credentials = await _repository.GetAsync(predicate);

        // Group by service name and get distinct services
        var services = credentials
            .GroupBy(c => c.ServiceName)
            .Select(g => new ListServicesResponseDto
            {
                ServiceName = g.Key,
                LastUsedAt = null, // OutboundCredential doesn't track LastUsedAt yet
                IsActive = g.Any(c => c.IsActive)
            })
            .OrderBy(s => s.ServiceName)
            .ToList();

        _logger.LogInformation(
            "Services listed: UserId={UserId}, AgencyId={AgencyId}, ServiceCount={ServiceCount}",
            userId, agencyId, services.Count);

        return services;
    }

    /// <summary>
    /// Masks a credential value by showing only the last 4 characters.
    /// Format: "••••••••abcd" where 'abcd' are the last 4 chars.
    /// </summary>
    private string MaskCredential(string decryptedJson)
    {
        if (string.IsNullOrEmpty(decryptedJson) || decryptedJson.Length < 4)
        {
            return "••••••••";
        }

        string lastFour = decryptedJson.Substring(decryptedJson.Length - 4);
        return $"••••••••{lastFour}";
    }
}
