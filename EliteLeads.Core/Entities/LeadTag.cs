using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public class LeadTag
{
    public long TagId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Color { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual Agency Agency { get; set; } = null!;
    public virtual ApplicationUser? CreatedByNavigation { get; set; }
    public virtual ICollection<LeadAcquisitionTag> LeadAcquisitionTags { get; set; } = new List<LeadAcquisitionTag>();
}
