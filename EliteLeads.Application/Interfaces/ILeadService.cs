using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILeadService
{
    Task<ApiResponse<PagedResultDto<LeadResponseDto>>> SearchLeadsAsync(LeadSearchDto search, long callerUserId);
    Task<ApiResponse<LeadResponseDto>> GetByIdAsync(long id, long callerUserId, long? callerAgencyId);
    Task<ApiResponse<LeadResponseDto>> CreateAsync(CreateLeadDto dto, long currentUserId);
    Task<ApiResponse<LeadResponseDto>> UpdateAsync(long id, UpdateLeadDto dto, long currentUserId, long? callerAgencyId);
    Task<ApiResponse> DeleteAsync(long id, long callerUserId, long? callerAgencyId);
    Task<ApiResponse> AssignOwnerAsync(long leadId, long ownerId, long currentUserId, long? callerAgencyId);
    Task<byte[]> GenerateImportTemplate();
    Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId);
    Task<ImportResultDto> ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId);
    Task<byte[]> ExportLeadsToExcelAsync(LeadSearchDto search, long callerUserId);
    Task<ApiResponse<bool>> UpdateNotesAsync(long leadId, string? notes, long currentUserId, long? callerAgencyId);
    Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId, long? callerAgencyId);
    Task<ApiResponse<int>> BulkDeleteAsync(BulkDeleteDto dto, long callerUserId, long? callerAgencyId);
    Task<ApiResponse<int>> BulkStatusChangeAsync(BulkStatusChangeDto dto, long requestingUserId, long? callerAgencyId);
}

