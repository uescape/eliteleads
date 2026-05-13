using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class LeadTagService : ILeadTagService
{
    private readonly EliteLeadsDbContext _context;

    public LeadTagService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<LeadTagDto>>> GetTagsAsync(long agencyId)
    {
        var tags = await _context.LeadTags
            .Where(t => t.AgencyId == agencyId)
            .OrderBy(t => t.Name)
            .AsNoTracking()
            .Select(t => new LeadTagDto { TagId = t.TagId, AgencyId = t.AgencyId, Name = t.Name, Color = t.Color })
            .ToListAsync();

        return ApiResponse<List<LeadTagDto>>.Ok(tags);
    }

    public async Task<ApiResponse<LeadTagDto>> CreateTagAsync(long agencyId, CreateLeadTagDto dto, long userId)
    {
        var exists = await _context.LeadTags
            .AnyAsync(t => t.AgencyId == agencyId && t.Name == dto.Name);

        if (exists)
            return ApiResponse<LeadTagDto>.Fail($"Tag '{dto.Name}' already exists for this agency.");

        var tag = new LeadTag
        {
            AgencyId = agencyId,
            Name = dto.Name,
            Color = dto.Color,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.LeadTags.Add(tag);
        await _context.SaveChangesAsync();

        return ApiResponse<LeadTagDto>.Ok(new LeadTagDto
        {
            TagId = tag.TagId,
            AgencyId = tag.AgencyId,
            Name = tag.Name,
            Color = tag.Color
        });
    }

    public async Task<ApiResponse> DeleteTagAsync(long agencyId, long tagId)
    {
        var tag = await _context.LeadTags
            .FirstOrDefaultAsync(t => t.TagId == tagId && t.AgencyId == agencyId);

        if (tag == null)
            return ApiResponse.Fail("Tag not found.");

        _context.LeadTags.Remove(tag);
        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Tag deleted.");
    }

    public async Task<ApiResponse<List<LeadTagDto>>> GetAcquisitionTagsAsync(long acquisitionId, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<List<LeadTagDto>>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (acquisition.OwnerId != userId && !(user?.AgencyId.HasValue == true && acquisition.AgencyId == user.AgencyId))
            return ApiResponse<List<LeadTagDto>>.Fail("Acquired lead not found.");

        var tags = await _context.LeadAcquisitionTags
            .Include(at => at.Tag)
            .Where(at => at.AcquisitionId == acquisitionId)
            .AsNoTracking()
            .Select(at => new LeadTagDto { TagId = at.Tag.TagId, AgencyId = at.Tag.AgencyId, Name = at.Tag.Name, Color = at.Tag.Color })
            .ToListAsync();

        return ApiResponse<List<LeadTagDto>>.Ok(tags);
    }

    public async Task<ApiResponse> AssignTagsAsync(long acquisitionId, AssignTagsDto dto, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (acquisition.OwnerId != userId && !(user?.AgencyId.HasValue == true && acquisition.AgencyId == user.AgencyId))
            return ApiResponse.Fail("Acquired lead not found.");

        var existing = await _context.LeadAcquisitionTags
            .Where(at => at.AcquisitionId == acquisitionId)
            .ToListAsync();

        _context.LeadAcquisitionTags.RemoveRange(existing);

        foreach (var tagId in dto.TagIds.Distinct())
        {
            _context.LeadAcquisitionTags.Add(new LeadAcquisitionTag
            {
                AcquisitionId = acquisitionId,
                TagId = tagId
            });
        }

        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Tags updated.");
    }
}
