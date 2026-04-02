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

    public LeadService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<PagedResultDto<LeadResponseDto>>> SearchLeadsAsync(LeadSearchDto search)
    {
        var query = _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .Where(l => l.IsDeleted != true)
            .AsNoTracking();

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

        if (search.CompanyId.HasValue)
            query = query.Where(l => l.CompanyId == search.CompanyId.Value);

        if (search.IsPublic.HasValue)
            query = query.Where(l => l.IsPublic == search.IsPublic.Value);

        // Sort
        query = search.SortBy?.ToLower() switch
        {
            "firstname" => search.SortDesc ? query.OrderByDescending(l => l.FirstName) : query.OrderBy(l => l.FirstName),
            "lastname" => search.SortDesc ? query.OrderByDescending(l => l.LastName) : query.OrderBy(l => l.LastName),
            "email" => search.SortDesc ? query.OrderByDescending(l => l.Email) : query.OrderBy(l => l.Email),
            "status" => search.SortDesc ? query.OrderByDescending(l => l.Status.StatusName) : query.OrderBy(l => l.Status.StatusName),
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

    public async Task<ApiResponse<LeadResponseDto>> GetByIdAsync(long id)
    {
        var lead = await _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.LeadId == id && l.IsDeleted != true);

        if (lead == null)
            return ApiResponse<LeadResponseDto>.Fail("Lead not found.");

        return ApiResponse<LeadResponseDto>.Ok(MapToDto(lead));
    }

    public async Task<ApiResponse<LeadResponseDto>> CreateAsync(CreateLeadDto dto, long currentUserId)
    {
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
            Notes = dto.Notes,
            IsPublic = dto.IsPublic,
            CreatedBy = currentUserId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.Leads.Add(lead);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(lead.LeadId);
    }

    public async Task<ApiResponse<LeadResponseDto>> UpdateAsync(long id, UpdateLeadDto dto, long currentUserId)
    {
        var lead = await _context.Leads.FindAsync(id);
        if (lead == null || lead.IsDeleted == true)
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

        lead.ModifiedBy = currentUserId;
        lead.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ApiResponse> DeleteAsync(long id)
    {
        var lead = await _context.Leads.FindAsync(id);
        if (lead == null)
            return ApiResponse.Fail("Lead not found.");

        lead.IsDeleted = true;
        lead.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse.Ok("Lead deleted successfully.");
    }

    public async Task<ApiResponse> AssignOwnerAsync(long leadId, long ownerId, long currentUserId)
    {
        var lead = await _context.Leads.FindAsync(leadId);
        if (lead == null || lead.IsDeleted == true)
            return ApiResponse.Fail("Lead not found.");

        lead.OwnerId = ownerId;
        lead.ModifiedBy = currentUserId;
        lead.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse.Ok("Lead assigned successfully.");
    }

    public async Task<ApiResponse<List<LeadStatusDto>>> GetStatusesAsync()
    {
        var statuses = await _context.LeadStatuses
            .AsNoTracking()
            .Select(s => new LeadStatusDto
            {
                StatusId = s.StatusId,
                StatusName = s.StatusName,
                Description = s.Description
            })
            .ToListAsync();

        return ApiResponse<List<LeadStatusDto>>.Ok(statuses);
    }

    public async Task<ApiResponse<List<LeadSourceDto>>> GetSourcesAsync()
    {
        var sources = await _context.LeadSources
            .AsNoTracking()
            .Select(s => new LeadSourceDto
            {
                SourceId = s.SourceId,
                SourceName = s.SourceName,
                Description = s.Description
            })
            .ToListAsync();

        return ApiResponse<List<LeadSourceDto>>.Ok(sources);
    }

    public async Task<byte[]> GenerateImportTemplate()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Lead_Import_Template");

        string[] headers = { "First Name", "Last Name", "Email", "Phone", "Title",
            "Company Name", "Industry", "Website", "Annual Revenue", "City" };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = worksheet.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = (i < 5) ? XLColor.AliceBlue : XLColor.Bisque;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        worksheet.Columns().AdjustToContents();

        await using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId)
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
                string companyName = row.Cell(6).GetValue<string>();
                if (string.IsNullOrWhiteSpace(companyName)) continue;

                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyName == companyName && c.IsDeleted != true);

                if (company == null)
                {
                    company = new Company
                    {
                        CompanyName = companyName,
                        Industry = row.Cell(7).GetValue<string>(),
                        Website = row.Cell(8).GetValue<string>(),
                        AnnualRevenue = row.Cell(9).GetValue<decimal?>(),
                        City = row.Cell(10).GetValue<string>(),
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
                    Title = row.Cell(5).GetValue<string>(),
                    CompanyId = company.CompanyId,
                    StatusId = 1,
                    OwnerId = currentUserId,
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
                    OwnerId = currentUserId,
                    CreatedAt = DateTime.UtcNow,
                };
                _context.LeadAcuisitions.Add(acquisition);

                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Row {row.RowNumber()}: {ex.Message}");
            }
        }

        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<byte[]> ExportLeadsToExcelAsync(LeadSearchDto search)
    {
        var query = _context.Leads
            .Include(l => l.Company)
            .Include(l => l.Status)
            .Include(l => l.Source)
            .Include(l => l.Owner)
            .Where(l => l.IsDeleted != true)
            .AsNoTracking();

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

        var leads = await query.OrderBy(l => l.LastName).ThenBy(l => l.FirstName).ToListAsync();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Leads");

        string[] headers = { "First Name", "Last Name", "Email", "Phone", "Title",
            "Company", "Status", "Source", "Owner", "Created" };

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
            ws.Cell(r + 2, 5).Value = l.Title;
            ws.Cell(r + 2, 6).Value = l.Company?.CompanyName;
            ws.Cell(r + 2, 7).Value = l.Status?.StatusName;
            ws.Cell(r + 2, 8).Value = l.Source?.SourceName;
            ws.Cell(r + 2, 9).Value = l.Owner?.FullName;
            ws.Cell(r + 2, 10).Value = l.CreatedAt?.ToString("yyyy-MM-dd");
        }

        ws.Columns().AdjustToContents();

        await using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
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
            CompanyName = l.Company?.CompanyName,
            StatusId = l.StatusId,
            StatusName = l.Status?.StatusName,
            SourceId = l.SourceId,
            SourceName = l.Source?.SourceName,
            OwnerId = l.OwnerId,
            OwnerName = l.Owner?.FullName,
            CreatedAt = l.CreatedAt,
            UpdatedAt = l.UpdatedAt
        };
    }
}
