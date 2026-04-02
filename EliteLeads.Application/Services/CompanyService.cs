using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class CompanyService : ICompanyService
{
    private readonly EliteLeadsDbContext _context;

    public CompanyService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<PagedResultDto<CompanyResponseDto>>> SearchAsync(CompanySearchDto search)
    {
        var query = _context.Companies
            .Include(c => c.Owner)
            .Include(c => c.Leads)
            .Where(c => c.IsDeleted != true)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search.Search))
        {
            var term = search.Search.ToLower();
            query = query.Where(c =>
                c.CompanyName.ToLower().Contains(term) ||
                (c.City != null && c.City.ToLower().Contains(term)) ||
                (c.Phone != null && c.Phone.Contains(term)) ||
                (c.Website != null && c.Website.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(search.Industry))
            query = query.Where(c => c.Industry == search.Industry);

        query = search.SortBy?.ToLower() switch
        {
            "industry" => search.SortDesc ? query.OrderByDescending(c => c.Industry) : query.OrderBy(c => c.Industry),
            "city" => search.SortDesc ? query.OrderByDescending(c => c.City) : query.OrderBy(c => c.City),
            "employeecount" => search.SortDesc ? query.OrderByDescending(c => c.EmployeeCount) : query.OrderBy(c => c.EmployeeCount),
            "createdat" => search.SortDesc ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => search.SortDesc ? query.OrderByDescending(c => c.CompanyName) : query.OrderBy(c => c.CompanyName)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .Select(c => MapToDto(c))
            .ToListAsync();

        var result = new PagedResultDto<CompanyResponseDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = search.Page,
            PageSize = search.PageSize
        };

        return ApiResponse<PagedResultDto<CompanyResponseDto>>.Ok(result);
    }

    public async Task<ApiResponse<CompanyResponseDto>> GetByIdAsync(long id)
    {
        var company = await _context.Companies
            .Include(c => c.Owner)
            .Include(c => c.Leads)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CompanyId == id && c.IsDeleted != true);

        if (company == null)
            return ApiResponse<CompanyResponseDto>.Fail("Company not found.");

        return ApiResponse<CompanyResponseDto>.Ok(MapToDto(company));
    }

    public async Task<ApiResponse<CompanyResponseDto>> CreateAsync(CreateCompanyDto dto, long currentUserId)
    {
        var company = new Company
        {
            CompanyName = dto.CompanyName,
            Industry = dto.Industry,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            City = dto.City,
            State = dto.State,
            PostalCode = dto.PostalCode,
            Country = dto.Country,
            Phone = dto.Phone,
            Website = dto.Website,
            AnnualRevenue = dto.AnnualRevenue,
            EmployeeCount = dto.EmployeeCount,
            OwnerId = currentUserId,
            CreatedBy = currentUserId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(company.CompanyId);
    }

    public async Task<ApiResponse<CompanyResponseDto>> UpdateAsync(long id, UpdateCompanyDto dto, long currentUserId)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null || company.IsDeleted == true)
            return ApiResponse<CompanyResponseDto>.Fail("Company not found.");

        if (dto.CompanyName != null) company.CompanyName = dto.CompanyName;
        if (dto.Industry != null) company.Industry = dto.Industry;
        if (dto.AddressLine1 != null) company.AddressLine1 = dto.AddressLine1;
        if (dto.AddressLine2 != null) company.AddressLine2 = dto.AddressLine2;
        if (dto.City != null) company.City = dto.City;
        if (dto.State != null) company.State = dto.State;
        if (dto.PostalCode != null) company.PostalCode = dto.PostalCode;
        if (dto.Country != null) company.Country = dto.Country;
        if (dto.Phone != null) company.Phone = dto.Phone;
        if (dto.Website != null) company.Website = dto.Website;
        if (dto.AnnualRevenue.HasValue) company.AnnualRevenue = dto.AnnualRevenue;
        if (dto.EmployeeCount.HasValue) company.EmployeeCount = dto.EmployeeCount;

        company.ModifiedBy = currentUserId;
        company.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ApiResponse> DeleteAsync(long id)
    {
        var company = await _context.Companies.FindAsync(id);
        if (company == null)
            return ApiResponse.Fail("Company not found.");

        company.IsDeleted = true;
        company.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return ApiResponse.Ok("Company deleted successfully.");
    }

    private static CompanyResponseDto MapToDto(Company c)
    {
        return new CompanyResponseDto
        {
            CompanyId = c.CompanyId,
            CompanyName = c.CompanyName,
            Industry = c.Industry,
            AddressLine1 = c.AddressLine1,
            AddressLine2 = c.AddressLine2,
            City = c.City,
            State = c.State,
            PostalCode = c.PostalCode,
            Country = c.Country,
            Phone = c.Phone,
            Website = c.Website,
            AnnualRevenue = c.AnnualRevenue,
            EmployeeCount = c.EmployeeCount,
            OwnerId = c.OwnerId,
            OwnerName = c.Owner?.FullName,
            LeadCount = c.Leads?.Count(l => l.IsDeleted != true) ?? 0,
            CreatedAt = c.CreatedAt
        };
    }
}
