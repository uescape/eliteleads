using EliteLeads.Application.DTOs.DataIntegration;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing outbound credentials for external service integrations.
/// Handles encryption, storage, and access control for sensitive credential data.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public interface IOutboundCredentialService
{
    /// <summary>
    /// Saves a new outbound credential with encryption.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy; null if user-only credential</param>
    /// <param name="userId">Required user ID who owns the credential</param>
    /// <param name="serviceName">The external service name (e.g., "Salesforce")</param>
    /// <param name="credentialJson">The credential JSON to encrypt and store</param>
    /// <returns>The saved credential DTO (with masked value)</returns>
    /// <exception cref="ArgumentException">Thrown when validation fails</exception>
    Task<OutboundCredentialDto> SaveCredentialAsync(long? agencyId, long userId, string serviceName, string credentialJson);

    /// <summary>
    /// Retrieves a credential for display purposes (masked value only, never decrypted).
    /// Validates ownership before returning.
    /// </summary>
    /// <param name="credentialId">The credential ID to retrieve</param>
    /// <param name="requestingUserId">User ID requesting the credential (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <returns>The credential DTO with masked value, or null if not found</returns>
    Task<OutboundCredentialDto?> GetCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId);

    /// <summary>
    /// Soft-deletes a credential by setting IsDeleted = true.
    /// Validates ownership before deletion.
    /// </summary>
    /// <param name="credentialId">The credential ID to delete</param>
    /// <param name="requestingUserId">User ID requesting the deletion (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <returns>True if deletion succeeded</returns>
    /// <exception cref="KeyNotFoundException">Thrown when credential is not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when user is not authorized to delete this credential</exception>
    Task<bool> DeleteCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId);

    /// <summary>
    /// Internal method to decrypt a credential for actual API calls to external services.
    /// Should only be called from service-to-service backend code, never exposed via API endpoint.
    /// Validates ownership before decryption.
    /// </summary>
    /// <param name="credentialId">The credential ID to decrypt</param>
    /// <param name="requestingUserId">User ID requesting the decryption (for ownership check)</param>
    /// <param name="requestingAgencyId">Agency ID of requesting user (for ownership check)</param>
    /// <returns>The decrypted credential JSON, or null if not found</returns>
    Task<string?> DecryptCredentialAsync(long credentialId, long requestingUserId, long? requestingAgencyId);

    /// <summary>
    /// Lists all configured external services for the user/agency.
    /// Returns distinct service names with metadata (active status, last used).
    /// </summary>
    /// <param name="agencyId">Optional agency ID filter</param>
    /// <param name="userId">User ID filter</param>
    /// <returns>List of service response DTOs</returns>
    Task<IReadOnlyList<ListServicesResponseDto>> ListServicesAsync(long? agencyId, long userId);
}
