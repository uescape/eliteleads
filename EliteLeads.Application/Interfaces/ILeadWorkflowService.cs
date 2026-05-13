using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILeadWorkflowService
{
    // ── Acquired leads ────────────────────────────────────────────────────────
    Task<ApiResponse<PagedResultDto<AcquiredLeadResponseDto>>> GetAcquiredLeadsAsync(long userId, int page, int pageSize);
    Task<ApiResponse<AcquiredLeadResponseDto>> GetAcquiredLeadByIdAsync(long acquisitionId, long userId);

    // ── Pipeline stages ───────────────────────────────────────────────────────
    Task<ApiResponse<List<PipelineStageResponseDto>>> GetPipelineStagesAsync(long userId);
    Task<ApiResponse> MoveToStageAsync(long acquisitionId, long stageId, long userId);
    Task<ApiResponse<AcquiredLeadResponseDto>> UpdateAcquiredLeadAsync(long acquisitionId, UpdateAcquiredLeadDto dto, long userId);

    // ── Activity log ──────────────────────────────────────────────────────────
    Task<ApiResponse<List<ActivityResponseDto>>> GetActivitiesAsync(long acquisitionId, long userId);

    // ── Tasks ─────────────────────────────────────────────────────────────────
    Task<ApiResponse<List<TaskResponseDto>>> GetTasksAsync(long acquisitionId, long userId);
    Task<ApiResponse<TaskResponseDto>> CreateTaskAsync(long acquisitionId, CreateTaskDto dto, long userId);
    Task<ApiResponse<TaskResponseDto>> UpdateTaskAsync(long taskId, UpdateTaskDto dto, long userId);
    Task<ApiResponse> CompleteTaskAsync(long taskId, long userId);
    Task<ApiResponse> DeleteTaskAsync(long taskId, long userId);
    Task<ApiResponse<PagedResultDto<TaskResponseDto>>> GetAllTasksAsync(
        long userId, int page, int pageSize, string? status, string? priority);
}
