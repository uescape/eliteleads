using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class SuperAdminService : ISuperAdminService
{
    private readonly EliteLeadsDbContext _context;

    public SuperAdminService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<PlatformOverviewDto>> GetPlatformOverviewAsync()
    {
        var totalAgencies = await _context.Agencies.CountAsync();
        var activeAgencies = await _context.Agencies.CountAsync(a => a.IsActive);
        var totalUsers = await _context.Users.CountAsync();
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var mau = await _context.Users.CountAsync(u => u.LastLogin >= thirtyDaysAgo);
        var publicPool = await _context.Leads.CountAsync(l => l.IsPublic == true);
        var credits = await _context.LeadCreditTransactions
            .SumAsync(t => (long?)t.Credits) ?? 0L;

        return ApiResponse<PlatformOverviewDto>.Ok(new PlatformOverviewDto
        {
            TotalAgencies = totalAgencies,
            ActiveAgencies = activeAgencies,
            TotalUsers = totalUsers,
            MonthlyActiveUsers = mau,
            PublicLeadPoolSize = publicPool,
            TotalCreditsInCirculation = credits
        });
    }

    public async Task<ApiResponse<List<AgencySummaryDto>>> GetAgenciesAsync()
    {
        var agencies = await _context.Agencies
            .Include(a => a.SubscriptionPlan)
            .AsNoTracking()
            .OrderBy(a => a.AgencyName)
            .ToListAsync();

        if (!agencies.Any())
            return ApiResponse<List<AgencySummaryDto>>.Ok(new List<AgencySummaryDto>());

        var agencyIds = agencies.Select(a => a.AgencyId).ToList();

        var memberCounts = await _context.Users
            .Where(u => u.AgencyId != null && agencyIds.Contains(u.AgencyId.Value))
            .GroupBy(u => u.AgencyId!.Value)
            .Select(g => new { AgencyId = g.Key, Count = g.Count() })
            .ToListAsync();

        var acquiredCounts = await _context.LeadAcquisitions
            .Where(a => a.AgencyId != null && agencyIds.Contains(a.AgencyId.Value) && a.IsDeleted != true)
            .GroupBy(a => a.AgencyId!.Value)
            .Select(g => new { AgencyId = g.Key, Count = g.Count() })
            .ToListAsync();

        var creditSums = await _context.LeadCreditTransactions
            .Where(t => t.AgencyId != null && agencyIds.Contains(t.AgencyId.Value))
            .GroupBy(t => t.AgencyId!.Value)
            .Select(g => new { AgencyId = g.Key, Sum = g.Sum(t => (long?)t.Credits) ?? 0L })
            .ToListAsync();

        var memberDict = memberCounts.ToDictionary(m => m.AgencyId, m => m.Count);
        var acquiredDict = acquiredCounts.ToDictionary(a => a.AgencyId, a => a.Count);
        var creditDict = creditSums.ToDictionary(c => c.AgencyId, c => c.Sum);

        var result = agencies.Select(a => new AgencySummaryDto
        {
            AgencyId = a.AgencyId,
            AgencyName = a.AgencyName,
            PlanName = a.SubscriptionPlan?.PlanName,
            SubscriptionStatus = a.SubscriptionStatus,
            MemberCount = memberDict.GetValueOrDefault(a.AgencyId, 0),
            AcquiredLeads = acquiredDict.GetValueOrDefault(a.AgencyId, 0),
            CreditBalance = creditDict.GetValueOrDefault(a.AgencyId, 0L)
        }).ToList();

        return ApiResponse<List<AgencySummaryDto>>.Ok(result);
    }

    public async Task<ApiResponse<AgencyDetailDto>> GetAgencyDetailAsync(long agencyId)
    {
        var agency = await _context.Agencies
            .Include(a => a.Owner)
            .Include(a => a.SubscriptionPlan)
            .Include(a => a.Members)
            .AsNoTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.AgencyId == agencyId);

        if (agency == null)
            return ApiResponse<AgencyDetailDto>.Fail("Agency not found.");

        var totalAcquired = await _context.LeadAcquisitions
            .CountAsync(a => a.AgencyId == agencyId && a.IsDeleted != true);

        var creditBalance = await _context.LeadCreditTransactions
            .Where(t => t.AgencyId == agencyId)
            .SumAsync(t => (long?)t.Credits) ?? 0L;

        var quotaLimit = agency.SubscriptionPlan?.MaxLeads ?? -1;

        var dto = new AgencyDetailDto
        {
            AgencyId = agency.AgencyId,
            AgencyName = agency.AgencyName,
            OwnerName = agency.Owner?.FullName ?? agency.Owner?.UserName ?? "Unknown",
            SubscriptionPlanId = agency.SubscriptionPlanId,
            PlanName = agency.SubscriptionPlan?.PlanName,
            SubscriptionStatus = agency.SubscriptionStatus,
            SubscriptionStart = agency.SubscriptionStart,
            SubscriptionEnd = agency.SubscriptionEnd,
            MaxUsers = agency.MaxUsers,
            IsActive = agency.IsActive,
            TotalAcquiredLeads = totalAcquired,
            CreditBalance = creditBalance,
            Members = agency.Members.Select(m => new MemberQuotaDto
            {
                UserId = m.Id,
                FullName = m.FullName ?? "Unknown",
                Email = m.Email ?? string.Empty,
                LeadQuotaUsed = m.LeadQuotaUsed,
                QuotaLimit = quotaLimit
            }).ToList()
        };

        return ApiResponse<AgencyDetailDto>.Ok(dto);
    }

    public async Task<ApiResponse<bool>> UpdateAgencyPlanAsync(long agencyId, UpdateAgencyPlanDto dto, long adminUserId)
    {
        var agency = await _context.Agencies.FindAsync(agencyId);
        if (agency == null)
            return ApiResponse<bool>.Fail("Agency not found.");

        var plan = await _context.SubscriptionPlans.FindAsync(dto.PlanId);
        if (plan == null)
            return ApiResponse<bool>.Fail("Plan not found.");

        agency.SubscriptionPlanId = dto.PlanId;
        agency.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> OverrideAgencyQuotaAsync(long agencyId, OverrideAgencyQuotaDto dto, long adminUserId)
    {
        var agency = await _context.Agencies.FindAsync(agencyId);
        if (agency == null)
            return ApiResponse<bool>.Fail("Agency not found.");

        if (dto.NewQuotaUsed < 0)
            return ApiResponse<bool>.Fail("Quota override value must be non-negative.");

        await _context.Users
            .Where(u => u.AgencyId == agencyId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LeadQuotaUsed, dto.NewQuotaUsed));

        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> AdjustAgencyCreditAsync(long agencyId, AdjustAgencyCreditDto dto, long adminUserId)
    {
        var agency = await _context.Agencies.FindAsync(agencyId);
        if (agency == null)
            return ApiResponse<bool>.Fail("Agency not found.");

        if (dto.Amount == 0)
            return ApiResponse<bool>.Fail("Amount must be non-zero.");

        _context.LeadCreditTransactions.Add(new LeadCreditTransaction
        {
            AgencyId = agencyId,
            Type = "AdminAdjustment",
            Credits = dto.Amount,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? "Admin adjustment" : dto.Reason,
            CreatedBy = adminUserId,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        return ApiResponse<bool>.Ok(true);
    }
}
