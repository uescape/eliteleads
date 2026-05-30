using System;

namespace EliteLeads.Domain.Entities;

public class AuditLog
{
    public long LogId { get; set; }
    public long? AgencyId { get; set; }
    public long? UserId { get; set; }
    public string EntityType { get; set; } = string.Empty;   // Lead | User | Campaign | Agency | ApiKey | Webhook
    public string? EntityId { get; set; }
    public string Action { get; set; } = string.Empty;       // Created | Updated | Deleted | Login | Exported | Configured
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser? User { get; set; }
}
