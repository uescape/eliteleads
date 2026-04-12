// EliteLeads.Application/DTOs/PermissionDto.cs
namespace EliteLeads.Application.DTOs;

public class UserPermissionOverrideDto
{
    public string Permission { get; set; } = "";
    public bool IsGranted { get; set; }
}

public class UserEffectivePermissionsDto
{
    public long UserId { get; set; }
    public string UserName { get; set; } = "";
    public List<string> RolePermissions { get; set; } = new();
    public List<UserPermissionOverrideDto> Overrides { get; set; } = new();
    public List<string> EffectivePermissions { get; set; } = new();
}
