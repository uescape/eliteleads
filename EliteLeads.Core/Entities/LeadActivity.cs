using System;

namespace EliteLeads.Domain.Entities;

public partial class LeadActivity
{
    public long ActivityId { get; set; }
    public long AcquiredLeadId { get; set; }
    public long UserId { get; set; }
    public string ActivityType { get; set; } = null!;
    // StatusChanged / NoteAdded / TaskCreated / TaskCompleted
    // StageChanged / Called / Emailed / CampaignAssigned / Acquired
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual LeadAcquisition AcquiredLead { get; set; } = null!;
    public virtual ApplicationUser User { get; set; } = null!;
}
