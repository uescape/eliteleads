using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class ApplicationRole : IdentityRole<long>
{
    public long RoleId { get; set; }

    public string RoleName { get; set; }

    public string? Description { get; set; }

    public string? Permissions { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
