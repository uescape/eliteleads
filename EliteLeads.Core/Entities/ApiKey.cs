using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class ApiKey
{
    public long ApiKeyId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string KeyName { get; set; } = null!;
    public string KeyPrefix { get; set; } = null!;
    public string KeyHash { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
}
