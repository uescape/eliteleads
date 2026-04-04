using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class Agency
{
    public long AgencyId { get; set; }
    public string AgencyName { get; set; } = null!;
    public long OwnerUserId { get; set; }
    public long? SubscriptionPlanId { get; set; }
    public string? SubscriptionStatus { get; set; }   // Active / Expired / Trial
    public DateTime? SubscriptionStart { get; set; }
    public DateTime? SubscriptionEnd { get; set; }
    public int MaxUsers { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser Owner { get; set; } = null!;
    public virtual SubscriptionPlan? SubscriptionPlan { get; set; }
    public virtual ICollection<ApplicationUser> Members { get; set; } = new List<ApplicationUser>();
    public virtual ICollection<LeadAcquisition> AcquiredLeads { get; set; } = new List<LeadAcquisition>();
    public virtual ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
    public virtual ICollection<LeadCreditTransaction> CreditTransactions { get; set; } = new List<LeadCreditTransaction>();
}
