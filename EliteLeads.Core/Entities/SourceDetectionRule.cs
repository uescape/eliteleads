using EliteLeads.Domain.Enums;

namespace EliteLeads.Domain.Entities;

/// <summary>
/// A rule that determines whether an incoming lead matches a particular SourceMapping.
/// Rules are evaluated in ascending Priority order; the first 100%-confidence match wins.
/// </summary>
public class SourceDetectionRule
{
    public long SourceDetectionRuleId { get; set; }

    /// <summary>FK to SourceMappings.MappingId (the mapping this rule belongs to).</summary>
    public long MappingId { get; set; }

    public long? AgencyId { get; set; }

    /// <summary>Approach used to evaluate the rule (FieldMatch / PatternMatch / CustomScript).</summary>
    public DetectionRuleType RuleType { get; set; }

    /// <summary>Lead field to inspect: Email, Phone, Company, Notes, Custom.</summary>
    public string FieldName { get; set; } = null!;

    /// <summary>How the field value is compared to <see cref="Value"/>.</summary>
    public DetectionOperator Operator { get; set; }

    /// <summary>Pattern or exact string to match against the field value.</summary>
    public string Value { get; set; } = null!;

    /// <summary>Lower number = evaluated first. Ties are broken by RuleId.</summary>
    public int Priority { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public virtual SourceMapping SourceMapping { get; set; } = null!;

    public virtual Agency? Agency { get; set; }
}
