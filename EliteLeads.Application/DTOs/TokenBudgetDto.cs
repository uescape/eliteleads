namespace EliteLeads.Application.DTOs;

public class TokenBudgetDto
{
    public long AgencyId { get; set; }
    public long UserId { get; set; }
    public int YearMonth { get; set; }  // 202604
    public int AllocatedTokens { get; set; }
    public int UsedTokens { get; set; }
    public int RemainingTokens => AllocatedTokens - UsedTokens;
    public int AlertThreshold { get; set; }  // 80
    public bool IsAlerted { get; set; }
}
