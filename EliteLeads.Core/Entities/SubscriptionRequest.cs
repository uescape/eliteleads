namespace EliteLeads.Domain.Entities;

public class SubscriptionRequest
{
    public long SubscriptionRequestId { get; set; }
    public long UserId { get; set; }
    public long RequestedPlanId { get; set; }
    public string? RequestedAgencyName { get; set; }
    public string Status { get; set; } = "Pending"; // Pending / Approved / Rejected
    public string? RejectionReason { get; set; }
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual SubscriptionPlan RequestedPlan { get; set; } = null!;
    public virtual ApplicationUser? ReviewedByNavigation { get; set; }
}
