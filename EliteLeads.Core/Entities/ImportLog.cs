using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class ImportLog
{
    public long ImportId { get; set; }

    public long UserId { get; set; }

    public string ImportType { get; set; } = null!;

    public string? FileName { get; set; }

    public int? TotalRecords { get; set; }

    public int? SuccessfulRecords { get; set; }

    public int? FailedRecords { get; set; }

    public string? Errors { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ImportTime { get; set; }

    public string? Status { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
}
