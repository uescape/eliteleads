using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class LookupService : ILookupService
{
    private readonly EliteLeadsDbContext _context;

    public LookupService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<LookupResponseDto>>> GetByTypeCodeAsync(
        string typeCode, long? agencyId = null, bool activeOnly = true)
    {
        // Agency users see their agency lookups (AgencyId matches)
        // SuperAdmin (agencyId = null) sees master lookups (AgencyId = null, UserId = null)
        var query = _context.Lookups
            .Include(l => l.Parent)
            .Where(l => l.TypeCode == typeCode && l.AgencyId == agencyId && l.UserId == null)
            .AsNoTracking();

        if (activeOnly)
            query = query.Where(l => l.IsActive);


        var items = await query
            .OrderBy(l => l.DisplayText)
            .Select(l => MapToDto(l))
            .ToListAsync();

        return ApiResponse<List<LookupResponseDto>>.Ok(items);
    }

    public async Task<ApiResponse<List<string>>> GetTypeCodesAsync(long? agencyId = null)
    {
        var codes = await _context.Lookups
            .Where(l => l.AgencyId == agencyId && l.UserId == null)
            .Select(l => l.TypeCode)
            .Distinct()
            .OrderBy(c => c)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<string>>.Ok(codes);
    }

    public async Task SeedAgencyLookupsAsync(long agencyId)
    {
        var alreadySeeded = await _context.Lookups
            .AnyAsync(l => l.AgencyId == agencyId);
        if (alreadySeeded) return;

        var masterLookups = await _context.Lookups
            .Where(l => l.AgencyId == null && l.UserId == null && l.IsActive)
            .AsNoTracking()
            .ToListAsync();

        var agencyCopies = masterLookups.Select(m => new Domain.Entities.Lookup
        {
            TypeCode = m.TypeCode,
            SubTypeCode = m.SubTypeCode,
            DisplayText = m.DisplayText,
            ValueText = m.ValueText,
            Description = m.Description,
            CustomParam = m.CustomParam,
            IsActive = true,
            AgencyId = agencyId,
            UserId = null,
            MasterLookupId = m.Id,
            IsCustom = false,
            CreatedOn = DateTime.UtcNow
        }).ToList();

        _context.Lookups.AddRange(agencyCopies);
        await _context.SaveChangesAsync();
    }

    public async Task<ApiResponse<LookupResponseDto>> GetByIdAsync(long id)
    {
        var lookup = await _context.Lookups
            .Include(l => l.Parent)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);

        if (lookup == null)
            return ApiResponse<LookupResponseDto>.Fail("Lookup not found.");

        return ApiResponse<LookupResponseDto>.Ok(MapToDto(lookup));
    }

    public async Task<ApiResponse<LookupResponseDto>> CreateAsync(CreateLookupDto dto, long currentUserId)
    {
        var lookup = new Lookup
        {
            TypeCode = dto.TypeCode,
            SubTypeCode = dto.SubTypeCode,
            DisplayText = dto.DisplayText,
            ValueText = dto.ValueText,
            Description = dto.Description,
            CustomParam = dto.CustomParam,
            ParentId = dto.ParentId,
            IsActive = dto.IsActive,
            CreatedBy = currentUserId,
            CreatedOn = DateTime.UtcNow
        };

        _context.Lookups.Add(lookup);
        await _context.SaveChangesAsync();

        return await GetByIdAsync(lookup.Id);
    }

    public async Task<ApiResponse<LookupResponseDto>> UpdateAsync(long id, UpdateLookupDto dto, long currentUserId)
    {
        var lookup = await _context.Lookups.FindAsync(id);
        if (lookup == null)
            return ApiResponse<LookupResponseDto>.Fail("Lookup not found.");

        if (dto.SubTypeCode != null) lookup.SubTypeCode = dto.SubTypeCode;
        if (dto.DisplayText != null) lookup.DisplayText = dto.DisplayText;
        if (dto.ValueText != null) lookup.ValueText = dto.ValueText;
        if (dto.Description != null) lookup.Description = dto.Description;
        if (dto.CustomParam != null) lookup.CustomParam = dto.CustomParam;
        if (dto.ParentId.HasValue) lookup.ParentId = dto.ParentId;
        if (dto.IsActive.HasValue) lookup.IsActive = dto.IsActive.Value;

        lookup.ModifiedBy = currentUserId;
        lookup.ModifiedOn = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public async Task<ApiResponse> DeleteAsync(long id)
    {
        var lookup = await _context.Lookups.FindAsync(id);
        if (lookup == null)
            return ApiResponse.Fail("Lookup not found.");

        _context.Lookups.Remove(lookup);
        await _context.SaveChangesAsync();

        return ApiResponse.Ok("Lookup deleted successfully.");
    }

    private static LookupResponseDto MapToDto(Lookup l)
    {
        return new LookupResponseDto
        {
            Id = l.Id,
            TypeCode = l.TypeCode,
            SubTypeCode = l.SubTypeCode,
            DisplayText = l.DisplayText,
            ValueText = l.ValueText,
            Description = l.Description,
            CustomParam = l.CustomParam,
            ParentId = l.ParentId,
            ParentDisplayText = l.Parent?.DisplayText,
            IsActive = l.IsActive,
            CreatedOn = l.CreatedOn
        };
    }
}
