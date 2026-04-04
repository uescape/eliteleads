using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class SubscriptionPlan
{
    public long PlanId { get; set; }
    public string PlanName { get; set; } = null!;           // Free / Pro / Team
    public decimal PriceMonthly { get; set; }
    public int MaxLeads { get; set; }                       // -1 = unlimited
    public int MaxUsers { get; set; }                       // -1 = unlimited
    public string QuotaResetType { get; set; } = null!;     // Lifetime / Monthly
    public bool CanUsePipeline { get; set; }
    public bool CanUseActivityLog { get; set; }
    public bool CanExportData { get; set; }
    public bool CanManageCampaigns { get; set; }
    public bool CanUseRbac { get; set; }
    public bool CanBypassMasking { get; set; }
    public bool CanAccessMarketplace { get; set; }
    public bool IsActive { get; set; }
    public long? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser? UpdatedByNavigation { get; set; }
    public virtual ICollection<Agency> Agencies { get; set; } = new List<Agency>();
    public virtual ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
}
