using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class AgencyDashboardService : IAgencyDashboardService
{
    private readonly EliteLeadsDbContext _context;

    public AgencyDashboardService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<AgencyDashboardDto>> GetDashboardAsync(long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.AgencyId == null)
            return ApiResponse<AgencyDashboardDto>.Fail("Agency account required.");

        var agencyId = user.AgencyId.Value;

        var agency = await _context.Agencies.FindAsync(agencyId);
        if (agency == null || !agency.IsActive)
            return ApiResponse<AgencyDashboardDto>.Fail("Agency not found.");

        var isOwner = user.Id == agency.OwnerUserId;

        // Summary stats — sequential (DbContext is not thread-safe)
        var totalMembers = await _context.Users
            .CountAsync(u => u.AgencyId == agencyId);

        var totalAcquired = await _context.LeadAcquisitions
            .CountAsync(a => a.AgencyId == agencyId && a.IsDeleted != true);

        var wonLeads = await _context.LeadAcquisitions
            .Where(a => a.AgencyId == agencyId
                && a.IsDeleted != true
                && a.PipelineStage != null
                && a.PipelineStage.IsWon)
            .CountAsync();

        var activeCampaigns = await _context.Campaigns
            .CountAsync(c => c.AgencyId == agencyId && !c.IsDeleted);

        var creditBalance = await _context.LeadCreditTransactions
            .Where(t => t.AgencyId == agencyId)
            .SumAsync(t => (long?)t.Credits) ?? 0L;

        var dto = new AgencyDashboardDto
        {
            AgencyName = agency.AgencyName,
            TotalMembers = totalMembers,
            TotalAcquiredLeads = totalAcquired,
            WonLeads = wonLeads,
            ActiveCampaigns = activeCampaigns,
            CreditBalance = creditBalance,
            Campaigns = await BuildCampaignProgressAsync(agencyId),
            Members = isOwner ? await BuildMemberPerformanceAsync(agencyId) : new List<MemberPerformanceDto>()
        };

        return ApiResponse<AgencyDashboardDto>.Ok(dto);
    }

    private async Task<List<CampaignProgressDto>> BuildCampaignProgressAsync(long agencyId)
    {
        var campaigns = await _context.Campaigns
            .Where(c => c.AgencyId == agencyId && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        if (!campaigns.Any())
            return new List<CampaignProgressDto>();

        var campaignIds = campaigns.Select(c => c.CampaignId).ToList();

        // Bulk load campaign leads
        var campaignLeads = await _context.CampaignLeads
            .Where(cl => campaignIds.Contains(cl.CampaignId))
            .AsNoTracking()
            .ToListAsync();

        // Bulk load acquisitions with pipeline stage
        var acquisitionIds = campaignLeads.Select(cl => cl.AcquiredLeadId).Distinct().ToList();
        var acquisitions = await _context.LeadAcquisitions
            .Include(a => a.PipelineStage)
            .Where(a => acquisitionIds.Contains(a.AcquisitionId) && a.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();
        var acqDict = acquisitions.ToDictionary(a => a.AcquisitionId);

        // Bulk load task stats grouped by campaign and completion status
        var taskStats = await _context.LeadTasks
            .Where(t => t.CampaignId != null
                && campaignIds.Contains(t.CampaignId.Value)
                && !t.IsDeleted)
            .GroupBy(t => new { t.CampaignId, IsDone = t.Status == "Done" })
            .Select(g => new { g.Key.CampaignId, g.Key.IsDone, Count = g.Count() })
            .AsNoTracking()
            .ToListAsync();

        // Compute per-campaign progress in-memory
        var result = new List<CampaignProgressDto>();
        foreach (var campaign in campaigns)
        {
            var cAcqIds = campaignLeads
                .Where(cl => cl.CampaignId == campaign.CampaignId)
                .Select(cl => cl.AcquiredLeadId)
                .ToList();

            var cAcqs = cAcqIds
                .Where(id => acqDict.ContainsKey(id))
                .Select(id => acqDict[id])
                .ToList();

            var activeTasks = taskStats
                .FirstOrDefault(t => t.CampaignId == campaign.CampaignId && !t.IsDone)?.Count ?? 0;
            var completedTasks = taskStats
                .FirstOrDefault(t => t.CampaignId == campaign.CampaignId && t.IsDone)?.Count ?? 0;

            result.Add(new CampaignProgressDto
            {
                CampaignId = campaign.CampaignId,
                CampaignName = campaign.Name,
                TotalLeads = cAcqs.Count,
                WonLeads = cAcqs.Count(a => a.PipelineStage?.IsWon == true),
                LostLeads = cAcqs.Count(a => a.PipelineStage?.IsLost == true),
                ActiveTasks = activeTasks,
                CompletedTasks = completedTasks
            });
        }

        return result;
    }

    private async Task<List<MemberPerformanceDto>> BuildMemberPerformanceAsync(long agencyId)
    {
        // Load all agency acquisitions with pipeline stage
        var acquisitions = await _context.LeadAcquisitions
            .Include(a => a.PipelineStage)
            .Where(a => a.AgencyId == agencyId && a.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();

        // Bulk load member names
        var memberIds = acquisitions.Select(a => a.OwnerId).Distinct().ToList();
        var members = await _context.Users
            .Where(u => memberIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName })
            .AsNoTracking()
            .ToListAsync();
        var nameMap = members.ToDictionary(m => m.Id, m => m.FullName ?? "Unknown");

        return acquisitions
            .GroupBy(a => a.OwnerId)
            .Select(g => new MemberPerformanceDto
            {
                UserId = g.Key,
                FullName = nameMap.GetValueOrDefault(g.Key, "Unknown"),
                AcquiredLeads = g.Count(),
                WonLeads = g.Count(a => a.PipelineStage?.IsWon == true)
            })
            .OrderByDescending(m => m.WonLeads)
            .ToList();
    }
}
