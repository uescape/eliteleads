using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class SourceMapping
{
    public long MappingId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string MappingType { get; set; } = null!;
    public string Name { get; set; } = null!;
    public long? TargetId { get; set; }
    public string ConfigJson { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ICollection<SourceDetectionRule> DetectionRules { get; set; } = new List<SourceDetectionRule>();
}
