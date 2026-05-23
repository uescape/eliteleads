using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class LeadWorkflowService : ILeadWorkflowService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IPlanEnforcementService _enforcement;
    private readonly INotificationService _notificationService;

    public LeadWorkflowService(EliteLeadsDbContext context, IPlanEnforcementService enforcement,
        INotificationService notificationService)
    {
        _context = context;
        _enforcement = enforcement;
        _notificationService = notificationService;
    }

    // ── Acquired leads ────────────────────────────────────────────────────────

    public async Task<ApiResponse<PagedResultDto<AcquiredLeadResponseDto>>> GetAcquiredLeadsAsync(
        long userId, int page, int pageSize)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<PagedResultDto<AcquiredLeadResponseDto>>.Fail("User not found.");

        var query = user.AgencyId.HasValue
            ? _context.LeadAcquisitions
                .Include(a => a.Lead)
                .Include(a => a.Owner)
                .Include(a => a.PipelineStage)
                .Include(a => a.Source)
                .Include(a => a.Tags).ThenInclude(t => t.Tag)
                .Where(a => a.AgencyId == user.AgencyId && a.IsDeleted != true)
                .AsNoTracking()
            : _context.LeadAcquisitions
                .Include(a => a.Lead)
                .Include(a => a.Owner)
                .Include(a => a.PipelineStage)
                .Include(a => a.Source)
                .Include(a => a.Tags).ThenInclude(t => t.Tag)
                .Where(a => a.OwnerId == userId && a.IsDeleted != true)
                .AsNoTracking();

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.AcquiredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return ApiResponse<PagedResultDto<AcquiredLeadResponseDto>>.Ok(new PagedResultDto<AcquiredLeadResponseDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<ApiResponse<AcquiredLeadResponseDto>> GetAcquiredLeadByIdAsync(
        long acquisitionId, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .Include(a => a.Lead)
            .Include(a => a.Owner)
            .Include(a => a.PipelineStage)
            .Include(a => a.Source)
            .Include(a => a.Tags).ThenInclude(t => t.Tag)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        return ApiResponse<AcquiredLeadResponseDto>.Ok(MapToDto(acquisition));
    }

    // ── Pipeline stages ───────────────────────────────────────────────────────

    public async Task<ApiResponse<List<PipelineStageResponseDto>>> GetPipelineStagesAsync(long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        var agencyId = user?.AgencyId;

        var stages = await _context.PipelineStages
            .Where(s => !s.IsDeleted && (s.AgencyId == null || s.AgencyId == agencyId))
            .OrderBy(s => s.DisplayOrder)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<PipelineStageResponseDto>>.Ok(stages.Select(s => new PipelineStageResponseDto
        {
            StageId = s.StageId,
            AgencyId = s.AgencyId,
            StageName = s.StageName,
            DisplayOrder = s.DisplayOrder,
            Color = s.Color,
            IsWon = s.IsWon,
            IsLost = s.IsLost
        }).ToList());
    }

    public async Task<ApiResponse> MoveToStageAsync(long acquisitionId, long stageId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var acquisition = await _context.LeadAcquisitions
            .Include(a => a.PipelineStage)
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse.Fail("Acquired lead not found.");

        var newStage = await _context.PipelineStages
            .FirstOrDefaultAsync(s => s.StageId == stageId && !s.IsDeleted);
        if (newStage == null)
            return ApiResponse.Fail("Pipeline stage not found.");

        var oldStageName = acquisition.PipelineStage?.StageName ?? "None";
        acquisition.PipelineStageId = stageId;
        if (newStage.IsWon && !acquisition.WonAt.HasValue)
            acquisition.WonAt = DateTime.UtcNow;
        else if (newStage.IsLost && !acquisition.LostAt.HasValue)
            acquisition.LostAt = DateTime.UtcNow;
        acquisition.UpdatedAt = DateTime.UtcNow;

        _context.LeadActivities.Add(new LeadActivity
        {
            AcquiredLeadId = acquisitionId,
            UserId = userId,
            ActivityType = "StageChanged",
            OldValue = oldStageName,
            NewValue = newStage.StageName,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        if (acquisition.OwnerId != userId && acquisition.AgencyId.HasValue)
        {
            try
            {
                await _notificationService.CreateAsync(
                    userId:     acquisition.OwnerId,
                    agencyId:   acquisition.AgencyId.Value,
                    type:       "StageChanged",
                    title:      "Lead moved to new stage",
                    message:    $"{acquisition.FirstName} {acquisition.LastName} moved to \"{newStage.StageName}\"",
                    entityType: "Lead",
                    entityId:   acquisition.AcquisitionId
                );
            }
            catch { /* notification failure must not fail the business operation */ }
        }

        return ApiResponse.Ok("Stage updated.");
    }

    public async Task<ApiResponse<AcquiredLeadResponseDto>> UpdateAcquiredLeadAsync(
        long acquisitionId, UpdateAcquiredLeadDto dto, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        if (dto.EstimatedValue.HasValue) acquisition.EstimatedValue = dto.EstimatedValue;
        if (dto.Currency != null) acquisition.Currency = dto.Currency;
        if (dto.ExpectedCloseDate.HasValue) acquisition.ExpectedCloseDate = dto.ExpectedCloseDate;
        if (dto.Probability.HasValue) acquisition.Probability = dto.Probability;
        if (dto.LostReason != null) acquisition.LostReason = dto.LostReason;
        if (dto.LastContactedAt.HasValue) acquisition.LastContactedAt = dto.LastContactedAt;
        if (dto.NextFollowUpAt.HasValue) acquisition.NextFollowUpAt = dto.NextFollowUpAt;

        acquisition.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var updated = await _context.LeadAcquisitions
            .Include(a => a.Lead)
            .Include(a => a.Owner)
            .Include(a => a.PipelineStage)
            .Include(a => a.Source)
            .Include(a => a.Tags).ThenInclude(t => t.Tag)
            .AsNoTracking()
            .FirstAsync(a => a.AcquisitionId == acquisitionId);

        return ApiResponse<AcquiredLeadResponseDto>.Ok(MapToDto(updated));
    }

    // ── Activity log ──────────────────────────────────────────────────────────

    public async Task<ApiResponse<List<ActivityResponseDto>>> GetActivitiesAsync(
        long acquisitionId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.ActivityLog);

        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<List<ActivityResponseDto>>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<List<ActivityResponseDto>>.Fail("Acquired lead not found.");

        var activities = await _context.LeadActivities
            .Include(a => a.User)
            .Where(a => a.AcquiredLeadId == acquisitionId)
            .OrderByDescending(a => a.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<ActivityResponseDto>>.Ok(activities.Select(a => new ActivityResponseDto
        {
            ActivityId = a.ActivityId,
            AcquiredLeadId = a.AcquiredLeadId,
            UserId = a.UserId,
            UserName = a.User?.FullName,
            ActivityType = a.ActivityType,
            OldValue = a.OldValue,
            NewValue = a.NewValue,
            Notes = a.Notes,
            CreatedAt = a.CreatedAt
        }).ToList());
    }

    // ── Tasks ─────────────────────────────────────────────────────────────────

    public async Task<ApiResponse<List<TaskResponseDto>>> GetTasksAsync(long acquisitionId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<List<TaskResponseDto>>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<List<TaskResponseDto>>.Fail("Acquired lead not found.");

        var tasks = await _context.LeadTasks
            .Include(t => t.AssignedTo)
            .Where(t => t.AcquiredLeadId == acquisitionId && !t.IsDeleted)
            .OrderBy(t => t.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<TaskResponseDto>>.Ok(tasks.Select(MapTaskToDto).ToList());
    }

    public async Task<ApiResponse<TaskResponseDto>> CreateTaskAsync(
        long acquisitionId, CreateTaskDto dto, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var acquisition = await _context.LeadAcquisitions
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<TaskResponseDto>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<TaskResponseDto>.Fail("Acquired lead not found.");

        var task = new LeadTask
        {
            AcquiredLeadId = acquisitionId,
            AgencyId = acquisition.AgencyId,
            CampaignId = dto.CampaignId,
            AssignedToUserId = dto.AssignedToUserId,
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            Priority = dto.Priority,
            Status = "Pending",
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };
        _context.LeadTasks.Add(task);

        _context.LeadActivities.Add(new LeadActivity
        {
            AcquiredLeadId = acquisitionId,
            UserId = userId,
            ActivityType = "TaskCreated",
            NewValue = dto.Title,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        if (dto.AssignedToUserId != 0 && dto.AssignedToUserId != userId && acquisition.AgencyId.HasValue)
        {
            var leadName = $"{acquisition.FirstName} {acquisition.LastName}".Trim();
            try
            {
                await _notificationService.CreateAsync(
                    userId:     dto.AssignedToUserId,
                    agencyId:   acquisition.AgencyId.Value,
                    type:       "TaskAssigned",
                    title:      "New task assigned to you",
                    message:    $"\"{task.Title}\" for lead {leadName}",
                    entityType: "Task",
                    entityId:   task.TaskId
                );
            }
            catch { /* notification failure must not fail the business operation */ }
        }

        var created = await _context.LeadTasks
            .Include(t => t.AssignedTo)
            .AsNoTracking()
            .FirstAsync(t => t.TaskId == task.TaskId);

        return ApiResponse<TaskResponseDto>.Ok(MapTaskToDto(created));
    }

    public async Task<ApiResponse<TaskResponseDto>> UpdateTaskAsync(
        long taskId, UpdateTaskDto dto, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var task = await _context.LeadTasks.FindAsync(taskId);
        if (task == null || task.IsDeleted)
            return ApiResponse<TaskResponseDto>.Fail("Task not found.");

        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == task.AcquiredLeadId && a.IsDeleted != true);
        var user = await _context.Users.FindAsync(userId);
        if (acquisition == null || !CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<TaskResponseDto>.Fail("Task not found.");

        if (dto.Title != null) task.Title = dto.Title;
        if (dto.Description != null) task.Description = dto.Description;
        if (dto.DueDate.HasValue) task.DueDate = dto.DueDate;
        if (dto.Priority != null) task.Priority = dto.Priority;
        if (dto.Status != null) task.Status = dto.Status;
        if (dto.AssignedToUserId.HasValue) task.AssignedToUserId = dto.AssignedToUserId.Value;
        task.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var updated = await _context.LeadTasks
            .Include(t => t.AssignedTo)
            .AsNoTracking()
            .FirstAsync(t => t.TaskId == taskId);

        return ApiResponse<TaskResponseDto>.Ok(MapTaskToDto(updated));
    }

    public async Task<ApiResponse> CompleteTaskAsync(long taskId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var task = await _context.LeadTasks.FindAsync(taskId);
        if (task == null || task.IsDeleted)
            return ApiResponse.Fail("Task not found.");

        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == task.AcquiredLeadId && a.IsDeleted != true);
        var user = await _context.Users.FindAsync(userId);
        if (acquisition == null || !CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse.Fail("Task not found.");

        task.Status = "Done";
        task.CompletedAt = DateTime.UtcNow;
        task.UpdatedAt = DateTime.UtcNow;

        _context.LeadActivities.Add(new LeadActivity
        {
            AcquiredLeadId = task.AcquiredLeadId,
            UserId = userId,
            ActivityType = "TaskCompleted",
            NewValue = task.Title,
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Task completed.");
    }

    public async Task<ApiResponse> DeleteTaskAsync(long taskId, long userId)
    {
        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var task = await _context.LeadTasks.FindAsync(taskId);
        if (task == null || task.IsDeleted)
            return ApiResponse.Fail("Task not found.");

        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == task.AcquiredLeadId && a.IsDeleted != true);
        var user = await _context.Users.FindAsync(userId);
        if (acquisition == null || !CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse.Fail("Task not found.");

        task.IsDeleted = true;
        task.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Task deleted.");
    }

    public async Task<ApiResponse<PagedResultDto<TaskResponseDto>>> GetAllTasksAsync(
        long userId, int page, int pageSize, string? status, string? priority)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<PagedResultDto<TaskResponseDto>>.Fail("User not found.");

        await _enforcement.CheckFeatureAsync(userId, PlanFeature.Pipeline);

        var query = user.AgencyId.HasValue
            ? _context.LeadTasks
                .Include(t => t.AssignedTo)
                .Include(t => t.AcquiredLead)
                .Where(t => t.AgencyId == user.AgencyId && !t.IsDeleted)
                .AsNoTracking()
            : _context.LeadTasks
                .Include(t => t.AssignedTo)
                .Include(t => t.AcquiredLead)
                .Where(t => t.AcquiredLead.OwnerId == userId && !t.IsDeleted)
                .AsNoTracking();

        if (!string.IsNullOrEmpty(status))
            query = query.Where(t => t.Status == status);

        if (!string.IsNullOrEmpty(priority))
            query = query.Where(t => t.Priority == priority);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return ApiResponse<PagedResultDto<TaskResponseDto>>.Ok(new PagedResultDto<TaskResponseDto>
        {
            Items = items.Select(MapTaskToDto).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static bool CanAccess(LeadAcquisition acquisition, long userId, long? userAgencyId)
    {
        return acquisition.OwnerId == userId
            || (userAgencyId.HasValue && acquisition.AgencyId == userAgencyId);
    }

    private static AcquiredLeadResponseDto MapToDto(LeadAcquisition a) => new()
    {
        AcquisitionId = a.AcquisitionId,
        LeadId = a.LeadId,
        FirstName = a.FirstName,
        LastName = a.LastName,
        Email = a.Email,
        Phone = a.Phone,
        Title = a.Title,
        OwnerId = a.OwnerId,
        OwnerName = a.Owner?.FullName,
        AgencyId = a.AgencyId,
        PipelineStageId = a.PipelineStageId,
        PipelineStageName = a.PipelineStage?.StageName,
        CampaignId = a.CampaignId,
        AcquiredAt = a.AcquiredAt,
        EstimatedValue = a.EstimatedValue,
        Currency = a.Currency,
        ExpectedCloseDate = a.ExpectedCloseDate,
        Probability = a.Probability,
        WonAt = a.WonAt,
        LostAt = a.LostAt,
        LostReason = a.LostReason,
        LastContactedAt = a.LastContactedAt,
        NextFollowUpAt = a.NextFollowUpAt,
        // Lead enrichment
        LeadRating = a.Lead?.LeadRating,
        LeadScore = a.Lead?.LeadScore,
        CompanyName = a.Lead?.CompanyName,
        SourceName = a.Source?.DisplayText,
        MobilePhone = a.Lead?.MobilePhone,
        LinkedInUrl = a.Lead?.LinkedInUrl,
        City = a.Lead?.City,
        State = a.Lead?.State,
        Country = a.Lead?.Country,
        Industry = a.Lead?.Industry,
        Department = a.Lead?.Department,
        Website = a.Lead?.Website,
        Tags = a.Tags.Select(t => new LeadTagDto
        {
            TagId = t.TagId,
            AgencyId = t.Tag.AgencyId,
            Name = t.Tag.Name,
            Color = t.Tag.Color
        }).ToList()
    };

    private static TaskResponseDto MapTaskToDto(LeadTask t) => new()
    {
        TaskId = t.TaskId,
        AcquiredLeadId = t.AcquiredLeadId,
        AgencyId = t.AgencyId,
        CampaignId = t.CampaignId,
        AssignedToUserId = t.AssignedToUserId,
        AssignedToName = t.AssignedTo?.FullName,
        LeadFirstName = t.AcquiredLead?.FirstName,
        LeadLastName = t.AcquiredLead?.LastName,
        Title = t.Title,
        Description = t.Description,
        DueDate = t.DueDate,
        Priority = t.Priority,
        Status = t.Status,
        CompletedAt = t.CompletedAt,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt
    };
}
