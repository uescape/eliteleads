// EliteLeads.Application/Services/InsightsService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class InsightsService : IInsightsService
{
    private readonly EliteLeadsDbContext _context;

    public InsightsService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    // ── Shared helper ──────────────────────────────────────────────────────

    private static DateTime GetGroupKey(DateTime date, double spanDays)
    {
        if (spanDays <= 14)
            return date.Date;
        if (spanDays <= 90)
        {
            var diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return date.AddDays(-diff).Date;
        }
        return new DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private async Task<long> ResolveAgencyIdAsync(long userId)
    {
        var agencyId = await _context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.AgencyId)
            .FirstOrDefaultAsync();
        return agencyId ?? 0;
    }

    // ── Agency Performance ─────────────────────────────────────────────────

    public async Task<ApiResponse<AgencyPerformanceDto>> GetAgencyPerformanceAsync(DateTime from, DateTime to, long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        if (agencyId == 0)
            return ApiResponse<AgencyPerformanceDto>.Fail("Agency account required.");

        var spanDays = (to - from).TotalDays;

        // ── Agency users ──────────────────────────────────────────────────
        var agencyUsers = await _context.Users
            .Where(u => u.AgencyId == agencyId && u.IsActive == true)
            .Select(u => new { u.Id, FullName = u.FullName ?? "" })
            .AsNoTracking()
            .ToListAsync();

        var agencyUserIds = agencyUsers.Select(u => u.Id).ToList();

        // ── Members leaderboard (bulk queries, joined in-memory) ──────────
        var acquiredByMember = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt >= from && a.AcquiredAt <= to)
            .GroupBy(a => a.OwnerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var wonByMember = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.UpdatedAt >= from && a.UpdatedAt <= to
                && a.PipelineStage != null && a.PipelineStage.IsWon)
            .GroupBy(a => a.OwnerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var campaignsByMember = await _context.Campaigns
            .Where(c => c.AgencyId == agencyId && !c.IsDeleted && c.Status == "Active")
            .GroupBy(c => c.CreatedBy)
            .Select(g => new { CreatedBy = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var tasksByMember = await _context.LeadTasks
            .Where(t => t.AgencyId == agencyId && !t.IsDeleted
                && t.CompletedAt >= from && t.CompletedAt <= to)
            .GroupBy(t => t.AssignedToUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var members = agencyUsers.Select(u => new MemberPerformanceDetailDto
        {
            UserId = u.Id,
            FullName = u.FullName,
            AcquiredLeads = acquiredByMember.FirstOrDefault(x => x.OwnerId == u.Id)?.Count ?? 0,
            WonLeads = wonByMember.FirstOrDefault(x => x.OwnerId == u.Id)?.Count ?? 0,
            ActiveCampaigns = campaignsByMember.FirstOrDefault(x => x.CreatedBy == u.Id)?.Count ?? 0,
            TasksCompleted = tasksByMember.FirstOrDefault(x => x.UserId == u.Id)?.Count ?? 0
        }).ToList();

        // ── Credit trend + by-member ──────────────────────────────────────
        var creditTxns = await _context.LeadCreditTransactions
            .Where(t => t.AgencyId == agencyId && t.Credits < 0
                && t.CreatedAt >= from && t.CreatedAt <= to)
            .Select(t => new { t.CreatedAt, t.Credits, t.UserId })
            .AsNoTracking()
            .ToListAsync();

        var creditTrend = creditTxns
            .GroupBy(t => GetGroupKey(t.CreatedAt, spanDays))
            .Select(g => new TrendPointDto { Date = g.Key, Value = -g.Sum(t => t.Credits) })
            .OrderBy(p => p.Date)
            .ToList();

        var userNameMap = agencyUsers.ToDictionary(u => u.Id, u => u.FullName);
        var creditsByMember = creditTxns
            .Where(t => t.UserId.HasValue)
            .GroupBy(t => t.UserId!.Value)
            .Select(g => new MemberCreditDto
            {
                MemberName = userNameMap.GetValueOrDefault(g.Key, "Unknown"),
                CreditsSpent = -g.Sum(t => t.Credits)
            })
            .OrderByDescending(m => m.CreditsSpent)
            .ToList();

        // ── Intake trend (three sources) ──────────────────────────────────
        var acquiredDates = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt >= from && a.AcquiredAt <= to && a.AcquiredAt.HasValue)
            .Select(a => a.AcquiredAt!.Value)
            .ToListAsync();

        var importedDates = await _context.ImportLogs
            .Where(l => l.CreatedBy.HasValue && agencyUserIds.Contains(l.CreatedBy.Value)
                && l.ImportTime >= from && l.ImportTime <= to)
            .Select(l => l.ImportTime!.Value)
            .ToListAsync();

        var acquiredLeadIds = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.LeadId.HasValue)
            .Select(a => a.LeadId!.Value)
            .ToListAsync();

        var addedDates = await _context.Leads
            .Where(l => l.AgencyId == agencyId && l.IsDeleted != true
                && (l.IsPublic == null || l.IsPublic == false)
                && l.CreatedAt >= from && l.CreatedAt <= to
                && !acquiredLeadIds.Contains(l.LeadId))
            .Select(l => l.CreatedAt!.Value)
            .ToListAsync();

        var allBuckets = acquiredDates.Select(d => GetGroupKey(d, spanDays))
            .Concat(importedDates.Select(d => GetGroupKey(d, spanDays)))
            .Concat(addedDates.Select(d => GetGroupKey(d, spanDays)))
            .Distinct().OrderBy(d => d).ToList();

        var acqByDate = acquiredDates.GroupBy(d => GetGroupKey(d, spanDays)).ToDictionary(g => g.Key, g => g.Count());
        var impByDate = importedDates.GroupBy(d => GetGroupKey(d, spanDays)).ToDictionary(g => g.Key, g => g.Count());
        var addByDate = addedDates.GroupBy(d => GetGroupKey(d, spanDays)).ToDictionary(g => g.Key, g => g.Count());

        var intakeTrend = allBuckets.Select(d => new IntakeTrendPointDto
        {
            Date = d,
            Acquired = acqByDate.GetValueOrDefault(d),
            Imported = impByDate.GetValueOrDefault(d),
            Added = addByDate.GetValueOrDefault(d)
        }).ToList();

        return ApiResponse<AgencyPerformanceDto>.Ok(new AgencyPerformanceDto
        {
            Members = members,
            CreditTrend = creditTrend,
            CreditsByMember = creditsByMember,
            IntakeTrend = intakeTrend
        });
    }

    // ── Lead Velocity (stub — implemented in Task 3) ───────────────────────
    public Task<ApiResponse<LeadVelocityDto>> GetLeadVelocityAsync(DateTime from, DateTime to, long userId)
        => Task.FromResult(ApiResponse<LeadVelocityDto>.Ok(new LeadVelocityDto()));

    // ── Conversion Reports (stub — implemented in Task 4) ─────────────────
    public Task<ApiResponse<ConversionReportsDto>> GetConversionReportsAsync(DateTime from, DateTime to, long userId)
        => Task.FromResult(ApiResponse<ConversionReportsDto>.Ok(new ConversionReportsDto()));
}
