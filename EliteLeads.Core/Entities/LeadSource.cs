using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class LeadSource
{
    public long SourceId { get; set; }

    public string SourceName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Lead>? Leads { get; set; } = new List<Lead>();
    public virtual ICollection<LeadAcquisition>? LeadAcquisition { get; set; } = new List<LeadAcquisition>();
}
