namespace EliteLeads.Application.DTOs;

public class MenuItemDto
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = string.Empty;
    public string? MenuPath { get; set; }
    public long? ParentMenuId { get; set; }
    public int DisplayOrder { get; set; }
    public string? Icon { get; set; }
    public List<MenuItemDto> Children { get; set; } = new();
}

public class RoleDto
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
}

public class RoleMenuAssignmentDto
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public List<long> AssignedMenuIds { get; set; } = new();
}

public class UpdateRoleMenusDto
{
    public List<long> MenuIds { get; set; } = new();
}

public class UserMenuAssignmentDto
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = "";
    public string? MenuPath { get; set; }
    public long? ParentMenuId { get; set; }
    public int DisplayOrder { get; set; }
    public bool RoleGranted { get; set; }
    public bool? UserOverride { get; set; }   // null = no override, true = granted, false = revoked
    public bool EffectiveAccess { get; set; }
}

public class UpdateUserMenuOverridesDto
{
    // menuId → true (grant) | false (revoke) | null (clear override)
    public Dictionary<long, bool?> Overrides { get; set; } = new();
}
