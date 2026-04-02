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
    Task<ApiResponse<List<LeadStatusDto>>> GetStatusesAsync();
    Task<ApiResponse<List<LeadSourceDto>>> GetSourcesAsync();
    Task<byte[]> GenerateImportTemplate();
    Task<ImportResultDto> ImportLeadsFromExcelAsync(Stream fileStream, long currentUserId, long? agencyId);
    Task<byte[]> ExportLeadsToExcelAsync(LeadSearchDto search);
}

public class LeadStatusDto
{
    public long StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class LeadSourceDto
{
    public long SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
