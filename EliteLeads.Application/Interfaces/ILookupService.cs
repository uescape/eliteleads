using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILookupService
{
    Task<ApiResponse<List<LookupResponseDto>>> GetByTypeCodeAsync(string typeCode, bool activeOnly = true);
    Task<ApiResponse<List<string>>> GetTypeCodesAsync();
    Task<ApiResponse<LookupResponseDto>> GetByIdAsync(long id);
    Task<ApiResponse<LookupResponseDto>> CreateAsync(CreateLookupDto dto, long currentUserId);
    Task<ApiResponse<LookupResponseDto>> UpdateAsync(long id, UpdateLookupDto dto, long currentUserId);
    Task<ApiResponse> DeleteAsync(long id);
}
