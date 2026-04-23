using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service that handles lead creation originating from external API calls
/// (i.e. requests authenticated with an X-API-Key header, not a JWT token).
/// </summary>
public interface ILeadsApiService
{
    /// <summary>
    /// Validates the inbound payload and creates a new lead record scoped to the
    /// agency that owns <paramref name="apiKeyId"/>.
    /// </summary>
    /// <param name="dto">Validated inbound payload from the external caller.</param>
    /// <param name="agencyId">Agency that owns the authenticating API key (injected from the key record).</param>
    /// <param name="apiKeyId">ID of the API key used for authentication (logged for audit).</param>
    /// <returns>
    /// <see cref="ApiResponse{T}"/> wrapping <see cref="InboundLeadResponseDto"/> on success,
    /// or a failure response with a validation/error message.
    /// </returns>
    Task<ApiResponse<InboundLeadResponseDto>> CreateLeadAsync(
        CreateLeadApiDto dto,
        long agencyId,
        long apiKeyId);
}
