namespace EliteLeads.Application.DTOs;

public class PayoutRecordDto
{
    public long PayoutId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string? ProcessedAt { get; set; }
}

public class PayoutRecordsPagedDto
{
    public List<PayoutRecordDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
