namespace EliteLeads.Common.Models;

public class TokenBudgetSettings
{
    public bool EnabledByDefault { get; set; } = true;
    public int DefaultMonthlyTokens { get; set; } = 100000;
    public int AlertAtPercentage { get; set; } = 80;
}
