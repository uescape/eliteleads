using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IInsightsService
{
    Task<ApiResponse<AgencyPerformanceDto>> GetAgencyPerformanceAsync(DateTime from, DateTime to, long userId);
    Task<ApiResponse<LeadVelocityDto>> GetLeadVelocityAsync(DateTime from, DateTime to, long userId);
    Task<ApiResponse<ConversionReportsDto>> GetConversionReportsAsync(DateTime from, DateTime to, long userId);
}
