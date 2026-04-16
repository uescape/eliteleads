using System;

namespace EliteLeads.Domain.Entities;

public class TokenUsageLog
{
    public long TokenUsageLogId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string OperationType { get; set; } = null!;  // e.g., "enrich", "map", "validate"
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int CachedTokens { get; set; }
    public int TotalTokens => InputTokens + OutputTokens;
    public decimal TotalCost { get; set; }  // Calculate at API call time
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }  // For failed calls
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public virtual Agency? Agency { get; set; }
    public virtual ApplicationUser User { get; set; } = null!;
}
