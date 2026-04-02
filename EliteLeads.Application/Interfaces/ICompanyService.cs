using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ICompanyService
{
    Task<ApiResponse<PagedResultDto<CompanyResponseDto>>> SearchAsync(CompanySearchDto search);
    Task<ApiResponse<CompanyResponseDto>> GetByIdAsync(long id);
    Task<ApiResponse<CompanyResponseDto>> CreateAsync(CreateCompanyDto dto, long currentUserId);
    Task<ApiResponse<CompanyResponseDto>> UpdateAsync(long id, UpdateCompanyDto dto, long currentUserId);
    Task<ApiResponse> DeleteAsync(long id);
}
