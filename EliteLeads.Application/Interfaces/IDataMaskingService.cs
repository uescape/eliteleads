using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IDataMaskingService
{
    /// <summary>
    /// Applies field masks to a LeadResponseDto based on the user's effective plan.
    /// Reads masking rules from FieldMaskingConfig (cached 5 min).
    /// No-op if user has no plan (SuperAdmin) or plan is not in AppliesToPlans.
    /// </summary>
    Task ApplyMasksAsync(LeadResponseDto dto, long userId);

    Task<ApiResponse<List<FieldMaskingConfigDto>>> GetAllConfigsAsync();
    Task<ApiResponse<FieldMaskingConfigDto>> CreateConfigAsync(UpsertFieldMaskingConfigDto dto, long adminUserId);
    Task<ApiResponse<FieldMaskingConfigDto>> UpdateConfigAsync(long configId, UpsertFieldMaskingConfigDto dto, long adminUserId);
    Task<ApiResponse<bool>> DeleteConfigAsync(long configId);
}
