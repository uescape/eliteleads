using System;

namespace EliteLeads.Domain.Entities;

public partial class LeadTask
{
    public long TaskId { get; set; }
    public long AcquiredLeadId { get; set; }
    public long? AgencyId { get; set; }
    public long? CampaignId { get; set; }
    public long AssignedToUserId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "Medium";   // Low / Medium / High / Critical
    public string Status { get; set; } = "Pending";    // Pending / InProgress / Done
    public DateTime? CompletedAt { get; set; }
    public long CreatedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual LeadAcquisition AcquiredLead { get; set; } = null!;
    public virtual Agency? Agency { get; set; }
    public virtual Campaign? Campaign { get; set; }
    public virtual ApplicationUser AssignedTo { get; set; } = null!;
    public virtual ApplicationUser CreatedByNavigation { get; set; } = null!;
}
