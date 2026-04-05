using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class CampaignResponseDto
{
    public long CampaignId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateCampaignDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class UpdateCampaignDto
{
    [MaxLength(200)]
    public string? Name { get; set; }
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Status { get; set; } // Draft / Active / Paused / Completed
}

public class CampaignProgressDto
{
    public long CampaignId { get; set; }
    public string CampaignName { get; set; } = null!;
    public int TotalLeads { get; set; }
    public int WonLeads { get; set; }
    public int LostLeads { get; set; }
    public int ActiveTasks { get; set; }
    public int CompletedTasks { get; set; }
}
