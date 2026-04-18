using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

/// <summary>
/// Tracks CSV import operations for audit and retry purposes.
/// </summary>
public partial class ImportLog
{
    public long ImportId { get; set; }

    public long UserId { get; set; }

    public string ImportType { get; set; } = null!;

    public string? FileName { get; set; }

    public int? TotalRecords { get; set; }

    public int? SuccessfulRecords { get; set; }

    public int? FailedRecords { get; set; }

    public string? Errors { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? ImportTime { get; set; }

    public string? Status { get; set; }

    /// <summary>
    /// Optional agency ID for multi-tenancy support.
    /// </summary>
    public long? AgencyId { get; set; }

    /// <summary>
    /// File path where the CSV is stored for retry purposes.
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Optional column mapping ID (SourceMapping) used during import.
    /// </summary>
    public long? ColumnMapId { get; set; }

    /// <summary>
    /// Soft delete flag.
    /// </summary>
    public bool? IsDeleted { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ApplicationUser User { get; set; } = null!;

    /// <summary>
    /// Reference to the Agency for multi-tenancy.
    /// </summary>
    public virtual Agency? Agency { get; set; }

    /// <summary>
    /// Reference to the SourceMapping (CSV profile) used.
    /// </summary>
    public virtual SourceMapping? ColumnMap { get; set; }
}
