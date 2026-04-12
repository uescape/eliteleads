// EliteLeads.Core/Entities/UserMenu.cs
namespace EliteLeads.Domain.Entities;

public class UserMenu
{
    public long UserMenuId { get; set; }
    public long UserId { get; set; }
    public long MenuId { get; set; }
    public bool IsGranted { get; set; }
    public DateTime? GrantedAt { get; set; }
    public long? GrantedBy { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Menu Menu { get; set; } = null!;
    public virtual ApplicationUser? GrantedByNavigation { get; set; }
}
