namespace EliteLeads.Application.DTOs;

public class AgencySettingsDto
{
    public long AgencyId { get; set; }
    public string AgencyName { get; set; } = string.Empty;
    public string? SubscriptionStatus { get; set; }
    public string? PlanName { get; set; }
    public int TotalMembers { get; set; }
    public int MaxUsers { get; set; }
}

public class UpdateAgencySettingsDto
{
    public string? AgencyName { get; set; }
}

public class AddAgencyMemberDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Viewer";
}

public class ToggleMemberStatusDto
{
    public bool IsActive { get; set; }
}

public class CommissionSummaryDto
{
    public long TotalEarned { get; set; }
    public long TotalSpent { get; set; }
    public long TotalAdjustments { get; set; }
    public long NetCredits { get; set; }
    public int TransactionCount { get; set; }
}

public class CommissionTransactionDto
{
    public long TransactionId { get; set; }
    public string Type { get; set; } = string.Empty;
    public long Credits { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? PerformedByName { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public class CommissionTransactionsPagedDto
{
    public List<CommissionTransactionDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
