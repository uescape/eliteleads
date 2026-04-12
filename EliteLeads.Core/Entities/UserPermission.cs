// EliteLeads.Core/Entities/UserPermission.cs
namespace EliteLeads.Domain.Entities;

public class UserPermission
{
    public long UserPermissionId { get; set; }
    public long UserId { get; set; }
    public string Permission { get; set; } = "";
    public bool IsGranted { get; set; }
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ApplicationUser? GrantedByNavigation { get; set; }
}
