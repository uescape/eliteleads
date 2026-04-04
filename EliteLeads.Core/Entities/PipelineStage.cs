using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class PipelineStage
{
    public long StageId { get; set; }
    public long? AgencyId { get; set; }         // null = system default stage
    public string StageName { get; set; } = null!;
    public int DisplayOrder { get; set; }
    public string? Color { get; set; }           // hex e.g. "#22C55E"
    public bool IsWon { get; set; }
    public bool IsLost { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ICollection<LeadAcquisition> AcquiredLeads { get; set; } = new List<LeadAcquisition>();
}
