using System;

namespace EliteLeads.Domain.Entities;

public partial class LeadCreditTransaction
{
    public long TransactionId { get; set; }
    public long? AgencyId { get; set; }
    public long? UserId { get; set; }
    public string Type { get; set; } = null!;      // Earned / Spent / Adjusted
    public long Credits { get; set; }               // positive = earn, negative = spend
    public string Reason { get; set; } = null!;
    // PublishedLead / AcquiredLead / AdminAdjustment / QuotaBoost
    public long? RelatedLeadId { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser? User { get; set; }
    public virtual Lead? RelatedLead { get; set; }
    public virtual ApplicationUser? CreatedByNavigation { get; set; }
}
