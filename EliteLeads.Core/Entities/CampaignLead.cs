using System;

namespace EliteLeads.Domain.Entities;

public partial class CampaignLead
{
    public long CampaignId { get; set; }
    public long AcquiredLeadId { get; set; }
    public DateTime AddedAt { get; set; }
    public long AddedBy { get; set; }

    public virtual Campaign Campaign { get; set; } = null!;
    public virtual LeadAcquisition AcquiredLead { get; set; } = null!;
    public virtual ApplicationUser AddedByNavigation { get; set; } = null!;
}
