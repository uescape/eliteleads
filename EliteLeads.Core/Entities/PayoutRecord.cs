namespace EliteLeads.Domain.Entities;

public class PayoutRecord
{
    public long PayoutId { get; set; }
    public long? AgencyId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "Pending";   // Pending | Processing | Completed | Failed
    public string Period { get; set; } = string.Empty; // e.g., "May 2026"
    public string Method { get; set; } = string.Empty; // e.g., "Bank Transfer"
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public virtual Agency? Agency { get; set; }
}
