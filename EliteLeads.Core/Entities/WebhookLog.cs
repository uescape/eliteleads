using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class WebhookLog
{
    public long LogId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string Direction { get; set; } = null!;
    public string EventType { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public int? StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? WebhookConfigId { get; set; }

    public virtual WebhookConfig? WebhookConfig { get; set; }
    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
}
