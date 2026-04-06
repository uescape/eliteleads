using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class SubscriptionPlanService : ISubscriptionPlanService
{
    private readonly EliteLeadsDbContext _context;

    public SubscriptionPlanService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<SubscriptionPlanDto>>> GetAllAsync()
    {
        var plans = await _context.SubscriptionPlans
            .OrderBy(p => p.PlanId)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<SubscriptionPlanDto>>.Ok(plans.Select(p => new SubscriptionPlanDto
        {
            PlanId = p.PlanId,
            PlanName = p.PlanName,
            PriceMonthly = p.PriceMonthly,
            MaxLeads = p.MaxLeads,
            MaxUsers = p.MaxUsers,
            QuotaResetType = p.QuotaResetType,
            CanUsePipeline = p.CanUsePipeline,
            CanUseActivityLog = p.CanUseActivityLog,
            CanExportData = p.CanExportData,
            CanManageCampaigns = p.CanManageCampaigns,
            CanUseRbac = p.CanUseRbac,
            CanBypassMasking = p.CanBypassMasking,
            CanAccessMarketplace = p.CanAccessMarketplace,
            IsActive = p.IsActive
        }).ToList());
    }

    public async Task<ApiResponse<SubscriptionPlanDto>> UpdateAsync(long planId, UpdateSubscriptionPlanDto dto, long adminUserId)
    {
        var plan = await _context.SubscriptionPlans.FindAsync(planId);
        if (plan == null)
            return ApiResponse<SubscriptionPlanDto>.Fail("Plan not found.");

        plan.PriceMonthly = dto.PriceMonthly;
        plan.MaxLeads = dto.MaxLeads;
        plan.MaxUsers = dto.MaxUsers;
        plan.QuotaResetType = dto.QuotaResetType;
        plan.CanUsePipeline = dto.CanUsePipeline;
        plan.CanUseActivityLog = dto.CanUseActivityLog;
        plan.CanExportData = dto.CanExportData;
        plan.CanManageCampaigns = dto.CanManageCampaigns;
        plan.CanUseRbac = dto.CanUseRbac;
        plan.CanBypassMasking = dto.CanBypassMasking;
        plan.CanAccessMarketplace = dto.CanAccessMarketplace;
        plan.IsActive = dto.IsActive;
        plan.UpdatedBy = adminUserId;
        plan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return ApiResponse<SubscriptionPlanDto>.Ok(new SubscriptionPlanDto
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
            IsActive = plan.IsActive
        });
    }
}
