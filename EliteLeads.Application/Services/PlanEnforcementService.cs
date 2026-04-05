using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Exceptions;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

public class PlanEnforcementService : IPlanEnforcementService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IPlanResolverService _planResolver;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<PlanEnforcementService> _logger;

    public PlanEnforcementService(
        EliteLeadsDbContext context,
        IPlanResolverService planResolver,
        UserManager<ApplicationUser> userManager,
        ILogger<PlanEnforcementService> logger)
    {
        _context = context;
        _planResolver = planResolver;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task CheckLeadQuotaAsync(long userId)
    {
        if (await IsSuperAdminAsync(userId))
            return;

        var plan = await _planResolver.ResolveAsync(userId);
        if (plan == null) return; // No plan configured — allow
        if (plan.MaxLeads == -1) return; // Unlimited

        var user = await _context.Users.FindAsync(userId);
        if (user == null) return;

        if (user.LeadQuotaUsed >= plan.MaxLeads)
            throw new QuotaExceededException(plan.PlanName, user.LeadQuotaUsed, plan.MaxLeads);
    }

    public async Task CheckFeatureAsync(long userId, string feature)
    {
        if (await IsSuperAdminAsync(userId))
            return;

        var plan = await _planResolver.ResolveAsync(userId);
        if (plan == null)
            throw new FeatureNotAvailableException(feature, "None");

        if (!GetFeatureFlag(plan, feature))
            throw new FeatureNotAvailableException(feature, plan.PlanName);
    }

    public async Task IncrementQuotaAsync(long userId)
    {
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LeadQuotaUsed, u => u.LeadQuotaUsed + 1));
    }

    public async Task ResetMonthlyQuotasAsync()
    {
        _logger.LogInformation("Running monthly quota reset at {Time}", DateTime.UtcNow);

        // Reset quota for solo users on Monthly plans
        var soloUserIds = await _context.Users
            .Where(u => u.AgencyId == null
                && u.SubscriptionPlanId != null
                && u.SubscriptionPlan!.QuotaResetType == "Monthly"
                && u.LeadQuotaUsed > 0)
            .Select(u => u.Id)
            .ToListAsync();

        if (soloUserIds.Count > 0)
        {
            await _context.Users
                .Where(u => soloUserIds.Contains(u.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.LeadQuotaUsed, 0));
        }

        // Reset quota for agency members whose agency has a Monthly plan
        var agencyMemberIds = await _context.Users
            .Where(u => u.AgencyId != null
                && u.Agency!.SubscriptionPlan != null
                && u.Agency.SubscriptionPlan.QuotaResetType == "Monthly"
                && u.LeadQuotaUsed > 0)
            .Select(u => u.Id)
            .ToListAsync();

        if (agencyMemberIds.Count > 0)
        {
            await _context.Users
                .Where(u => agencyMemberIds.Contains(u.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.LeadQuotaUsed, 0));
        }

        _logger.LogInformation("Monthly quota reset complete. Solo: {Solo}, Agency members: {Agency}",
            soloUserIds.Count, agencyMemberIds.Count);
    }

    private async Task<bool> IsSuperAdminAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user != null && await _userManager.IsInRoleAsync(user, "SuperAdmin");
    }

    private static bool GetFeatureFlag(SubscriptionPlan plan, string feature) => feature switch
    {
        PlanFeature.Pipeline => plan.CanUsePipeline,
        PlanFeature.ActivityLog => plan.CanUseActivityLog,
        PlanFeature.ExportData => plan.CanExportData,
        PlanFeature.Campaigns => plan.CanManageCampaigns,
        PlanFeature.Rbac => plan.CanUseRbac,
        PlanFeature.BypassMasking => plan.CanBypassMasking,
        PlanFeature.Marketplace => plan.CanAccessMarketplace,
        _ => false
    };
}
