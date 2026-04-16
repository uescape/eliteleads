using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class OutboundCredential
{
    public long CredentialId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string ServiceName { get; set; } = null!;
    public string CredentialJson { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
}
