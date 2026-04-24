namespace EliteLeads.Application.DTOs;

/// <summary>
/// Overall result returned by the duplicate-detection pass.
/// </summary>
public class DuplicateDetectionResultDto
{
    /// <summary>Total number of potential duplicates found.</summary>
    public int TotalDuplicates { get; set; }

    /// <summary>Detailed list of each duplicate match.</summary>
    public List<DuplicateMatchDto> Matches { get; set; } = new();
}

/// <summary>
/// Describes one duplicate candidate identified during import.
/// </summary>
public class DuplicateMatchDto
{
    /// <summary>
    /// Reason code: EmailMatch | PhoneMatch | CompanyNameMatch | ExternalIdMatch
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Human-readable description of the match.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>1-based row number of the incoming CSV row.</summary>
    public int IncomingRowNumber { get; set; }

    /// <summary>Key value that caused the match (e.g. the email address).</summary>
    public string MatchedValue { get; set; } = string.Empty;

    /// <summary>Database lead ID that was matched.</summary>
    public long? ExistingLeadId { get; set; }

    /// <summary>Suggested merge strategy: Skip | Replace | Merge</summary>
    public string SuggestedStrategy { get; set; } = "Skip";
}

/// <summary>
/// Import-time duplicate resolution strategy chosen by the caller.
/// </summary>
public enum DuplicateStrategy
{
    /// <summary>Do not import this row.</summary>
    Skip = 0,

    /// <summary>Overwrite the existing lead with the incoming data.</summary>
    Replace = 1,

    /// <summary>Merge non-empty fields from the incoming row into the existing lead.</summary>
    Merge = 2
}
