using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class EmailLog
{
    public long LogId { get; set; }

    public string ToEmail { get; set; } = null!;

    public string? FromEmail { get; set; }

    public long? TemplateId { get; set; }

    public string? Subject { get; set; }

    public string? Body { get; set; }

    public DateTime? SentAt { get; set; }

    public string? Status { get; set; }

    public string? ErrorMessage { get; set; }

    public int? RetryCount { get; set; }

    public long? UserId { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual EmailTemplate? Template { get; set; }

    public virtual ApplicationUser? User { get; set; }
}
