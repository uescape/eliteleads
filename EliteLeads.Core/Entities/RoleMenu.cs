using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class RoleMenu
{
    public long RoleId { get; set; }

    public long MenuId { get; set; }

    public DateTime? GrantedAt { get; set; }

    public long? GrantedBy { get; set; }

    public virtual ApplicationUser? GrantedByNavigation { get; set; }

    public virtual Menu Menu { get; set; } = null!;

    public virtual ApplicationRole Role { get; set; } = null!;
}
