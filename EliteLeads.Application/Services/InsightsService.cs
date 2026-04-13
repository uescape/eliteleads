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
            return new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);
        if (spanDays <= 90)
        {
            var diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var monday = date.AddDays(-diff);
            return new DateTime(monday.Year, monday.Month, monday.Day, 0, 0, 0, DateTimeKind.Utc);
        }
        return new DateTime(date.Year, date.Month, 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private async Task<long> ResolveAgencyIdAsync(long userId)
    {
        var agencyId = await _context.Users
            .Where(u => u.Id == userId)
            .AsNoTracking()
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
            .AsNoTracking()
            .GroupBy(a => a.OwnerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .ToListAsync();

        // WonLeads: counts acquisitions currently in a Won stage whose UpdatedAt falls in range.
        // This is an approximation — UpdatedAt is used as a proxy for the won date.
        var wonByMember = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.UpdatedAt >= from && a.UpdatedAt <= to
                && a.PipelineStageId != null)
            .Join(_context.PipelineStages.Where(ps => ps.IsWon && !ps.IsDeleted),
                  a => a.PipelineStageId,
                  ps => ps.StageId,
                  (a, ps) => a.OwnerId)
            .GroupBy(ownerId => ownerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        var campaignsByMember = await _context.Campaigns
            .Where(c => c.AgencyId == agencyId && !c.IsDeleted && c.Status == "Active")
            .AsNoTracking()
            .GroupBy(c => c.CreatedBy)
            .Select(g => new { CreatedBy = g.Key, Count = g.Count() })
            .ToListAsync();

        var tasksByMember = await _context.LeadTasks
            .Where(t => t.AgencyId == agencyId && !t.IsDeleted
                && t.CompletedAt >= from && t.CompletedAt <= to)
            .AsNoTracking()
            .GroupBy(t => t.AssignedToUserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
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
            .AsNoTracking()
            .Select(a => a.AcquiredAt!.Value)
            .ToListAsync();

        var importedDates = await _context.ImportLogs
            .Where(l => agencyUserIds.Contains(l.UserId)
                && l.ImportTime >= from && l.ImportTime <= to)
            .AsNoTracking()
            .Select(l => l.ImportTime!.Value)
            .ToListAsync();

        var addedDates = await _context.Leads
            .Where(l => l.AgencyId == agencyId && l.IsDeleted != true
                && (l.IsPublic == null || l.IsPublic == false)
                && l.CreatedAt >= from && l.CreatedAt <= to
                && !_context.LeadAcquisitions.Any(a => a.AgencyId == agencyId && a.LeadId == l.LeadId))
            .AsNoTracking()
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

    // ── Lead Velocity ─────────────────────────────────────────────────────
    public async Task<ApiResponse<LeadVelocityDto>> GetLeadVelocityAsync(DateTime from, DateTime to, long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        if (agencyId == 0)
            return ApiResponse<LeadVelocityDto>.Fail("Agency account required.");

        var spanDays = (to - from).TotalDays;

        // ── Funnel: current stage of all active acquisitions ──────────────
        var stages = await _context.PipelineStages
            .Where(s => s.AgencyId == agencyId && !s.IsDeleted)
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new { s.StageId, s.StageName, s.Color })
            .AsNoTracking()
            .ToListAsync();

        var leadCountsByStage = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true && a.PipelineStageId.HasValue)
            .AsNoTracking()
            .GroupBy(a => a.PipelineStageId!.Value)
            .Select(g => new { StageId = g.Key, Count = g.Count() })
            .ToListAsync();

        var funnel = stages.Select(s => new StageFunnelDto
        {
            StageName = s.StageName,
            Color = s.Color,
            LeadCount = leadCountsByStage.FirstOrDefault(x => x.StageId == s.StageId)?.Count ?? 0
        }).ToList();

        // ── Time in stage: from StageChanged activity log ─────────────────
        var agencyAcqIds = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true)
            .AsNoTracking()
            .Select(a => a.AcquisitionId)
            .ToListAsync();

        var stageActivities = await _context.LeadActivities
            .Where(a => agencyAcqIds.Contains(a.AcquiredLeadId)
                && a.ActivityType == "StageChanged"
                && a.CreatedAt >= from && a.CreatedAt <= to)
            .OrderBy(a => a.AcquiredLeadId)
            .ThenBy(a => a.CreatedAt)
            .Select(a => new { a.AcquiredLeadId, a.CreatedAt, a.OldValue })
            .AsNoTracking()
            .ToListAsync();

        var stageTimes = new Dictionary<string, List<double>>();
        for (int i = 0; i < stageActivities.Count - 1; i++)
        {
            var curr = stageActivities[i];
            var next = stageActivities[i + 1];
            if (curr.AcquiredLeadId != next.AcquiredLeadId) continue;
            var stageName = curr.OldValue ?? "Unknown";
            var days = (next.CreatedAt - curr.CreatedAt).TotalDays;
            if (!stageTimes.TryGetValue(stageName, out var list))
            {
                list = [];
                stageTimes[stageName] = list;
            }
            list.Add(days);
        }

        var timeInStage = stageTimes
            .Select(kv => new TimeInStageDto
            {
                StageName = kv.Key,
                AverageDays = Math.Round(kv.Value.Average(), 1)
            })
            .OrderByDescending(t => t.AverageDays)
            .ToList();

        // ── Throughput: entering vs exiting ───────────────────────────────
        var enteringDates = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt.HasValue && a.AcquiredAt >= from && a.AcquiredAt <= to)
            .AsNoTracking()
            .Select(a => a.AcquiredAt!.Value)
            .ToListAsync();

        var exitingDates = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.UpdatedAt >= from && a.UpdatedAt <= to
                && a.PipelineStageId != null)
            .AsNoTracking()
            .Join(_context.PipelineStages.Where(ps => (ps.IsWon || ps.IsLost) && !ps.IsDeleted),
                  a => a.PipelineStageId,
                  ps => ps.StageId,
                  (a, ps) => a.UpdatedAt!.Value)
            .ToListAsync();

        var throughputBuckets = enteringDates.Select(d => GetGroupKey(d, spanDays))
            .Concat(exitingDates.Select(d => GetGroupKey(d, spanDays)))
            .Distinct().OrderBy(d => d).ToList();

        var enteringByDate = enteringDates.GroupBy(d => GetGroupKey(d, spanDays)).ToDictionary(g => g.Key, g => g.Count());
        var exitingByDate = exitingDates.GroupBy(d => GetGroupKey(d, spanDays)).ToDictionary(g => g.Key, g => g.Count());

        var throughput = throughputBuckets.Select(d => new ThroughputPointDto
        {
            Date = d,
            Entering = enteringByDate.GetValueOrDefault(d),
            Exiting = exitingByDate.GetValueOrDefault(d)
        }).ToList();

        return ApiResponse<LeadVelocityDto>.Ok(new LeadVelocityDto
        {
            Funnel = funnel,
            TimeInStage = timeInStage,
            Throughput = throughput
        });
    }

    // ── Conversion Reports (stub — implemented in Task 4) ─────────────────
    public Task<ApiResponse<ConversionReportsDto>> GetConversionReportsAsync(DateTime from, DateTime to, long userId)
        => Task.FromResult(ApiResponse<ConversionReportsDto>.Ok(new ConversionReportsDto()));
}
