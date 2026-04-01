using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Domain.Entities;

public partial class LeadAcquisitionHistory
{
    [Key]
    public long HistoryId { get; set; }

    public long AcquisitionId { get; set; }

    public long ChangedByUserId { get; set; }

    public string ChangeType { get; set; } = null!;

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public DateTime? ChangeTime { get; set; }

    public virtual ApplicationUser ChangedByUser { get; set; } = null!;

    public virtual LeadAcquisition Lead { get; set; } = null!;
}
