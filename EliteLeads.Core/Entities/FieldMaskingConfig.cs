using System;

namespace EliteLeads.Domain.Entities;

public partial class FieldMaskingConfig
{
    public long ConfigId { get; set; }
    public string EntityName { get; set; } = null!;    // e.g. "Lead"
    public string FieldName { get; set; } = null!;     // e.g. "Email"
    public string MaskingFormat { get; set; } = null!; // Partial / Full / Custom
    public string? MaskPattern { get; set; }           // e.g. "***@***.com"
    public string AppliesToPlans { get; set; } = null!;// e.g. "Free,Pro"
    public bool IsActive { get; set; } = true;
    public long? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public virtual ApplicationUser? UpdatedByNavigation { get; set; }
}
