using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class PlanResolverService : IPlanResolverService
{
    private readonly EliteLeadsDbContext _context;

    // Per-request cache (this service is registered as Scoped)
    private long _cachedUserId = -1;
    private SubscriptionPlan? _cachedPlan;

    public PlanResolverService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<SubscriptionPlan?> ResolveAsync(long userId)
    {
        if (_cachedUserId == userId)
            return _cachedPlan;

        var user = await _context.Users
            .Include(u => u.Agency)
                .ThenInclude(a => a!.SubscriptionPlan)
            .Include(u => u.SubscriptionPlan)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            _cachedUserId = userId;
            _cachedPlan = null;
            return null;
        }

        // Agency members inherit the agency's plan
        if (user.AgencyId != null && user.Agency?.SubscriptionPlan != null)
        {
            _cachedUserId = userId;
            _cachedPlan = user.Agency.SubscriptionPlan;
            return _cachedPlan;
        }

        // Solo user uses their own plan
        _cachedUserId = userId;
        _cachedPlan = user.SubscriptionPlan;
        return _cachedPlan;
    }

    public async Task<PlanInfoDto?> GetPlanInfoAsync(long userId)
    {
        var user = await _context.Users
            .Include(u => u.Agency)
                .ThenInclude(a => a!.SubscriptionPlan)
            .Include(u => u.SubscriptionPlan)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return null;

        var plan = user.AgencyId != null && user.Agency?.SubscriptionPlan != null
            ? user.Agency.SubscriptionPlan
            : user.SubscriptionPlan;

        if (plan == null)
            return new PlanInfoDto { PlanName = "None", LeadQuotaUsed = user.LeadQuotaUsed };

        return new PlanInfoDto
        {
            PlanId = plan.PlanId,
            PlanName = plan.PlanName,
            PriceMonthly = plan.PriceMonthly,
            MaxLeads = plan.MaxLeads,
            MaxUsers = plan.MaxUsers,
            QuotaResetType = plan.QuotaResetType,
            CanUsePipeline = plan.CanUsePipeline,
            CanUseActivityLog = plan.CanUseActivityLog,
            CanExportData = plan.CanExportData,
            CanManageCampaigns = plan.CanManageCampaigns,
            CanUseRbac = plan.CanUseRbac,
            CanBypassMasking = plan.CanBypassMasking,
            CanAccessMarketplace = plan.CanAccessMarketplace,
            LeadQuotaUsed = user.LeadQuotaUsed
        };
    }
}
