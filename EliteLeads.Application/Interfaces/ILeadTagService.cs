using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILeadTagService
{
    Task<ApiResponse<List<LeadTagDto>>> GetTagsAsync(long agencyId);
    Task<ApiResponse<LeadTagDto>> CreateTagAsync(long agencyId, CreateLeadTagDto dto, long userId);
    Task<ApiResponse> DeleteTagAsync(long agencyId, long tagId);
    Task<ApiResponse<List<LeadTagDto>>> GetAcquisitionTagsAsync(long acquisitionId, long userId);
    Task<ApiResponse> AssignTagsAsync(long acquisitionId, AssignTagsDto dto, long userId);
}
