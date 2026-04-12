using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILookupService
{
    Task<ApiResponse<List<LookupResponseDto>>> GetByTypeCodeAsync(string typeCode, long? agencyId = null, bool activeOnly = true);
    Task<ApiResponse<List<string>>> GetTypeCodesAsync(long? agencyId = null);
    Task SeedAgencyLookupsAsync(long agencyId);
    Task<ApiResponse<LookupResponseDto>> GetByIdAsync(long id);
    Task<ApiResponse<LookupResponseDto>> CreateAsync(CreateLookupDto dto, long currentUserId);
    Task<ApiResponse<LookupResponseDto>> UpdateAsync(long id, UpdateLookupDto dto, long currentUserId);
    Task<ApiResponse> DeleteAsync(long id);
}
