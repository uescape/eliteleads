using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IMarketplaceService
{
    /// <summary>
    /// Publishes a lead to the public pool. Sets Lead.IsPublic = true, awards credits,
    /// and applies quota boost to the publishing user.
    /// The caller must own the lead (OwnerId == userId or Lead.AgencyId == user.AgencyId).
    /// </summary>
    Task<ApiResponse<PublishLeadResultDto>> PublishLeadAsync(long leadId, long userId);

    /// <summary>
    /// Acquires a lead: checks quota, creates a LeadAcquisition snapshot, deducts credits
    /// if the lead is from the public pool, increments quota, and logs a LeadActivity.
    /// Throws QuotaExceededException if quota is exhausted.
    /// Returns ApiResponse.Fail if credits are insufficient or lead is already acquired.
    /// </summary>
    Task<ApiResponse<AcquiredLeadResponseDto>> AcquireLeadAsync(long leadId, long userId);

    /// <summary>
    /// Returns the credit balance and the 10 most recent transactions for the user or their agency.
    /// </summary>
    Task<ApiResponse<CreditBalanceDto>> GetCreditBalanceAsync(long userId);

    Task<ApiResponse<MarketplaceConfigDto>> GetConfigAsync();
    Task<ApiResponse<MarketplaceConfigDto>> UpdateConfigAsync(UpdateMarketplaceConfigDto dto, long adminUserId);
}
