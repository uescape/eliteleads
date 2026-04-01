using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class LeadHistory
{
    public long HistoryId { get; set; }

    public long LeadId { get; set; }

    public long ChangedByUserId { get; set; }

    public string ChangeType { get; set; } = null!;

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public DateTime? ChangeTime { get; set; }

    public virtual ApplicationUser ChangedByUser { get; set; } = null!;

    public virtual Lead Lead { get; set; } = null!;
}
