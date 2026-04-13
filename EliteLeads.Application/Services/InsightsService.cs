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
            .Where(u => u.Id == userId && u.IsActive == true)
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
            .AsNoTracking()
            .Join(_context.PipelineStages.Where(ps => ps.IsWon && !ps.IsDeleted),
                  a => a.PipelineStageId,
                  ps => ps.StageId,
                  (a, ps) => a.OwnerId)
            .GroupBy(ownerId => ownerId)
            .Select(g => new { OwnerId = g.Key, Count = g.Count() })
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
        var stageActivities = await _context.LeadActivities
            .Where(a => _context.LeadAcquisitions
                    .Any(acq => acq.AcquisitionId == a.AcquiredLeadId
                             && acq.AgencyId == agencyId
                             && acq.IsDeleted != true)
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
                && a.UpdatedAt.HasValue && a.UpdatedAt >= from && a.UpdatedAt <= to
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

    // ── Conversion Reports ────────────────────────────────────────────────
    public async Task<ApiResponse<ConversionReportsDto>> GetConversionReportsAsync(DateTime from, DateTime to, long userId)
    {
        var agencyId = await ResolveAgencyIdAsync(userId);
        if (agencyId == 0)
            return ApiResponse<ConversionReportsDto>.Fail("Agency account required.");

        var spanDays = (to - from).TotalDays;

        // Get won stage IDs once (reuse across all queries)
        var wonStageIds = await _context.PipelineStages
            .Where(ps => ps.IsWon && !ps.IsDeleted)
            .AsNoTracking()
            .Select(ps => ps.StageId)
            .ToListAsync();

        var lostStageIds = await _context.PipelineStages
            .Where(ps => ps.IsLost && !ps.IsDeleted)
            .AsNoTracking()
            .Select(ps => ps.StageId)
            .ToListAsync();

        // ── Win/Loss trend ─────────────────────────────────────────────────
        var winLossRaw = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.UpdatedAt.HasValue && a.UpdatedAt >= from && a.UpdatedAt <= to
                && a.PipelineStageId.HasValue)
            .AsNoTracking()
            .Select(a => new { UpdatedAt = a.UpdatedAt!.Value, a.PipelineStageId })
            .ToListAsync();

        var winLossBuckets = winLossRaw
            .Where(a => wonStageIds.Contains(a.PipelineStageId!.Value) || lostStageIds.Contains(a.PipelineStageId!.Value))
            .Select(a => GetGroupKey(a.UpdatedAt, spanDays)).Distinct().OrderBy(d => d).ToList();

        var winLossTrend = winLossBuckets.Select(d => new WinLossTrendPointDto
        {
            Date = d,
            Won = winLossRaw.Count(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value) && GetGroupKey(a.UpdatedAt, spanDays) == d),
            Lost = winLossRaw.Count(a => a.PipelineStageId.HasValue && lostStageIds.Contains(a.PipelineStageId.Value) && GetGroupKey(a.UpdatedAt, spanDays) == d)
        }).ToList();

        // ── Win rate by source ────────────────────────────────────────────
        // Source is a nav property — project SourceId then resolve display text in memory
        var sourceRaw = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt >= from && a.AcquiredAt <= to)
            .AsNoTracking()
            .Select(a => new { a.SourceId, a.PipelineStageId })
            .ToListAsync();

        var sourceIds = sourceRaw.Where(a => a.SourceId.HasValue).Select(a => a.SourceId!.Value).Distinct().ToList();
        var sourceNameMap = await _context.Lookups
            .Where(l => sourceIds.Contains(l.Id))
            .AsNoTracking()
            .Select(l => new { l.Id, l.DisplayText })
            .ToListAsync();
        var sourceDisplayMap = sourceNameMap.ToDictionary(l => l.Id, l => l.DisplayText);

        var bySource = sourceRaw
            .GroupBy(a => a.SourceId.HasValue ? sourceDisplayMap.GetValueOrDefault(a.SourceId.Value, "Unknown") : "Unknown")
            .Select(g =>
            {
                var total = g.Count();
                var won = g.Count(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value));
                return new SourceConversionDto
                {
                    SourceName = g.Key,
                    Total = total,
                    Won = won,
                    WinRate = total > 0 ? Math.Round((double)won / total * 100, 1) : 0
                };
            })
            .OrderByDescending(s => s.Total)
            .ToList();

        // ── Win rate by member ────────────────────────────────────────────
        // OwnerId is non-nullable long on the entity
        var memberRaw = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt >= from && a.AcquiredAt <= to)
            .AsNoTracking()
            .Select(a => new { a.OwnerId, a.PipelineStageId })
            .ToListAsync();

        var ownerIds = memberRaw.Select(a => a.OwnerId).Distinct().ToList();
        var ownerNames = await _context.Users
            .Where(u => ownerIds.Contains(u.Id))
            .AsNoTracking()
            .Select(u => new { u.Id, u.FullName })
            .ToListAsync();
        var ownerNameMap = ownerNames.ToDictionary(u => u.Id, u => u.FullName ?? "Unknown");

        var byMember = memberRaw
            .GroupBy(a => ownerNameMap.GetValueOrDefault(a.OwnerId, "Unknown"))
            .Select(g =>
            {
                var total = g.Count();
                var won = g.Count(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value));
                return new MemberConversionDto
                {
                    MemberName = g.Key,
                    Total = total,
                    Won = won,
                    WinRate = total > 0 ? Math.Round((double)won / total * 100, 1) : 0
                };
            })
            .OrderByDescending(m => m.Total)
            .ToList();

        // ── Campaign conversions ──────────────────────────────────────────
        var campaigns = await _context.Campaigns
            .Where(c => c.AgencyId == agencyId && !c.IsDeleted)
            .AsNoTracking()
            .Select(c => new { c.CampaignId, c.Name })
            .ToListAsync();

        var campaignIds = campaigns.Select(c => c.CampaignId).ToList();

        // Explicit Join to avoid navigation property access in WHERE clause
        var campaignLeadRaw = await _context.CampaignLeads
            .Where(cl => campaignIds.Contains(cl.CampaignId) && cl.AddedAt >= from && cl.AddedAt <= to)
            .Join(_context.LeadAcquisitions.Where(a => a.IsDeleted != true),
                  cl => cl.AcquiredLeadId,
                  a => a.AcquisitionId,
                  (cl, a) => new { cl.CampaignId, a.PipelineStageId })
            .AsNoTracking()
            .ToListAsync();

        var campaignConversions = campaigns.Select(c =>
        {
            var leads = campaignLeadRaw.Where(cl => cl.CampaignId == c.CampaignId).ToList();
            var won = leads.Count(l => l.PipelineStageId.HasValue && wonStageIds.Contains(l.PipelineStageId.Value));
            return new CampaignConversionDto
            {
                CampaignName = c.Name,
                TotalLeads = leads.Count,
                WonLeads = won,
                ConversionRate = leads.Count > 0 ? Math.Round((double)won / leads.Count * 100, 1) : 0
            };
        }).OrderByDescending(c => c.TotalLeads).ToList();

        // ── Marketplace ROI ───────────────────────────────────────────────
        var creditTxns = await _context.LeadCreditTransactions
            .Where(t => t.AgencyId == agencyId && t.Credits < 0
                && t.CreatedAt >= from && t.CreatedAt <= to)
            .AsNoTracking()
            .Select(t => new { t.CreatedAt, t.Credits })
            .ToListAsync();

        var totalCreditsSpent = -creditTxns.Sum(t => t.Credits);

        var roiAcqs = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true
                && a.AcquiredAt.HasValue && a.AcquiredAt >= from && a.AcquiredAt <= to)
            .AsNoTracking()
            .Select(a => new
            {
                AcquiredAt = a.AcquiredAt!.Value,
                a.PipelineStageId
            })
            .ToListAsync();

        var leadsAcquired = roiAcqs.Count;
        var leadsWon = roiAcqs.Count(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value));

        var roiBuckets = creditTxns.Select(t => GetGroupKey(t.CreatedAt, spanDays))
            .Concat(roiAcqs.Where(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value))
                .Select(a => GetGroupKey(a.AcquiredAt, spanDays)))
            .Distinct().OrderBy(d => d).ToList();

        var creditsByDate = creditTxns.GroupBy(t => GetGroupKey(t.CreatedAt, spanDays))
            .ToDictionary(g => g.Key, g => -g.Sum(t => t.Credits));
        // Wins bucketed by AcquiredAt (purchase date), not the stage-change date.
        // This is an approximation — see similar note on wonByMember in GetAgencyPerformanceAsync.
        var winsByDate = roiAcqs
            .Where(a => a.PipelineStageId.HasValue && wonStageIds.Contains(a.PipelineStageId.Value))
            .GroupBy(a => GetGroupKey(a.AcquiredAt, spanDays))
            .ToDictionary(g => g.Key, g => g.Count());

        var roiTrend = roiBuckets.Select(d => new RoiTrendPointDto
        {
            Date = d,
            CreditsSpent = creditsByDate.GetValueOrDefault(d),
            Wins = winsByDate.GetValueOrDefault(d)
        }).ToList();

        return ApiResponse<ConversionReportsDto>.Ok(new ConversionReportsDto
        {
            WinLoss = new WinLossDto
            {
                Trend = winLossTrend,
                BySource = bySource,
                ByMember = byMember
            },
            Campaigns = campaignConversions,
            MarketplaceRoi = new MarketplaceRoiDto
            {
                TotalCreditsSpent = totalCreditsSpent,
                LeadsAcquired = leadsAcquired,
                LeadsWon = leadsWon,
                CostPerWin = leadsWon > 0 ? Math.Round((double)totalCreditsSpent / leadsWon, 2) : null,
                Trend = roiTrend
            }
        });
    }
}
