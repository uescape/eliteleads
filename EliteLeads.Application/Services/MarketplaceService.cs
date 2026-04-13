using System.Text.Json;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class MarketplaceService : IMarketplaceService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IPlanEnforcementService _enforcement;

    public MarketplaceService(EliteLeadsDbContext context, IPlanEnforcementService enforcement)
    {
        _context = context;
        _enforcement = enforcement;
    }

    public async Task<ApiResponse<PublishLeadResultDto>> PublishLeadAsync(long leadId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Marketplace);

        var lead = await _context.Leads
            .FirstOrDefaultAsync(l => l.LeadId == leadId && l.IsDeleted != true);
        if (lead == null)
            return ApiResponse<PublishLeadResultDto>.Fail("Lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<PublishLeadResultDto>.Fail("User not found.");

        // Ownership check: user owns the lead directly or via agency
        bool isOwner = lead.OwnerId == userId
            || (user.AgencyId.HasValue && lead.AgencyId == user.AgencyId);
        if (!isOwner)
            return ApiResponse<PublishLeadResultDto>.Fail("You do not own this lead.");

        if (lead.IsPublic == true)
            return ApiResponse<PublishLeadResultDto>.Fail("Lead is already published.");

        var config = await _context.MarketplaceConfigs.FindAsync(1L);
        if (config == null || !config.IsMarketplaceEnabled)
            return ApiResponse<PublishLeadResultDto>.Fail("Marketplace is not enabled.");

        // Publish the lead
        lead.IsPublic = true;
        lead.UpdatedAt = DateTime.UtcNow;

        // Award credits
        var creditTx = new LeadCreditTransaction
        {
            AgencyId = user.AgencyId,
            UserId = userId,
            Type = "Earned",
            Credits = config.CreditsEarnedPerPublish,
            Reason = "PublishedLead",
            RelatedLeadId = leadId,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };
        _context.LeadCreditTransactions.Add(creditTx);

        // Apply quota boost (decrement LeadQuotaUsed, clamp to 0)
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(
                u => u.LeadQuotaUsed,
                u => u.LeadQuotaUsed >= config.QuotaBoostPerPublish
                    ? u.LeadQuotaUsed - config.QuotaBoostPerPublish
                    : 0));

        await _context.SaveChangesAsync();

        return ApiResponse<PublishLeadResultDto>.Ok(new PublishLeadResultDto
        {
            LeadId = leadId,
            CreditsEarned = config.CreditsEarnedPerPublish,
            QuotaBoostApplied = config.QuotaBoostPerPublish
        });
    }

    public async Task<ApiResponse<AcquiredLeadResponseDto>> AcquireLeadAsync(long leadId, long userId)
    {
        await _enforcement.CheckLeadQuotaAsync(userId);
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Marketplace);

        var lead = await _context.Leads
            .Include(l => l.Company)
            .FirstOrDefaultAsync(l => l.LeadId == leadId && l.IsDeleted != true);
        if (lead == null)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("User not found.");

        // Prevent duplicate acquisition
        bool alreadyAcquired = await _context.LeadAcquisitions
            .AnyAsync(a => a.LeadId == leadId && a.OwnerId == userId && a.IsDeleted != true);
        if (alreadyAcquired)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("You have already acquired this lead.");

        var config = await _context.MarketplaceConfigs.FindAsync(1L);
        if (config == null || !config.IsMarketplaceEnabled)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Marketplace is not enabled.");

        // Credit check — only deduct if lead is from the public pool
        if (lead.IsPublic == true)
        {
            var balance = await GetCreditBalanceValueAsync(user.AgencyId, userId);
            if (balance < config.CostToAcquireLead)
                return ApiResponse<AcquiredLeadResponseDto>.Fail(
                    $"Insufficient credits. You have {balance} credits but need {config.CostToAcquireLead}.");
        }

        // Create acquired-lead snapshot + credit debit + activity in one atomic transaction
        await using var tx = await _context.Database.BeginTransactionAsync();

        var acquisition = new LeadAcquisition
        {
            LeadId = leadId,
            FirstName = lead.FirstName,
            LastName = lead.LastName,
            Email = lead.Email,
            Phone = lead.Phone,
            Title = lead.Title,
            CompanyId = lead.CompanyId,
            StatusId = 1, // New
            OwnerId = userId,
            AgencyId = user.AgencyId,
            AcquiredAt = DateTime.UtcNow,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.LeadAcquisitions.Add(acquisition);
        await _context.SaveChangesAsync(); // Generates AcquisitionId — still inside transaction

        // Deduct credits if public lead
        if (lead.IsPublic == true)
        {
            _context.LeadCreditTransactions.Add(new LeadCreditTransaction
            {
                AgencyId = user.AgencyId,
                UserId = userId,
                Type = "Spent",
                Credits = -config.CostToAcquireLead,
                Reason = "AcquiredLead",
                RelatedLeadId = leadId,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            });
        }

        // Log acquisition activity
        _context.LeadActivities.Add(new LeadActivity
        {
            AcquiredLeadId = acquisition.AcquisitionId,
            UserId = userId,
            ActivityType = "Acquired",
            NewValue = $"Lead #{leadId}",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        await _enforcement.IncrementQuotaAsync(userId); // ExecuteUpdateAsync on same connection — part of transaction

        await tx.CommitAsync();

        return ApiResponse<AcquiredLeadResponseDto>.Ok(new AcquiredLeadResponseDto
        {
            AcquisitionId = acquisition.AcquisitionId,
            LeadId = acquisition.LeadId,
            FirstName = acquisition.FirstName,
            LastName = acquisition.LastName,
            Email = acquisition.Email,
            Phone = acquisition.Phone,
            Title = acquisition.Title,
            OwnerId = acquisition.OwnerId,
            AgencyId = acquisition.AgencyId,
            AcquiredAt = acquisition.AcquiredAt
        });
    }

    public async Task<ApiResponse<CreditBalanceDto>> GetCreditBalanceAsync(long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<CreditBalanceDto>.Fail("User not found.");

        var balance = await GetCreditBalanceValueAsync(user.AgencyId, userId);

        var recent = await _context.LeadCreditTransactions
            .Where(t => user.AgencyId.HasValue
                ? t.AgencyId == user.AgencyId
                : t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<CreditBalanceDto>.Ok(new CreditBalanceDto
        {
            Balance = balance,
            RecentTransactions = recent.Select(t => new CreditTransactionDto
            {
                TransactionId = t.TransactionId,
                Type = t.Type,
                Credits = t.Credits,
                Reason = t.Reason,
                RelatedLeadId = t.RelatedLeadId,
                CreatedAt = t.CreatedAt
            }).ToList()
        });
    }

    private async Task<long> GetCreditBalanceValueAsync(long? agencyId, long userId)
    {
        return await _context.LeadCreditTransactions
            .Where(t => agencyId.HasValue ? t.AgencyId == agencyId : t.UserId == userId)
            .SumAsync(t => (long?)t.Credits) ?? 0L;
    }

    public async Task<ApiResponse<MarketplaceConfigDto>> GetConfigAsync()
    {
        var config = await _context.MarketplaceConfigs.FindAsync(1L);
        if (config == null)
            return ApiResponse<MarketplaceConfigDto>.Fail("Marketplace config not initialised.");

        return ApiResponse<MarketplaceConfigDto>.Ok(new MarketplaceConfigDto
        {
            ConfigId = config.ConfigId,
            CreditsEarnedPerPublish = config.CreditsEarnedPerPublish,
            QuotaBoostPerPublish = config.QuotaBoostPerPublish,
            CostToAcquireLead = config.CostToAcquireLead,
            MinContributionRatio = config.MinContributionRatio,
            IsMarketplaceEnabled = config.IsMarketplaceEnabled
        });
    }

    public async Task<ApiResponse<MarketplaceConfigDto>> UpdateConfigAsync(UpdateMarketplaceConfigDto dto, long adminUserId)
    {
        var config = await _context.MarketplaceConfigs.FindAsync(1L);
        if (config == null)
            return ApiResponse<MarketplaceConfigDto>.Fail("Marketplace config not initialised.");

        config.CreditsEarnedPerPublish = dto.CreditsEarnedPerPublish;
        config.QuotaBoostPerPublish = dto.QuotaBoostPerPublish;
        config.CostToAcquireLead = dto.CostToAcquireLead;
        config.MinContributionRatio = dto.MinContributionRatio;
        config.IsMarketplaceEnabled = dto.IsMarketplaceEnabled;
        config.UpdatedBy = adminUserId;
        config.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return ApiResponse<MarketplaceConfigDto>.Ok(new MarketplaceConfigDto
        {
            ConfigId = config.ConfigId,
            CreditsEarnedPerPublish = config.CreditsEarnedPerPublish,
            QuotaBoostPerPublish = config.QuotaBoostPerPublish,
            CostToAcquireLead = config.CostToAcquireLead,
            MinContributionRatio = config.MinContributionRatio,
            IsMarketplaceEnabled = config.IsMarketplaceEnabled
        });
    }

    public async Task<ApiResponse<MarketplaceListingsPagedDto>> GetListingsAsync(
        MarketplaceListingsQueryDto query, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Marketplace);

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<MarketplaceListingsPagedDto>.Fail("User not found.");

        var config = await _context.MarketplaceConfigs.FindAsync(1L);
        long costPerLead = config?.CostToAcquireLead ?? 5;

        // Parse advanced filter JSON
        MarketplaceFilterDto? filter = null;
        if (!string.IsNullOrWhiteSpace(query.FiltersJson))
        {
            try
            {
                filter = JsonSerializer.Deserialize<MarketplaceFilterDto>(query.FiltersJson,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch { /* invalid JSON — ignore filter */ }
        }

        // Base query: public leads not deleted
        var q = _context.Leads
            .Include(l => l.Company)
            .Where(l => l.IsPublic == true && l.IsDeleted != true)
            .AsNoTracking();

        // Free-text search across masked name, title, company
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim().ToLower();
            q = q.Where(l =>
                (l.FirstName != null && l.FirstName.ToLower().Contains(s)) ||
                (l.LastName  != null && l.LastName.ToLower().Contains(s)) ||
                (l.Title     != null && l.Title.ToLower().Contains(s)) ||
                (l.Company   != null && l.Company.CompanyName != null && l.Company.CompanyName.ToLower().Contains(s)));
        }

        // Advanced filters
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.FirstName))
                q = q.Where(l => l.FirstName != null && l.FirstName.ToLower().Contains(filter.FirstName.ToLower()));
            if (!string.IsNullOrWhiteSpace(filter.LastName))
                q = q.Where(l => l.LastName != null && l.LastName.ToLower().Contains(filter.LastName.ToLower()));
            if (!string.IsNullOrWhiteSpace(filter.Title))
                q = q.Where(l => l.Title != null && l.Title.ToLower().Contains(filter.Title.ToLower()));
            if (!string.IsNullOrWhiteSpace(filter.Company))
                q = q.Where(l => l.Company != null && l.Company.CompanyName != null
                    && l.Company.CompanyName.ToLower().Contains(filter.Company.ToLower()));
            if (filter.PublishedFrom.HasValue)
                q = q.Where(l => l.UpdatedAt >= filter.PublishedFrom.Value);
            if (filter.PublishedTo.HasValue)
                q = q.Where(l => l.UpdatedAt <= filter.PublishedTo.Value);
        }

        var totalCount = await q.CountAsync();

        var pageSize = Math.Min(query.PageSize, 50);
        var page = Math.Max(query.Page, 1);

        var leads = await q
            .OrderByDescending(l => l.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Determine which leads the caller's agency has already acquired
        var leadIds = leads.Select(l => l.LeadId).ToList();
        var acquiredIds = await _context.LeadAcquisitions
            .Where(a => leadIds.Contains(a.LeadId ?? 0)
                && (user.AgencyId.HasValue ? a.AgencyId == user.AgencyId : a.OwnerId == userId)
                && a.IsDeleted != true)
            .Select(a => a.LeadId)
            .ToHashSetAsync();

        var items = leads.Select(l => new MarketplaceListingDto
        {
            LeadId      = l.LeadId,
            MaskedName  = $"{(l.FirstName?.Length > 0 ? l.FirstName[0] + "." : "?")} {l.LastName}".Trim(),
            Title       = l.Title,
            CompanyName = l.Company?.CompanyName,
            PublishedAt = l.UpdatedAt,
            CostInCredits = costPerLead,
            IsAcquired  = acquiredIds.Contains(l.LeadId)
        }).ToList();

        return ApiResponse<MarketplaceListingsPagedDto>.Ok(new MarketplaceListingsPagedDto
        {
            Items      = items,
            TotalCount = totalCount,
            Page       = page,
            PageSize   = pageSize
        });
    }
}
