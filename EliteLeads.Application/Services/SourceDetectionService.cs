using System.Text.RegularExpressions;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Enums;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Evaluates <see cref="SourceDetectionRule"/> records against lead field values
/// using a priority-ordered approach:
/// <list type="number">
///   <item>Rules are fetched ordered by <c>Priority ASC, SourceDetectionRuleId ASC</c>.</item>
///   <item>The first rule that produces a 1.0 confidence match short-circuits evaluation.</item>
///   <item>If no exact match is found the highest partial match is returned.</item>
///   <item>Returns <c>Confidence = 0, MappingId = null</c> when nothing matches.</item>
/// </list>
/// </summary>
public class SourceDetectionService : ISourceDetectionService
{
    private readonly EliteLeadsDbContext _context;
    private readonly ICacheService _cache;
    private readonly ILogger<SourceDetectionService> _logger;

    private static readonly TimeSpan RuleCacheTtl = TimeSpan.FromMinutes(5);

    public SourceDetectionService(
        EliteLeadsDbContext context,
        ICacheService cache,
        ILogger<SourceDetectionService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _cache   = cache   ?? throw new ArgumentNullException(nameof(cache));
        _logger  = logger  ?? throw new ArgumentNullException(nameof(logger));
    }

    // ── Rule CRUD ──────────────────────────────────────────────────────────────

    public async Task<List<SourceDetectionRuleResponseDto>> GetRulesAsync(
        long mappingId, long? agencyId)
    {
        var rules = await _context.SourceDetectionRules
            .AsNoTracking()
            .Where(r => r.MappingId == mappingId
                     && (agencyId == null || r.AgencyId == agencyId))
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.SourceDetectionRuleId)
            .ToListAsync();

