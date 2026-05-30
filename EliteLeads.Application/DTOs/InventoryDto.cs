namespace EliteLeads.Application.DTOs;

public class InventoryLogEntryDto
{
    public string EntryId { get; set; } = string.Empty;        // "acq-123", "imp-456", "add-789"
    public string Type { get; set; } = string.Empty;           // "Acquired" | "Imported" | "Added"
    public string? LeadName { get; set; }               // Masked: "J. Smith"
    public string? Title { get; set; }
    public string? CompanyName { get; set; }
    public string? FileName { get; set; }               // Imported only
    public int? TotalRecords { get; set; }              // Imported only
    public int? SuccessfulRecords { get; set; }         // Imported only
    public int? FailedRecords { get; set; }             // Imported only
    public string PerformedByName { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public long? CreditsSpent { get; set; }             // Acquired only
}

public class InventoryLogsPagedDto
{
    public List<InventoryLogEntryDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class LeadMapCountryDto
{
    public string Country { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class LeadMapDataDto
{
    public int TotalLeads { get; set; }
    public int LeadsWithLocation { get; set; }
    public List<LeadMapCountryDto> ByCountry { get; set; } = new();
}
