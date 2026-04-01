using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class EmailTemplate
{
    public long TemplateId { get; set; }

    public string TemplateName { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string Body { get; set; } = null!;

    public bool? IsHtml { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ICollection<EmailLog> EmailLogs { get; set; } = new List<EmailLog>();

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }
}
