using System;

namespace EliteLeads.Domain.Entities;

/// <summary>
/// Tracks the state of an asynchronous CSV import operation.
/// Small files (fewer than 1000 rows) are processed synchronously and do not
/// create an ImportJob.  Large files create one job per upload and are
/// processed in the background by Hangfire.
/// </summary>
public class ImportJob
{
    public long ImportJobId { get; set; }

    /// <summary>Owner of the import request.</summary>
    public long UserId { get; set; }

    /// <summary>Optional agency scope for multi-tenant isolation.</summary>
    public long? AgencyId { get; set; }

    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Queued | Running | Completed | Failed | Cancelled
    /// </summary>
    public string Status { get; set; } = "Queued";

    public int TotalRows { get; set; }
    public int ProcessedRows { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public int DuplicateCount { get; set; }

    /// <summary>Error message when Status == "Failed".</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Path used to reload the file for background processing.</summary>
    public string? FilePath { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Navigation
    public ApplicationUser? User { get; set; }
    public Agency? Agency { get; set; }
}
