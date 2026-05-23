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
    public decimal? EstimatedValue { get; set; }
    public string? Currency { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int? Probability { get; set; }
    public DateTime? WonAt { get; set; }
    public DateTime? LostAt { get; set; }
    public string? LostReason { get; set; }
    public DateTime? LastContactedAt { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
    public List<LeadTagDto> Tags { get; set; } = new();

    // Lead enrichment — populated from linked Lead record via LeadId
    public string? LeadRating { get; set; }    // Cold | Warm | Hot
    public int? LeadScore { get; set; }
    public string? CompanyName { get; set; }
    public string? SourceName { get; set; }
    public string? MobilePhone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? Industry { get; set; }
    public string? Department { get; set; }
    public string? Website { get; set; }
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

public class UpdateAcquiredLeadDto
{
    public decimal? EstimatedValue { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int? Probability { get; set; }
    [MaxLength(500)]
    public string? LostReason { get; set; }
    public DateTime? LastContactedAt { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
}
