using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class Campaign
{
    public long CampaignId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Status { get; set; } = "Draft";  // Draft / Active / Paused / Completed
    public long CreatedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency Agency { get; set; } = null!;
    public virtual ApplicationUser CreatedByNavigation { get; set; } = null!;
    public virtual ICollection<CampaignLead> CampaignLeads { get; set; } = new List<CampaignLead>();
    public virtual ICollection<LeadTask> Tasks { get; set; } = new List<LeadTask>();
}
