using System;

namespace EliteLeads.Domain.Entities;

public partial class MarketplaceConfig
{
    public long ConfigId { get; set; }
    public int CreditsEarnedPerPublish { get; set; } = 3;
    public int QuotaBoostPerPublish { get; set; } = 2;
    public int CostToAcquireLead { get; set; } = 5;
    public decimal MinContributionRatio { get; set; } = 0;
    public bool IsMarketplaceEnabled { get; set; } = true;
    public long? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser? UpdatedByNavigation { get; set; }
}
