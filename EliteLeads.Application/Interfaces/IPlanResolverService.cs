using EliteLeads.Application.DTOs;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

public interface IPlanResolverService
{
    Task<SubscriptionPlan?> ResolveAsync(long userId);
    Task<PlanInfoDto?> GetPlanInfoAsync(long userId);
}
