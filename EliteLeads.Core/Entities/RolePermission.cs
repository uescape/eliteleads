// EliteLeads.Core/Entities/RolePermission.cs
namespace EliteLeads.Domain.Entities;

public class RolePermission
{
    public long RolePermissionId { get; set; }
    public long RoleId { get; set; }
    public string Permission { get; set; } = "";
    public DateTime? GrantedAt { get; set; }

    public virtual ApplicationRole Role { get; set; } = null!;
}
