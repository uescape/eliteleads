using EliteLeads.Application.DTOs;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Evaluates configured detection rules against lead field values to determine
/// which source mapping best matches the lead.
/// </summary>
public interface ISourceDetectionService
{
    // ── Rule CRUD ──────────────────────────────────────────────────────────

    Task<List<SourceDetectionRuleResponseDto>> GetRulesAsync(long mappingId, long? agencyId);

    Task<SourceDetectionRuleResponseDto> CreateRuleAsync(
        CreateSourceDetectionRuleDto dto, long? agencyId);

    Task<SourceDetectionRuleResponseDto?> UpdateRuleAsync(
        long ruleId, UpdateSourceDetectionRuleDto dto, long? agencyId);

    Task<bool> DeleteRuleAsync(long ruleId, long? agencyId);

    // ── Detection ─────────────────────────────────────────────────────────

    /// <summary>
    /// Detects the best-matching source mapping for the given lead.
    /// Evaluates active rules in ascending priority order. Returns the
    /// first 100%-confidence match or the highest partial match if no
    /// exact match is found. Returns a result with <c>Confidence = 0</c>
    /// and no <c>MappingId</c> if no rule matches.
    /// </summary>
    Task<DetectionResultDto> DetectSourceAsync(Lead lead, long? agencyId);

    /// <summary>
    /// Same as <see cref="DetectSourceAsync"/> but works from a dictionary
    /// of field values (useful for CSV row or test payloads).
    /// </summary>
    Task<DetectionResultDto> DetectSourceFromFieldsAsync(
        Dictionary<string, string?> fields, long? agencyId);
}
