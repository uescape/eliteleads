using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class Menu
{
    public long MenuId { get; set; }

    public string MenuName { get; set; } = null!;

    public string? MenuPath { get; set; }

    public long? ParentMenuId { get; set; }

    public int? DisplayOrder { get; set; }

    public string? Description { get; set; }

    public string? Icon { get; set; }

    public string? Permissions { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ICollection<Menu> InverseParentMenu { get; set; } = new List<Menu>();

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual Menu? ParentMenu { get; set; }

    public virtual ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();
}
