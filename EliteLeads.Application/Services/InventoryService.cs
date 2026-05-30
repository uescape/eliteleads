using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly EliteLeadsDbContext _context;

    public InventoryService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<InventoryLogsPagedDto>.Fail("User not found.");

        var agencyId = user.AgencyId;
        var normalizedType = type?.Trim().ToLower();

        pageSize = Math.Min(pageSize, 50);
        page = Math.Max(page, 1);
        var s = search?.Trim().ToLower();

        // ── 1. Acquired entries ──────────────────────────────────────────────
        var acquiredEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "acquired")
        {
            var acqQuery = _context.LeadAcquisitions
                .Include(a => a.Owner)
                .Include(a => a.Company)
                .Where(a => a.IsDeleted != true && a.AcquiredAt != null
                    && (agencyId.HasValue ? a.AgencyId == agencyId : a.OwnerId == userId))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                acqQuery = acqQuery.Where(a =>
                    (a.FirstName != null && a.FirstName.ToLower().Contains(s)) ||
                    (a.LastName  != null && a.LastName.ToLower().Contains(s)));

            acquiredEntries = await acqQuery
                .Select(a => new InventoryLogEntryDto
                {
                    EntryId          = "acq-" + a.AcquisitionId,
                    Type             = "Acquired",
                    LeadName         = (a.FirstName != null && a.FirstName.Length > 0
                                           ? a.FirstName.Substring(0, 1) + ". " : "? ")
                                       + a.LastName,
                    Title            = null,
                    CompanyName      = a.Company != null ? a.Company.CompanyName : null,
                    FileName         = null,
                    TotalRecords     = null,
                    SuccessfulRecords= null,
                    FailedRecords    = null,
                    PerformedByName  = a.Owner.UserName ?? "Unknown",
                    OccurredAt       = a.AcquiredAt!.Value,
                    CreditsSpent     = null
                })
                .ToListAsync();
        }

        // ── 2. Imported entries ──────────────────────────────────────────────
        var importedEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "imported")
        {
            var agencyUserIds = agencyId.HasValue
                ? await _context.Users
                    .Where(u => u.AgencyId == agencyId)
                    .Select(u => u.Id)
                    .ToListAsync()
                : new List<long> { userId };

            var impQuery = _context.ImportLogs
                .Include(i => i.User)
                .Where(i => agencyUserIds.Contains(i.UserId))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                impQuery = impQuery.Where(i => i.FileName != null && i.FileName.ToLower().Contains(s));

            importedEntries = await impQuery
                .Select(i => new InventoryLogEntryDto
                {
                    EntryId           = "imp-" + i.ImportId,
                    Type              = "Imported",
                    LeadName          = null,
                    Title             = null,
                    CompanyName       = null,
                    FileName          = i.FileName,
                    TotalRecords      = i.TotalRecords,
                    SuccessfulRecords = i.SuccessfulRecords,
                    FailedRecords     = i.FailedRecords,
                    PerformedByName   = i.User.UserName ?? "Unknown",
                    OccurredAt        = i.ImportTime ?? DateTime.UtcNow,
                    CreditsSpent      = null
                })
                .ToListAsync();
        }

        // ── 3. Manually added entries ─────────────────────────────────────────
        var addedEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "added")
        {
            // Leads that belong to this agency, are not public, and have no acquisition record
            var acquiredLeadIds = await _context.LeadAcquisitions
                .Where(a => agencyId.HasValue ? a.AgencyId == agencyId : a.OwnerId == userId)
                .Select(a => a.LeadId)
                .ToListAsync();

            var addQuery = _context.Leads
                .Include(l => l.Company)
                .Include(l => l.CreatedByNavigation)
                .Where(l => l.IsDeleted != true
                    && (l.IsPublic == null || l.IsPublic == false)
                    && (agencyId.HasValue ? l.AgencyId == agencyId : l.OwnerId == userId)
                    && !acquiredLeadIds.Contains(l.LeadId))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                addQuery = addQuery.Where(l =>
                    (l.FirstName != null && l.FirstName.ToLower().Contains(s)) ||
                    (l.LastName  != null && l.LastName.ToLower().Contains(s)));

            addedEntries = await addQuery
                .Select(l => new InventoryLogEntryDto
                {
                    EntryId          = "add-" + l.LeadId,
                    Type             = "Added",
                    LeadName         = (l.FirstName != null && l.FirstName.Length > 0
                                           ? l.FirstName.Substring(0, 1) + ". " : "? ")
                                       + l.LastName,
                    Title            = l.Title,
                    CompanyName      = l.Company != null ? l.Company.CompanyName : null,
                    FileName         = null,
                    TotalRecords     = null,
                    SuccessfulRecords= null,
                    FailedRecords    = null,
                    PerformedByName  = l.CreatedByNavigation != null
                                           ? l.CreatedByNavigation.UserName ?? "Unknown"
                                           : "Unknown",
                    OccurredAt       = l.CreatedAt ?? DateTime.UtcNow,
                    CreditsSpent     = null
                })
                .ToListAsync();
        }

        // ── Merge, sort, paginate ────────────────────────────────────────────
        var all = acquiredEntries
            .Concat(importedEntries)
            .Concat(addedEntries)
            .OrderByDescending(e => e.OccurredAt)
            .ToList();

        var totalCount = all.Count;
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return ApiResponse<InventoryLogsPagedDto>.Ok(new InventoryLogsPagedDto
        {
            Items      = items,
            TotalCount = totalCount,
            Page       = page,
            PageSize   = pageSize
        });
    }

    public async Task<ApiResponse<LeadMapDataDto>> GetMapDataAsync(long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<LeadMapDataDto>.Fail("User not found.");

        var query = _context.Leads.AsNoTracking()
            .Where(l => l.IsDeleted != true
                && (user.AgencyId.HasValue ? l.AgencyId == user.AgencyId : l.OwnerId == userId));

        var totalLeads = await query.CountAsync();

        var byCountry = await query
            .Where(l => l.Country != null && l.Country != string.Empty)
            .GroupBy(l => l.Country!)
            .Select(g => new LeadMapCountryDto { Country = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        var leadsWithLocation = byCountry.Sum(c => c.Count);

        return ApiResponse<LeadMapDataDto>.Ok(new LeadMapDataDto
        {
            TotalLeads = totalLeads,
            LeadsWithLocation = leadsWithLocation,
            ByCountry = byCountry
        });
    }
}
