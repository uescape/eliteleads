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
