using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class WebhookConfig
{
    public long WebhookId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string Url { get; set; } = null!;
    public string EventTypes { get; set; } = null!;
    public string? Secret { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ICollection<WebhookLog> Logs { get; set; } = new List<WebhookLog>();
}
