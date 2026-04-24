namespace EliteLeads.Application.DTOs;

/// <summary>
/// Full job record returned by GET /api/import/jobs/{id}.
/// </summary>
public class ImportJobDto
{
    public long ImportJobId { get; set; }
    public string FileName { get; set; } = string.Empty;

    /// <summary>Queued | Running | Completed | Failed | Cancelled</summary>
    public string Status { get; set; } = string.Empty;

    public int TotalRows { get; set; }
    public int ProcessedRows { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public int DuplicateCount { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Computed progress 0–100.</summary>
    public int PercentComplete => TotalRows > 0
        ? (int)Math.Round((double)ProcessedRows / TotalRows * 100)
        : 0;

    /// <summary>Elapsed seconds since the job started processing.</summary>
    public double? ElapsedSeconds => StartedAt.HasValue
        ? (CompletedAt ?? DateTime.UtcNow).Subtract(StartedAt.Value).TotalSeconds
        : null;

    /// <summary>Estimated seconds remaining based on current throughput.</summary>
    public double? EtaSeconds
    {
        get
        {
            if (!StartedAt.HasValue || ProcessedRows <= 0 || TotalRows <= ProcessedRows)
                return null;

            var elapsed = (DateTime.UtcNow - StartedAt.Value).TotalSeconds;
            var rowsRemaining = TotalRows - ProcessedRows;
            var rate = ProcessedRows / elapsed;        // rows/second
            return rate > 0 ? rowsRemaining / rate : null;
        }
    }
}

/// <summary>
/// Lightweight status snapshot returned when polling job progress.
/// </summary>
public class ImportJobStatusDto
{
    public long ImportJobId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int PercentComplete { get; set; }
    public int ProcessedRows { get; set; }
    public int TotalRows { get; set; }
    public double? EtaSeconds { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Returned immediately when a large file is accepted for async processing.
/// </summary>
public class AsyncImportAcceptedDto
{
    public long ImportJobId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public string Message { get; set; } = string.Empty;
    public string PollUrl { get; set; } = string.Empty;
}
