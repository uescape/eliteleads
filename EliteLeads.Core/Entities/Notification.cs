namespace EliteLeads.Domain.Entities;

public class Notification
{
    public long NotificationId { get; set; }
    public long UserId { get; set; }
    public long AgencyId { get; set; }

    // Type constants: "TaskAssigned" | "LeadAssigned" | "StageChanged" | "CampaignUpdated" | "NoteAdded"
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? EntityType { get; set; }  // "Lead" | "Campaign" | "Task"
    public long? EntityId { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
