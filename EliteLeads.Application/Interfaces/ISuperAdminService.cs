using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISuperAdminService
{
    Task<ApiResponse<PlatformOverviewDto>> GetPlatformOverviewAsync();
    Task<ApiResponse<List<AgencySummaryDto>>> GetAgenciesAsync();
    Task<ApiResponse<AgencyDetailDto>> GetAgencyDetailAsync(long agencyId);
    Task<ApiResponse<bool>> UpdateAgencyPlanAsync(long agencyId, UpdateAgencyPlanDto dto, long adminUserId);
    Task<ApiResponse<bool>> OverrideAgencyQuotaAsync(long agencyId, OverrideAgencyQuotaDto dto, long adminUserId);
    Task<ApiResponse<bool>> AdjustAgencyCreditAsync(long agencyId, AdjustAgencyCreditDto dto, long adminUserId);
}
