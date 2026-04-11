using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class AcquiredLeadResponseDto
{
    public long AcquisitionId { get; set; }
    public long? LeadId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Title { get; set; }
    public long OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public long? AgencyId { get; set; }
    public long? PipelineStageId { get; set; }
    public string? PipelineStageName { get; set; }
    public long? CampaignId { get; set; }
    public DateTime? AcquiredAt { get; set; }
}

public class PipelineStageResponseDto
{
    public long StageId { get; set; }
    public long? AgencyId { get; set; }
    public string StageName { get; set; } = null!;
    public int DisplayOrder { get; set; }
    public string? Color { get; set; }
    public bool IsWon { get; set; }
    public bool IsLost { get; set; }
}

public class MoveStageDto
{
    public long StageId { get; set; }
}

public class ActivityResponseDto
{
    public long ActivityId { get; set; }
    public long AcquiredLeadId { get; set; }
    public long UserId { get; set; }
    public string? UserName { get; set; }
    public string ActivityType { get; set; } = null!;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TaskResponseDto
{
    public long TaskId { get; set; }
    public long AcquiredLeadId { get; set; }
    public long? AgencyId { get; set; }
    public long? CampaignId { get; set; }
    public long AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public string? LeadFirstName { get; set; }
    public string? LeadLastName { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Pending";
    public DateTime? CompletedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateTaskDto
{
    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "Medium"; // Low / Medium / High / Critical
    public long AssignedToUserId { get; set; }
    public long? CampaignId { get; set; }
}

public class UpdateTaskDto
{
    [MaxLength(300)]
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string? Priority { get; set; } // Low / Medium / High / Critical
    public string? Status { get; set; }   // Pending / InProgress / Done
    public long? AssignedToUserId { get; set; }
}