        return rules.Select(MapToDto).ToList();
    }

    public async Task<SourceDetectionRuleResponseDto> CreateRuleAsync(
        CreateSourceDetectionRuleDto dto, long? agencyId)
    {
        // Verify the parent mapping belongs to this agency
        var mappingExists = await _context.SourceMappings
            .AsNoTracking()
            .AnyAsync(sm => sm.MappingId == dto.MappingId
                         && (agencyId == null || sm.AgencyId == agencyId));

        if (!mappingExists)
            throw new InvalidOperationException(
                $"Source mapping {dto.MappingId} not found for this agency.");

        var rule = new SourceDetectionRule
        {
            MappingId = dto.MappingId,
            AgencyId  = agencyId,
            RuleType  = Enum.Parse<DetectionRuleType>(dto.RuleType),
            FieldName = dto.FieldName,
            Operator  = Enum.Parse<DetectionOperator>(dto.Operator),
            Value     = dto.Value,
            Priority  = dto.Priority,
            IsActive  = dto.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.SourceDetectionRules.Add(rule);
        await _context.SaveChangesAsync();

        await InvalidateRuleCache(dto.MappingId, agencyId);

        _logger.LogInformation(
            "SourceDetectionRule created. RuleId={RuleId} MappingId={MappingId} Agency={AgencyId}",
            rule.SourceDetectionRuleId, rule.MappingId, agencyId);

        return MapToDto(rule);
    }

    public async Task<SourceDetectionRuleResponseDto?> UpdateRuleAsync(
        long ruleId, UpdateSourceDetectionRuleDto dto, long? agencyId)
    {
        var rule = await _context.SourceDetectionRules
            .FirstOrDefaultAsync(r => r.SourceDetectionRuleId == ruleId
                                   && (agencyId == null || r.AgencyId == agencyId));

        if (rule is null) return null;

        rule.RuleType  = Enum.Parse<DetectionRuleType>(dto.RuleType);
        rule.FieldName = dto.FieldName;
        rule.Operator  = Enum.Parse<DetectionOperator>(dto.Operator);
        rule.Value     = dto.Value;
        rule.Priority  = dto.Priority;
        rule.IsActive  = dto.IsActive;
        rule.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await InvalidateRuleCache(rule.MappingId, agencyId);

        return MapToDto(rule);
    }

    public async Task<bool> DeleteRuleAsync(long ruleId, long? agencyId)
    {
        var rule = await _context.SourceDetectionRules
            .FirstOrDefaultAsync(r => r.SourceDetectionRuleId == ruleId
                                   && (agencyId == null || r.AgencyId == agencyId));

        if (rule is null) return false;

        _context.SourceDetectionRules.Remove(rule);
        await _context.SaveChangesAsync();
        await InvalidateRuleCache(rule.MappingId, agencyId);

        return true;
    }

    // ── Detection ──────────────────────────────────────────────────────────────

    public async Task<DetectionResultDto> DetectSourceAsync(Lead lead, long? agencyId)
    {
        var fields = BuildFieldDictionary(lead);
        return await DetectSourceFromFieldsAsync(fields, agencyId);
    }

    public async Task<DetectionResultDto> DetectSourceFromFieldsAsync(
        Dictionary<string, string?> fields, long? agencyId)
    {
        var rules = await GetActiveRulesFromCacheAsync(agencyId);

        DetectionResultDto? bestMatch = null;

        foreach (var rule in rules)
        {
            var fieldValue = GetFieldValue(fields, rule.FieldName);
            if (fieldValue is null) continue;

            var confidence = EvaluateRule(rule, fieldValue);
            if (confidence <= 0) continue;

            _logger.LogDebug(
                "Rule {RuleId} (MappingId={MappingId}) matched field '{Field}' " +
                "with confidence {Conf:F2}",
                rule.SourceDetectionRuleId, rule.MappingId, rule.FieldName, confidence);

            if (confidence >= 1.0)
            {
                // Perfect match — short-circuit
                return new DetectionResultDto
                {
                    MappingId    = rule.MappingId,
                    MappingName  = rule.SourceMapping?.Name,
                    Confidence   = 1.0,
                    MatchedRuleId = rule.SourceDetectionRuleId
                };
            }

            if (bestMatch is null || confidence > bestMatch.Confidence)
            {
                bestMatch = new DetectionResultDto
                {
                    MappingId    = rule.MappingId,
                    MappingName  = rule.SourceMapping?.Name,
                    Confidence   = confidence,
                    MatchedRuleId = rule.SourceDetectionRuleId
                };
            }
        }

        return bestMatch ?? new DetectionResultDto { Confidence = 0 };
    }

    // ── Private Helpers ────────────────────────────────────────────────────────

    /// <summary>
    /// Evaluates a single rule against a field value.
    /// Returns a confidence score in [0, 1]. 0 = no match, 1 = exact match.
    /// </summary>
    private static double EvaluateRule(SourceDetectionRule rule, string fieldValue)
    {
        try
        {
            return rule.Operator switch
            {
                DetectionOperator.Equals =>
                    string.Equals(fieldValue, rule.Value, StringComparison.OrdinalIgnoreCase)
                        ? 1.0 : 0.0,

                DetectionOperator.Contains =>
                    fieldValue.Contains(rule.Value, StringComparison.OrdinalIgnoreCase)
                        ? 0.9 : 0.0,

                DetectionOperator.StartsWith =>
                    fieldValue.StartsWith(rule.Value, StringComparison.OrdinalIgnoreCase)
                        ? 0.85 : 0.0,

                DetectionOperator.RegexMatch =>
                    Regex.IsMatch(fieldValue, rule.Value, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                        ? 1.0 : 0.0,

                _ => 0.0
            };
        }
        catch (RegexParseException ex)
        {
            // Invalid regex stored in rule — treat as no match and log
            _ = ex; // used only in debug
            return 0.0;
        }
    }

    private static Dictionary<string, string?> BuildFieldDictionary(Lead lead)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Email"]   = lead.Email,
            ["Phone"]   = lead.Phone,
            ["Company"] = null,   // Lead.CompanyId is a FK; caller enriches if needed
            ["Notes"]   = lead.Notes
        };

        // Merge any top-level string keys from CustomFields JSON
        if (!string.IsNullOrWhiteSpace(lead.CustomFields))
        {
            try
            {
                var custom = System.Text.Json.JsonSerializer
                    .Deserialize<Dictionary<string, string>>(lead.CustomFields);
                if (custom is not null)
                {
                    foreach (var (k, v) in custom)
                        dict[k] = v;
                }
            }
            catch { /* ignore malformed JSON */ }
        }

        return dict;
    }

    private static string? GetFieldValue(Dictionary<string, string?> fields, string fieldName)
    {
        fields.TryGetValue(fieldName, out var value);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private async Task<List<SourceDetectionRule>> GetActiveRulesFromCacheAsync(long? agencyId)
    {
        var cacheKey = agencyId.HasValue
            ? $"agency:{agencyId}:source-rules"
            : "source-rules:global";

        var cached = await _cache.GetAsync<List<SourceDetectionRule>>(cacheKey);
        if (cached is not null) return cached;

        var rules = await _context.SourceDetectionRules
            .AsNoTracking()
            .Include(r => r.SourceMapping)
            .Where(r => r.IsActive
                     && (agencyId == null || r.AgencyId == agencyId))
            .OrderBy(r => r.Priority)
            .ThenBy(r => r.SourceDetectionRuleId)
            .ToListAsync();

        await _cache.SetAsync(cacheKey, rules, RuleCacheTtl);
        return rules;
    }

    private async Task InvalidateRuleCache(long mappingId, long? agencyId)
    {
        if (agencyId.HasValue)
            await _cache.DeleteAsync($"agency:{agencyId}:source-rules");
        else
            await _cache.DeleteAsync("source-rules:global");

        // Also clear the sources list so it reflects new rule state
        if (agencyId.HasValue)
            await _cache.DeleteAsync($"agency:{agencyId}:sources");
    }

    private static SourceDetectionRuleResponseDto MapToDto(SourceDetectionRule r) =>
        new()
        {
            SourceDetectionRuleId = r.SourceDetectionRuleId,
            MappingId  = r.MappingId,
            AgencyId   = r.AgencyId,
            RuleType   = r.RuleType.ToString(),
            FieldName  = r.FieldName,
            Operator   = r.Operator.ToString(),
            Value      = r.Value,
            Priority   = r.Priority,
            IsActive   = r.IsActive,
            CreatedAt  = r.CreatedAt,
            UpdatedAt  = r.UpdatedAt
        };
}
