namespace EliteLeads.Application.DTOs;

public class PublishLeadResultDto
{
    public long LeadId { get; set; }
    public long CreditsEarned { get; set; }
    public int QuotaBoostApplied { get; set; }
}

public class CreditBalanceDto
{
    public long Balance { get; set; }
    public List<CreditTransactionDto> RecentTransactions { get; set; } = new();
}

public class CreditTransactionDto
{
    public long TransactionId { get; set; }
    public string Type { get; set; } = null!;
    public long Credits { get; set; }
    public string Reason { get; set; } = null!;
    public long? RelatedLeadId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MarketplaceListingsQueryDto
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? FiltersJson { get; set; }  // JSON: MarketplaceFilterDto
}

public class MarketplaceFilterDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Title { get; set; }
    public string? Company { get; set; }
    public DateTime? PublishedFrom { get; set; }
    public DateTime? PublishedTo { get; set; }
}

public class MarketplaceListingDto
{
    public long LeadId { get; set; }
    public string MaskedName { get; set; } = null!;
    public string? Title { get; set; }
    public string? CompanyName { get; set; }
    public DateTime? PublishedAt { get; set; }
    public long CostInCredits { get; set; }
    public bool IsAcquired { get; set; }
}

public class MarketplaceListingsPagedDto
{
    public List<MarketplaceListingDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
