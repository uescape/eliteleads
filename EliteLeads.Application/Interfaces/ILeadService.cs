using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILeadService
{
    Task<ApiResponse<PagedResultDto<LeadResponseDto>>> SearchLeadsAsync(LeadSearchDto search);
    Task<ApiResponse<LeadResponseDto>> GetByIdAsync(long id);
    Task<ApiResponse<LeadResponseDto>> CreateAsync(CreateLeadDto dto, long currentUserId);
    Task<ApiResponse<LeadResponseDto>> UpdateAsync(long id, UpdateLeadDto dto, long currentUserId);
    Task<ApiResponse> DeleteAsync(long id);
    Task<ApiResponse> AssignOwnerAsync(long leadId, long ownerId, long currentUserId);
    Task<byte[]> GenerateImportTemplate();
    Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId);
    Task<byte[]> ExportLeadsToExcelAsync(LeadSearchDto search);
    Task<ApiResponse<bool>> UpdateNotesAsync(long leadId, string? notes, long currentUserId);
    Task<ApiResponse<int>> BulkAssignAsync(BulkAssignDto dto, long requestingUserId);
    Task<ApiResponse<int>> BulkDeleteAsync(BulkDeleteDto dto);
    Task<ApiResponse<int>> BulkStatusChangeAsync(BulkStatusChangeDto dto, long requestingUserId);
}

