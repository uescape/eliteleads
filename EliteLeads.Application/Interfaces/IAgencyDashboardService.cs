using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IAgencyDashboardService
{
    Task<ApiResponse<AgencyDashboardDto>> GetDashboardAsync(long userId);
}
