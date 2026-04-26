namespace EliteLeads.Application.DTOs;

/// <summary>
/// Response for POST /api/import/preview.
/// Contains the first 10 rows with row-level validation and summary counts.
/// </summary>
public class CsvPreviewDto
{
    /// <summary>Original file name as received from the upload.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Total rows in the CSV (excluding the header line).</summary>
    public int TotalRows { get; set; }

    /// <summary>Up to 10 sample rows with per-row validation results.</summary>
    public List<PreviewRowDto> PreviewRows { get; set; } = new();

    /// <summary>Number of rows that passed all validation rules.</summary>
    public int ValidRowCount { get; set; }

    /// <summary>Number of rows that failed at least one validation rule.</summary>
    public int InvalidRowCount { get; set; }

    /// <summary>Number of rows whose key fields already exist in the database.</summary>
    public int DuplicateCount { get; set; }

    /// <summary>Human-readable time estimate for the full import.</summary>
    public string EstimatedDuration { get; set; } = string.Empty;

    /// <summary>Column names detected in the CSV header row.</summary>
    public List<string> DetectedColumns { get; set; } = new();
}

/// <summary>
/// A single preview row returned by the CSV preview endpoint.
/// </summary>
public class PreviewRowDto
{
    /// <summary>1-based row number in the original CSV file.</summary>
    public int RowNumber { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Notes { get; set; }

    /// <summary>True when the row passes all validation rules.</summary>
    public bool IsValid { get; set; }

    /// <summary>Validation error messages for this row (empty when IsValid is true).</summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>True when a matching lead already exists in the database.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Reason for the duplicate flag (e.g. "Email match", "Phone match").</summary>
    public string? DuplicateReason { get; set; }
}
