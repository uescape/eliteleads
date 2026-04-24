using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

// ── Response ──────────────────────────────────────────────────────────────────

public class SourceDetectionRuleResponseDto
{
    public long SourceDetectionRuleId { get; set; }
    public long MappingId { get; set; }
    public long? AgencyId { get; set; }
    public string RuleType { get; set; } = null!;
    public string FieldName { get; set; } = null!;
    public string Operator { get; set; } = null!;
    public string Value { get; set; } = null!;
    public int Priority { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// ── Create ───────────────────────────────────────────────────────────────────

public class CreateSourceDetectionRuleDto
{
    [Required]
    public long MappingId { get; set; }

    [Required]
    [RegularExpression("^(FieldMatch|PatternMatch|CustomScript)$",
        ErrorMessage = "RuleType must be FieldMatch, PatternMatch, or CustomScript.")]
    public string RuleType { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string FieldName { get; set; } = null!;

    [Required]
    [RegularExpression("^(Contains|Equals|StartsWith|RegexMatch)$",
        ErrorMessage = "Operator must be Contains, Equals, StartsWith, or RegexMatch.")]
    public string Operator { get; set; } = null!;

    [Required]
    [MaxLength(500)]
    public string Value { get; set; } = null!;

    [Range(1, 9999)]
    public int Priority { get; set; } = 100;

    public bool IsActive { get; set; } = true;
}

// ── Update ───────────────────────────────────────────────────────────────────

public class UpdateSourceDetectionRuleDto
{
    [Required]
    [RegularExpression("^(FieldMatch|PatternMatch|CustomScript)$")]
    public string RuleType { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string FieldName { get; set; } = null!;

    [Required]
    [RegularExpression("^(Contains|Equals|StartsWith|RegexMatch)$")]
    public string Operator { get; set; } = null!;

    [Required]
    [MaxLength(500)]
    public string Value { get; set; } = null!;

    [Range(1, 9999)]
    public int Priority { get; set; }

    public bool IsActive { get; set; }
}

// ── Detection Result ──────────────────────────────────────────────────────────

public class DetectionResultDto
{
    /// <summary>Detected source mapping (null if no match).</summary>
    public long? MappingId { get; set; }

    public string? MappingName { get; set; }

    /// <summary>Confidence score 0.0 – 1.0. 1.0 = exact match.</summary>
    public double Confidence { get; set; }

    /// <summary>The rule that produced this result (for audit logging).</summary>
    public long? MatchedRuleId { get; set; }

    public bool IsMatch => MappingId.HasValue && Confidence > 0;
}

// ── Detection Test ─────────────────────────────────────────────────────────────

public class TestDetectionRequestDto
{
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Notes { get; set; }
    /// <summary>Free-form custom field values used in CustomScript rules.</summary>
    public Dictionary<string, string> CustomFields { get; set; } = new();
}

// ── Tagging Result ────────────────────────────────────────────────────────────

public class TaggingResultDto
{
    public long LeadId { get; set; }
    public List<string> TagsApplied { get; set; } = new();
    public long? DetectedSourceMappingId { get; set; }
    public double DetectionConfidence { get; set; }
}
