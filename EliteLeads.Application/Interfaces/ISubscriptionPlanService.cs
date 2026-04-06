using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISubscriptionPlanService
{
    Task<ApiResponse<List<SubscriptionPlanDto>>> GetAllAsync();
    Task<ApiResponse<SubscriptionPlanDto>> UpdateAsync(long planId, UpdateSubscriptionPlanDto dto, long adminUserId);
}
