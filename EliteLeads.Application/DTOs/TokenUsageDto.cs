namespace EliteLeads.Application.DTOs;

public class TokenUsageDto
{
    public long UserId { get; set; }
    public long? AgencyId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int CachedTokens { get; set; }
    public bool Success { get; set; }
    public DateTime CreatedAt { get; set; }

    public int TotalTokens => InputTokens + OutputTokens;
}
