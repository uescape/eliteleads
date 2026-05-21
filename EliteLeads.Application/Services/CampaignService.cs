using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class CampaignService : ICampaignService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IPlanEnforcementService _enforcement;
    private readonly INotificationService _notificationService;

    public CampaignService(EliteLeadsDbContext context, IPlanEnforcementService enforcement,
        INotificationService notificationService)
    {
        _context = context;
        _enforcement = enforcement;
        _notificationService = notificationService;
    }

    public async Task<ApiResponse<PagedResultDto<CampaignResponseDto>>> GetCampaignsAsync(
        long userId, int page, int pageSize)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user?.AgencyId == null)
            return ApiResponse<PagedResultDto<CampaignResponseDto>>.Fail("Campaigns require an agency account.");

        var query = _context.Campaigns
            .Where(c => c.AgencyId == user.AgencyId.Value && !c.IsDeleted)
            .AsNoTracking();

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return ApiResponse<PagedResultDto<CampaignResponseDto>>.Ok(new PagedResultDto<CampaignResponseDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<ApiResponse<CampaignResponseDto>> GetByIdAsync(long campaignId, long userId)
    {
        var campaign = await _context.Campaigns
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CampaignId == campaignId && !c.IsDeleted);
        if (campaign == null)
            return ApiResponse<CampaignResponseDto>.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse<CampaignResponseDto>.Fail("Campaign not found.");

        return ApiResponse<CampaignResponseDto>.Ok(MapToDto(campaign));
    }

    public async Task<ApiResponse<CampaignResponseDto>> CreateAsync(CreateCampaignDto dto, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var user = await _context.Users.FindAsync(userId);
        if (user?.AgencyId == null)
            return ApiResponse<CampaignResponseDto>.Fail("Campaigns require an agency account.");

        var campaign = new Campaign
        {
            AgencyId = user.AgencyId.Value,
            Name = dto.Name,
            Description = dto.Description,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = "Draft",
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.Campaigns.Add(campaign);
        await _context.SaveChangesAsync();

        return ApiResponse<CampaignResponseDto>.Ok(MapToDto(campaign));
    }

    public async Task<ApiResponse<CampaignResponseDto>> UpdateAsync(
        long campaignId, UpdateCampaignDto dto, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var campaign = await _context.Campaigns.FindAsync(campaignId);
        if (campaign == null || campaign.IsDeleted)
            return ApiResponse<CampaignResponseDto>.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse<CampaignResponseDto>.Fail("Campaign not found.");

        if (dto.Name != null) campaign.Name = dto.Name;
        if (dto.Description != null) campaign.Description = dto.Description;
        if (dto.StartDate.HasValue) campaign.StartDate = dto.StartDate;
        if (dto.EndDate.HasValue) campaign.EndDate = dto.EndDate;
        if (dto.Status != null) campaign.Status = dto.Status;
        campaign.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ApiResponse<CampaignResponseDto>.Ok(MapToDto(campaign));
    }

    public async Task<ApiResponse> DeleteAsync(long campaignId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var campaign = await _context.Campaigns.FindAsync(campaignId);
        if (campaign == null || campaign.IsDeleted)
            return ApiResponse.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse.Fail("Campaign not found.");

        campaign.IsDeleted = true;
        campaign.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Campaign deleted.");
    }

    public async Task<ApiResponse> AddLeadAsync(long campaignId, long acquisitionId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var campaign = await _context.Campaigns.FindAsync(campaignId);
        if (campaign == null || campaign.IsDeleted)
            return ApiResponse.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse.Fail("Campaign not found.");

        var acquisition = await _context.LeadAcquisitions.FindAsync(acquisitionId);
        if (acquisition == null || acquisition.IsDeleted == true)
            return ApiResponse.Fail("Acquired lead not found.");

        if (acquisition.AgencyId != userAgencyId)
            return ApiResponse.Fail("Acquired lead not found.");

        bool exists = await _context.CampaignLeads
            .AnyAsync(cl => cl.CampaignId == campaignId && cl.AcquiredLeadId == acquisitionId);
        if (exists)
            return ApiResponse.Fail("Lead is already in this campaign.");

        _context.CampaignLeads.Add(new CampaignLead
        {
            CampaignId = campaignId,
            AcquiredLeadId = acquisitionId,
            AddedAt = DateTime.UtcNow,
            AddedBy = userId
        });

        acquisition.CampaignId = campaignId;
        acquisition.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        if (campaign.CreatedBy != userId)
        {
            try
            {
                await _notificationService.CreateAsync(
                    userId:     campaign.CreatedBy,
                    agencyId:   campaign.AgencyId,
                    type:       "CampaignUpdated",
                    title:      "Lead added to your campaign",
                    message:    $"A lead was added to \"{campaign.Name}\"",
                    entityType: "Campaign",
                    entityId:   campaign.CampaignId
                );
            }
            catch { /* notification failure must not fail the business operation */ }
        }

        return ApiResponse.Ok("Lead added to campaign.");
    }

    public async Task<ApiResponse> RemoveLeadAsync(long campaignId, long acquisitionId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var campaign = await _context.Campaigns.FindAsync(campaignId);
        if (campaign == null || campaign.IsDeleted)
            return ApiResponse.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse.Fail("Campaign not found.");

        var cl = await _context.CampaignLeads
            .FirstOrDefaultAsync(x => x.CampaignId == campaignId && x.AcquiredLeadId == acquisitionId);
        if (cl == null)
            return ApiResponse.Fail("Lead not found in this campaign.");

        _context.CampaignLeads.Remove(cl);

        var acquisition = await _context.LeadAcquisitions.FindAsync(acquisitionId);
        if (acquisition != null && acquisition.CampaignId == campaignId)
        {
            acquisition.CampaignId = null;
            acquisition.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Lead removed from campaign.");
    }

    public async Task<ApiResponse<CampaignProgressDto>> GetProgressAsync(long campaignId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Campaigns);

        var campaign = await _context.Campaigns
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CampaignId == campaignId && !c.IsDeleted);
        if (campaign == null)
            return ApiResponse<CampaignProgressDto>.Fail("Campaign not found.");

        var userAgencyId = await GetUserAgencyIdAsync(userId);
        if (campaign.AgencyId != userAgencyId)
            return ApiResponse<CampaignProgressDto>.Fail("Campaign not found.");

        var acquisitionIds = await _context.CampaignLeads
            .Where(cl => cl.CampaignId == campaignId)
            .Select(cl => cl.AcquiredLeadId)
            .ToListAsync();

        var acquiredLeads = await _context.LeadAcquisitions
            .Include(a => a.PipelineStage)
            .Where(a => acquisitionIds.Contains(a.AcquisitionId) && a.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();

        var wonLeads = acquiredLeads.Count(a => a.PipelineStage != null && a.PipelineStage.IsWon);
        var lostLeads = acquiredLeads.Count(a => a.PipelineStage != null && a.PipelineStage.IsLost);

        var activeTasks = await _context.LeadTasks
            .Where(t => acquisitionIds.Contains(t.AcquiredLeadId)
                && !t.IsDeleted
                && t.Status != "Done")
            .CountAsync();

        var completedTasks = await _context.LeadTasks
            .Where(t => acquisitionIds.Contains(t.AcquiredLeadId)
                && !t.IsDeleted
                && t.Status == "Done")
            .CountAsync();

        return ApiResponse<CampaignProgressDto>.Ok(new CampaignProgressDto
        {
            CampaignId = campaignId,
            CampaignName = campaign.Name,
            TotalLeads = acquiredLeads.Count,
            WonLeads = wonLeads,
            LostLeads = lostLeads,
            ActiveTasks = activeTasks,
            CompletedTasks = completedTasks
        });
    }

    private static CampaignResponseDto MapToDto(Campaign c) => new()
    {
        CampaignId = c.CampaignId,
        AgencyId = c.AgencyId,
        Name = c.Name,
        Description = c.Description,
        StartDate = c.StartDate,
        EndDate = c.EndDate,
        Status = c.Status,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt
    };

    private async Task<long?> GetUserAgencyIdAsync(long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        return user?.AgencyId;
    }
}
