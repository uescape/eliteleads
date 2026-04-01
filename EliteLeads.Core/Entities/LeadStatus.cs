using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class LeadStatus
{
    public long StatusId { get; set; }

    public string StatusName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Lead> Leads { get; set; } = new List<Lead>();
}
