using ClosedXML.Excel;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class LeadService : ILeadService
{
    private readonly EliteLeadsDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IPlanEnforcementService _planEnforcement;

    public LeadService(EliteLeadsDbContext context, INotificationService notificationService, IPlanEnforcementService planEnforcement)
    {
        _context = context;
        _notificationService = notificationService;
        _planEnforcement = planEnforcement;
    }

    /// <summary>
    /// Single source of truth for the caller-scoping rule shared by every lead read/write path:
    /// agency callers may only touch leads in their own agency; solo (no-agency) callers may
    /// only touch their own unassigned-agency leads. Keep this in sync with
    /// <see cref="CallerScopedLeads"/> — they must never drift from each other.
    /// </summary>
    private static bool CallerCanAccess(Lead lead, long callerUserId, long? callerAgencyId)
    {
        if (callerAgencyId.HasValue)
            return lead.AgencyId == callerAgencyId.Value;
        return lead.AgencyId == null && lead.OwnerId == callerUserId;
    }

    /// <summary>
    /// Queryable form of <see cref="CallerCanAccess"/> for use in EF Core queries
    /// (SearchLeadsAsync and the bulk ExecuteUpdateAsync paths).
    /// </summary>
    private static IQueryable<Lead> CallerScopedLeads(IQueryable<Lead> query, long callerUserId, long? callerAgencyId)
    {
        return callerAgencyId.HasValue
            ? query.Where(l => l.AgencyId == callerAgencyId.Value)
            : query.Where(l => l.AgencyId == null && l.OwnerId == callerUserId);
    }

    public async Task<ApiResponse<PagedResultDto<LeadResponseDto>>> SearchLeadsAsync(LeadSearchDto search, long callerUserId)
    {
        var query = _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .Where(l => l.IsDeleted != true)
            .AsNoTracking();

        // Agency scope — always applied when set (server injects from JWT).
        // A caller with no agency (solo user) is hard-scoped to only their own leads.
        query = CallerScopedLeads(query, callerUserId, search.AgencyId);

        // Filters
        if (!string.IsNullOrWhiteSpace(search.Search))
        {
            var term = search.Search.ToLower();
            query = query.Where(l =>
                (l.FirstName != null && l.FirstName.ToLower().Contains(term)) ||
                (l.LastName != null && l.LastName.ToLower().Contains(term)) ||
                (l.Email != null && l.Email.ToLower().Contains(term)) ||
                (l.Phone != null && l.Phone.Contains(term)) ||
                (l.Company != null && l.Company.CompanyName.ToLower().Contains(term)));
        }

        if (search.StatusId.HasValue)
            query = query.Where(l => l.StatusId == search.StatusId.Value);

        if (search.OwnerId.HasValue)
            query = query.Where(l => l.OwnerId == search.OwnerId.Value);

        if (search.SourceId.HasValue)
            query = query.Where(l => l.SourceId == search.SourceId.Value);

        if (search.CompanyId.HasValue)
            query = query.Where(l => l.CompanyId == search.CompanyId.Value);

        if (search.IsPublic.HasValue)
            query = query.Where(l => l.IsPublic == search.IsPublic.Value);

        if (!string.IsNullOrWhiteSpace(search.LeadRating))
            query = query.Where(l => l.LeadRating == search.LeadRating);

        if (!string.IsNullOrWhiteSpace(search.Country))
            query = query.Where(l => EF.Functions.Like(l.Country!, $"%{search.Country}%"));

        if (!string.IsNullOrWhiteSpace(search.Industry))
            query = query.Where(l => EF.Functions.Like(l.Industry!, $"%{search.Industry}%"));

        if (search.MinScore.HasValue)
            query = query.Where(l => l.LeadScore >= search.MinScore.Value);

        if (search.MaxScore.HasValue)
            query = query.Where(l => l.LeadScore <= search.MaxScore.Value);

        if (search.DoNotCall.HasValue)
            query = query.Where(l => l.DoNotCall == search.DoNotCall.Value);

        if (search.DoNotEmail.HasValue)
            query = query.Where(l => l.DoNotEmail == search.DoNotEmail.Value);

        if (search.UnassignedOnly == true)
            query = query.Where(l => l.OwnerId == null);

        // Sort
        query = search.SortBy?.ToLower() switch
        {
            "firstname" => search.SortDesc ? query.OrderByDescending(l => l.FirstName) : query.OrderBy(l => l.FirstName),
            "lastname" => search.SortDesc ? query.OrderByDescending(l => l.LastName) : query.OrderBy(l => l.LastName),
            "email" => search.SortDesc ? query.OrderByDescending(l => l.Email) : query.OrderBy(l => l.Email),
            "status" => search.SortDesc ? query.OrderByDescending(l => l.Status.DisplayText) : query.OrderBy(l => l.Status.DisplayText),
            "company" => search.SortDesc ? query.OrderByDescending(l => l.Company!.CompanyName) : query.OrderBy(l => l.Company!.CompanyName),
            _ => search.SortDesc ? query.OrderByDescending(l => l.CreatedAt) : query.OrderBy(l => l.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .Select(l => MapToDto(l))
            .ToListAsync();

        var result = new PagedResultDto<LeadResponseDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = search.Page,
            PageSize = search.PageSize
        };

        return ApiResponse<PagedResultDto<LeadResponseDto>>.Ok(result);
    }

    public async Task<ApiResponse<LeadResponseDto>> GetByIdAsync(long id, long callerUserId, long? callerAgencyId)
    {
        var lead = await _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.LeadId == id && l.IsDeleted != true);

        if (lead == null || !CallerCanAccess(lead, callerUserId, callerAgencyId))
            return ApiResponse<LeadResponseDto>.Fail("Lead not found.");

        return ApiResponse<LeadResponseDto>.Ok(MapToDto(lead));
    }

    public async Task<ApiResponse<LeadResponseDto>> CreateAsync(CreateLeadDto dto, long currentUserId)
    {
        await _planEnforcement.CheckLeadQuotaAsync(currentUserId);

        var creator = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);

        var lead = new Lead
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Phone = dto.Phone,
            Title = dto.Title,
            CompanyId = dto.CompanyId,
            StatusId = 1, // New
            SourceId = dto.SourceId,
            OwnerId = currentUserId,
            AgencyId = creator?.AgencyId,
            Notes = dto.Notes,
            IsPublic = dto.IsPublic,
            CreatedBy = currentUserId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false,
            MobilePhone = dto.MobilePhone,
            LinkedInUrl = dto.LinkedInUrl,
            TwitterHandle = dto.TwitterHandle,
            Website = dto.Website,
            AddressLine1 = dto.AddressLine1,
            City = dto.City,
            State = dto.State,
            PostalCode = dto.PostalCode,
            Country = dto.Country,
            Timezone = dto.Timezone,
            Department = dto.Department,
            CompanyName = dto.CompanyName,
            Industry = dto.Industry,
            LeadRating = dto.LeadRating,
            LeadScore = dto.LeadScore,
            Budget = dto.Budget,
            Currency = dto.Currency,
            DoNotCall = dto.DoNotCall,
            DoNotEmail = dto.DoNotEmail,
            UTMSource = dto.UTMSource,
            UTMMedium = dto.UTMMedium,
            UTMCampaign = dto.UTMCampaign,
            ReferredBy = dto.ReferredBy,
            LastContactedAt = dto.LastContactedAt,
        };

        _context.Leads.Add(lead);
        await _context.SaveChangesAsync();

        await _planEnforcement.IncrementQuotaAsync(currentUserId);

        // The creator is always the owner of the lead they just created, so this internal
        // lookup trivially satisfies CallerCanAccess regardless of agency membership.
        return await GetByIdAsync(lead.LeadId, currentUserId, creator?.AgencyId);
    }

    public async Task<ApiResponse<LeadResponseDto>> UpdateAsync(long id, UpdateLeadDto dto, long currentUserId, long? callerAgencyId)
    {
        // Tracked (no AsNoTracking) with the same Include()s MapToDto needs, so the response DTO
        // can be built directly from this entity after SaveChangesAsync below — re-fetching via
        // GetByIdAsync's scope check would wrongly fail a successful owner-reassignment write
        // (the lead's OwnerId may no longer satisfy CallerCanAccess for a solo caller who just
        // gave the lead away).
        var lead = await _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .FirstOrDefaultAsync(l => l.LeadId == id);
        if (lead == null || lead.IsDeleted == true || !CallerCanAccess(lead, currentUserId, callerAgencyId))
            return ApiResponse<LeadResponseDto>.Fail("Lead not found.");

        if (dto.FirstName != null) lead.FirstName = dto.FirstName;
        if (dto.LastName != null) lead.LastName = dto.LastName;
        if (dto.Email != null) lead.Email = dto.Email;
        if (dto.Phone != null) lead.Phone = dto.Phone;
        if (dto.Title != null) lead.Title = dto.Title;
        if (dto.CompanyId.HasValue) lead.CompanyId = dto.CompanyId;
        if (dto.StatusId.HasValue) lead.StatusId = dto.StatusId.Value;
        if (dto.SourceId.HasValue) lead.SourceId = dto.SourceId;
        if (dto.OwnerId.HasValue) lead.OwnerId = dto.OwnerId.Value;
        if (dto.Notes != null) lead.Notes = dto.Notes;
        if (dto.IsPublic.HasValue) lead.IsPublic = dto.IsPublic;
        if (dto.MobilePhone != null) lead.MobilePhone = dto.MobilePhone;
        if (dto.LinkedInUrl != null) lead.LinkedInUrl = dto.LinkedInUrl;
        if (dto.TwitterHandle != null) lead.TwitterHandle = dto.TwitterHandle;
        if (dto.Website != null) lead.Website = dto.Website;
        if (dto.AddressLine1 != null) lead.AddressLine1 = dto.AddressLine1;
        if (dto.City != null) lead.City = dto.City;
        if (dto.State != null) lead.State = dto.State;
        if (dto.PostalCode != null) lead.PostalCode = dto.PostalCode;
        if (dto.Country != null) lead.Country = dto.Country;
        if (dto.Timezone != null) lead.Timezone = dto.Timezone;
        if (dto.Department != null) lead.Department = dto.Department;
        if (dto.CompanyName != null) lead.CompanyName = dto.CompanyName;
        if (dto.Industry != null) lead.Industry = dto.Industry;
        if (dto.LeadRating != null) lead.LeadRating = dto.LeadRating;
        if (dto.LeadScore.HasValue) lead.LeadScore = dto.LeadScore;
        if (dto.Budget.HasValue) lead.Budget = dto.Budget;
        if (dto.Currency != null) lead.Currency = dto.Currency;
        if (dto.DoNotCall.HasValue) lead.DoNotCall = dto.DoNotCall.Value;
        if (dto.DoNotEmail.HasValue) lead.DoNotEmail = dto.DoNotEmail.Value;
        if (dto.UTMSource != null) lead.UTMSource = dto.UTMSource;
        if (dto.UTMMedium != null) lead.UTMMedium = dto.UTMMedium;
        if (dto.UTMCampaign != null) lead.UTMCampaign = dto.UTMCampaign;
        if (dto.ReferredBy != null) lead.ReferredBy = dto.ReferredBy;
        if (dto.LastContactedAt.HasValue) lead.LastContactedAt = dto.LastContactedAt;

        lead.ModifiedBy = currentUserId;
        lead.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // If a foreign key changed, the already-loaded navigation still points at the old related
        // entity (or null) — EF only fixes up navigations automatically when the new target is
        // already tracked in this context, which it isn't here. Reload just the ones that changed
        // so MapToDto reflects the new Company/Status/Source/Owner, not stale ones.
        if (dto.CompanyId.HasValue) await _context.Entry(lead).Reference(l => l.Company).LoadAsync();
        if (dto.StatusId.HasValue) await _context.Entry(lead).Reference(l => l.Status).LoadAsync();
        if (dto.SourceId.HasValue) await _context.Entry(lead).Reference(l => l.Source).LoadAsync();
        if (dto.OwnerId.HasValue) await _context.Entry(lead).Reference(l => l.Owner).LoadAsync();

        return ApiResponse<LeadResponseDto>.Ok(MapToDto(lead));
    }

    public async Task<ApiResponse> DeleteAsync(long id, long callerUserId, long? callerAgencyId)
    {
        var lead = await _context.Leads.FindAsync(id);
        if (lead == null || !CallerCanAccess(lead, callerUserId, callerAgencyId))
            return ApiResponse.Fail("Lead not found.");

        lead.IsDeleted = true;
        lead.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse.Ok("Lead deleted successfully.");
    }

    public async Task<ApiResponse> AssignOwnerAsync(long leadId, long ownerId, long currentUserId, long? callerAgencyId)
    {
        var lead = await _context.Leads.FindAsync(leadId);
        if (lead == null || lead.IsDeleted == true || !CallerCanAccess(lead, currentUserId, callerAgencyId))
            return ApiResponse.Fail("Lead not found.");

        lead.OwnerId = ownerId;
        lead.ModifiedBy = currentUserId;
        lead.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        try
        {
            await _notificationService.CreateAsync(
                userId:     ownerId,
                agencyId:   lead.AgencyId ?? 0,
                type:       "LeadAssigned",
                title:      "A lead has been assigned to you",
                message:    $"{lead.FirstName} {lead.LastName} is now in your queue",
                entityType: "Lead",
                entityId:   leadId);
        }
        catch { }

        return ApiResponse.Ok("Lead assigned successfully.");
    }

    public async Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId, long? callerAgencyId)
    {
        if (dto.LeadIds == null || dto.LeadIds.Count == 0)
            return ApiResponse<int>.Fail("No leads specified.");

        // OwnerId existence is expected to be validated by the caller (controller) before reaching this method

        // Bulk update via ExecuteUpdateAsync — no entity materialisation
        var count = await CallerScopedLeads(
                _context.Leads.Where(l => dto.LeadIds.Contains(l.LeadId) && l.IsDeleted != true),
                requestingUserId, callerAgencyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.OwnerId, dto.OwnerId)
                .SetProperty(l => l.ModifiedBy, requestingUserId)
                .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

        if (count == 0)
            return ApiResponse<int>.Fail("No matching leads found.");

        // Fire notifications (non-fatal) — scoped the same way so we only notify about leads
        // that were actually updated above, not out-of-scope IDs that were silently excluded.
        var leads = await CallerScopedLeads(
                _context.Leads.Where(l => dto.LeadIds.Contains(l.LeadId) && l.IsDeleted != true),
                requestingUserId, callerAgencyId)
            .Select(l => new { l.LeadId, l.FirstName, l.LastName, l.AgencyId })
            .AsNoTracking()
            .ToListAsync();

        foreach (var lead in leads)
        {
            try
            {
                await _notificationService.CreateAsync(
                    userId:     dto.OwnerId,
                    agencyId:   lead.AgencyId ?? 0,
                    type:       "LeadAssigned",
                    title:      "A lead has been assigned to you",
                    message:    $"{lead.FirstName} {lead.LastName} is now in your queue",
                    entityType: "Lead",
                    entityId:   lead.LeadId);
            }
            catch { }
        }

        return ApiResponse<int>.Ok(count, $"{count} lead(s) assigned successfully.");
    }

    public async Task<ApiResponse<int>> BulkDeleteAsync(BulkDeleteDto dto, long callerUserId, long? callerAgencyId)
    {
        if (dto.LeadIds == null || dto.LeadIds.Count == 0)
            return ApiResponse<int>.Fail("No leads specified.");

        var count = await CallerScopedLeads(
                _context.Leads.Where(l => dto.LeadIds.Contains(l.LeadId) && l.IsDeleted != true),
                callerUserId, callerAgencyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.IsDeleted, true)
                .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

        if (count == 0)
            return ApiResponse<int>.Fail("No matching leads found.");

        return ApiResponse<int>.Ok(count, $"{count} lead(s) deleted.");
    }

    public async Task<ApiResponse<int>> BulkStatusChangeAsync(BulkStatusChangeDto dto, long requestingUserId, long? callerAgencyId)
    {
        if (dto.LeadIds == null || dto.LeadIds.Count == 0)
            return ApiResponse<int>.Fail("No leads specified.");

        var statusExists = await _context.Lookups.AnyAsync(l => l.Id == dto.StatusId);
        if (!statusExists)
            return ApiResponse<int>.Fail("Invalid status.");

        var count = await CallerScopedLeads(
                _context.Leads.Where(l => dto.LeadIds.Contains(l.LeadId) && l.IsDeleted != true),
                requestingUserId, callerAgencyId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.StatusId, dto.StatusId)
                .SetProperty(l => l.ModifiedBy, requestingUserId)
                .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));

        if (count == 0)
            return ApiResponse<int>.Fail("No matching leads found.");

        return ApiResponse<int>.Ok(count, $"{count} lead(s) updated.");
    }

    public async Task<byte[]> GenerateImportTemplate()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Lead_Import_Template");

        string[] headers = {
            "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
            "Department", "Company Name", "Industry", "Website",
            "City", "State", "Postal Code", "Country",
            "LinkedIn URL", "Lead Rating", "Lead Score", "Budget",
            "Do Not Call", "Do Not Email",
            "UTM Source", "UTM Medium", "UTM Campaign", "Referred By",
            "Annual Revenue"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = worksheet.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = (i < 6) ? XLColor.AliceBlue : XLColor.Bisque;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        worksheet.Columns().AdjustToContents();

        await using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId)
    {
        // Resolve agencyId server-side from the user record when not explicitly provided
        if (!agencyId.HasValue)
        {
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == currentUserId);
            agencyId = user?.AgencyId;
        }

        var result = new ImportResultDto();
        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1);
        if (rows == null) return result;

        foreach (var row in rows)
        {
            try
            {
                string companyName = row.Cell(8).GetValue<string>();
                if (string.IsNullOrWhiteSpace(companyName)) continue;

                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyName == companyName && c.IsDeleted != true);

                if (company == null)
                {
                    company = new Company
                    {
                        CompanyName = companyName,
                        Industry = row.Cell(9).GetValue<string>(),
                        Website = row.Cell(10).GetValue<string>(),
                        City = row.Cell(11).GetValue<string>(),
                        AnnualRevenue = row.Cell(25).GetValue<decimal?>(),
                        CreatedBy = currentUserId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Companies.Add(company);
                    await _context.SaveChangesAsync();
                }

                var lead = new Lead
                {
                    FirstName = row.Cell(1).GetValue<string>(),
                    LastName = row.Cell(2).GetValue<string>(),
                    Email = row.Cell(3).GetValue<string>(),
                    Phone = row.Cell(4).GetValue<string>(),
                    MobilePhone = row.Cell(5).GetValue<string>(),
                    Title = row.Cell(6).GetValue<string>(),
                    Department = row.Cell(7).GetValue<string>(),
                    CompanyName = companyName,
                    Industry = row.Cell(9).GetValue<string>(),
                    Website = row.Cell(10).GetValue<string>(),
                    City = row.Cell(11).GetValue<string>(),
                    State = row.Cell(12).GetValue<string>(),
                    PostalCode = row.Cell(13).GetValue<string>(),
                    Country = row.Cell(14).GetValue<string>(),
                    LinkedInUrl = row.Cell(15).GetValue<string>(),
                    LeadRating = row.Cell(16).GetValue<string>(),
                    LeadScore = row.Cell(17).GetValue<int?>(),
                    Budget = row.Cell(18).GetValue<decimal?>(),
                    DoNotCall = (row.Cell(19).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    DoNotEmail = (row.Cell(20).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    UTMSource = row.Cell(21).GetValue<string>(),
                    UTMMedium = row.Cell(22).GetValue<string>(),
                    UTMCampaign = row.Cell(23).GetValue<string>(),
                    ReferredBy = row.Cell(24).GetValue<string>(),
                    CompanyId = company.CompanyId,
                    StatusId = 1,
                    OwnerId = null,
                    AgencyId = agencyId,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow,
                    IsPublic = false
                };
                _context.Leads.Add(lead);

                var acquisition = new LeadAcquisition
                {
                    LeadId = lead.LeadId,
                    FirstName = lead.FirstName,
                    LastName = lead.LastName,
                    Email = lead.Email,
                    CompanyId = lead.CompanyId,
                    Phone = lead.Phone,
                    Title = lead.Title,
                    StatusId = 1,
                    OwnerId = currentUserId,
                    AgencyId = agencyId,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                _context.LeadAcquisitions.Add(acquisition);

                result.Succeeded++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Row {row.RowNumber()}: {ex.Message}");
            }
        }

        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<ImportResultDto> ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId)
    {
        var result = new ImportResultDto();
        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1);
        if (rows == null) return result;

        foreach (var row in rows)
        {
            try
            {
                string companyName = row.Cell(8).GetValue<string>();
                if (string.IsNullOrWhiteSpace(companyName)) continue;

                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyName == companyName && c.IsDeleted != true);

                if (company == null)
                {
                    company = new Company
                    {
                        CompanyName = companyName,
                        Industry = row.Cell(9).GetValue<string>(),
                        Website = row.Cell(10).GetValue<string>(),
                        City = row.Cell(11).GetValue<string>(),
                        AnnualRevenue = row.Cell(25).GetValue<decimal?>(),
                        CreatedBy = superAdminUserId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Companies.Add(company);
                    await _context.SaveChangesAsync();
                }

                var lead = new Lead
                {
                    FirstName = row.Cell(1).GetValue<string>(),
                    LastName = row.Cell(2).GetValue<string>(),
                    Email = row.Cell(3).GetValue<string>(),
                    Phone = row.Cell(4).GetValue<string>(),
                    MobilePhone = row.Cell(5).GetValue<string>(),
                    Title = row.Cell(6).GetValue<string>(),
                    Department = row.Cell(7).GetValue<string>(),
                    CompanyName = companyName,
                    Industry = row.Cell(9).GetValue<string>(),
                    Website = row.Cell(10).GetValue<string>(),
                    City = row.Cell(11).GetValue<string>(),
                    State = row.Cell(12).GetValue<string>(),
                    PostalCode = row.Cell(13).GetValue<string>(),
                    Country = row.Cell(14).GetValue<string>(),
                    LinkedInUrl = row.Cell(15).GetValue<string>(),
                    LeadRating = row.Cell(16).GetValue<string>(),
                    LeadScore = row.Cell(17).GetValue<int?>(),
                    Budget = row.Cell(18).GetValue<decimal?>(),
                    DoNotCall = (row.Cell(19).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    DoNotEmail = (row.Cell(20).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    UTMSource = row.Cell(21).GetValue<string>(),
                    UTMMedium = row.Cell(22).GetValue<string>(),
                    UTMCampaign = row.Cell(23).GetValue<string>(),
                    ReferredBy = row.Cell(24).GetValue<string>(),
                    CompanyId = company.CompanyId,
                    StatusId = 1,
                    OwnerId = null,
                    AgencyId = null,
                    CreatedBy = superAdminUserId,
                    CreatedAt = DateTime.UtcNow,
                    IsPublic = true
                };
                _context.Leads.Add(lead);

                result.Succeeded++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Row {row.RowNumber()}: {ex.Message}");
            }
        }

        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<byte[]> ExportLeadsToExcelAsync(LeadSearchDto search, long callerUserId)
    {
        var query = _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .Where(l => l.IsDeleted != true)
            .AsNoTracking();

        // Agency scope — same rule as SearchLeadsAsync: a caller with no agency (solo user) is
        // hard-scoped to only their own leads, never every agency's leads.
        query = CallerScopedLeads(query, callerUserId, search.AgencyId);

        if (!string.IsNullOrWhiteSpace(search.Search))
        {
            var term = search.Search.ToLower();
            query = query.Where(l =>
                (l.FirstName != null && l.FirstName.ToLower().Contains(term)) ||
                (l.LastName != null && l.LastName.ToLower().Contains(term)) ||
                (l.Email != null && l.Email.ToLower().Contains(term)));
        }

        if (search.StatusId.HasValue)
            query = query.Where(l => l.StatusId == search.StatusId.Value);

        if (search.OwnerId.HasValue)
            query = query.Where(l => l.OwnerId == search.OwnerId.Value);

        if (search.SourceId.HasValue)
            query = query.Where(l => l.SourceId == search.SourceId.Value);

        if (search.UnassignedOnly == true)
            query = query.Where(l => l.OwnerId == null);

        var leads = await query.OrderBy(l => l.LastName).ThenBy(l => l.FirstName).ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Leads");

        string[] headers = {
            "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
            "Department", "Company", "Industry", "City", "State", "Country",
            "Lead Rating", "Lead Score", "Budget", "Currency",
            "Do Not Call", "Do Not Email",
            "Status", "Source", "Owner", "Created"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.AliceBlue;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        for (int r = 0; r < leads.Count; r++)
        {
            var l = leads[r];
            ws.Cell(r + 2, 1).Value = l.FirstName;
            ws.Cell(r + 2, 2).Value = l.LastName;
            ws.Cell(r + 2, 3).Value = l.Email;
            ws.Cell(r + 2, 4).Value = l.Phone;
            ws.Cell(r + 2, 5).Value = l.MobilePhone;
            ws.Cell(r + 2, 6).Value = l.Title;
            ws.Cell(r + 2, 7).Value = l.Department;
            ws.Cell(r + 2, 8).Value = l.Company?.CompanyName ?? l.CompanyName;
            ws.Cell(r + 2, 9).Value = l.Industry;
            ws.Cell(r + 2, 10).Value = l.City;
            ws.Cell(r + 2, 11).Value = l.State;
            ws.Cell(r + 2, 12).Value = l.Country;
            ws.Cell(r + 2, 13).Value = l.LeadRating;
            ws.Cell(r + 2, 14).Value = l.LeadScore;
            ws.Cell(r + 2, 15).Value = l.Budget;
            ws.Cell(r + 2, 16).Value = l.Currency;
            ws.Cell(r + 2, 17).Value = l.DoNotCall ? "yes" : "no";
            ws.Cell(r + 2, 18).Value = l.DoNotEmail ? "yes" : "no";
            ws.Cell(r + 2, 19).Value = l.Status?.DisplayText;
            ws.Cell(r + 2, 20).Value = l.Source?.DisplayText;
            ws.Cell(r + 2, 21).Value = l.Owner?.FullName;
            ws.Cell(r + 2, 22).Value = l.CreatedAt?.ToString("yyyy-MM-dd");
        }

        ws.Columns().AdjustToContents();

        await using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<ApiResponse<bool>> UpdateNotesAsync(long leadId, string? notes, long currentUserId, long? callerAgencyId)
    {
        var lead = await _context.Leads.FindAsync(leadId);
        if (lead == null || lead.IsDeleted == true || !CallerCanAccess(lead, currentUserId, callerAgencyId))
            return ApiResponse<bool>.Fail("Lead not found.");

        lead.Notes = notes;
        lead.ModifiedBy = currentUserId;
        lead.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse<bool>.Ok(true, "Notes updated.");
    }

    private static LeadResponseDto MapToDto(Lead l)
    {
        return new LeadResponseDto
        {
            LeadId = l.LeadId,
            FirstName = l.FirstName,
            LastName = l.LastName,
            Email = l.Email,
            Phone = l.Phone,
            Title = l.Title,
            Notes = l.Notes,
            IsPublic = l.IsPublic,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.CompanyName ?? l.CompanyName,
            StatusId = l.StatusId,
            StatusName = l.Status?.DisplayText,
            SourceId = l.SourceId,
            SourceName = l.Source?.DisplayText,
            OwnerId = l.OwnerId,
            OwnerName = l.Owner?.FullName,
            MobilePhone = l.MobilePhone,
            LinkedInUrl = l.LinkedInUrl,
            TwitterHandle = l.TwitterHandle,
            Website = l.Website,
            AddressLine1 = l.AddressLine1,
            City = l.City,
            State = l.State,
            PostalCode = l.PostalCode,
            Country = l.Country,
            Timezone = l.Timezone,
            Department = l.Department,
            Industry = l.Industry,
            LeadRating = l.LeadRating,
            LeadScore = l.LeadScore,
            Budget = l.Budget,
            Currency = l.Currency,
            DoNotCall = l.DoNotCall,
            DoNotEmail = l.DoNotEmail,
            UTMSource = l.UTMSource,
            UTMMedium = l.UTMMedium,
            UTMCampaign = l.UTMCampaign,
            ReferredBy = l.ReferredBy,
            LastContactedAt = l.LastContactedAt,
            CreatedAt = l.CreatedAt,
            UpdatedAt = l.UpdatedAt
        };
    }
}

