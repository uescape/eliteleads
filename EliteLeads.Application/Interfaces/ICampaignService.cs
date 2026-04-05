using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ICampaignService
{
    Task<ApiResponse<PagedResultDto<CampaignResponseDto>>> GetCampaignsAsync(long userId, int page, int pageSize);
    Task<ApiResponse<CampaignResponseDto>> GetByIdAsync(long campaignId, long userId);
    Task<ApiResponse<CampaignResponseDto>> CreateAsync(CreateCampaignDto dto, long userId);
    Task<ApiResponse<CampaignResponseDto>> UpdateAsync(long campaignId, UpdateCampaignDto dto, long userId);
    Task<ApiResponse> DeleteAsync(long campaignId, long userId);
    Task<ApiResponse> AddLeadAsync(long campaignId, long acquisitionId, long userId);
    Task<ApiResponse> RemoveLeadAsync(long campaignId, long acquisitionId, long userId);
    Task<ApiResponse<CampaignProgressDto>> GetProgressAsync(long campaignId, long userId);
}
