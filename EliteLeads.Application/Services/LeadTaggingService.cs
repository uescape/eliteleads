using System.Text.Json;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Applies automatic tags and source detection to a newly created lead.
/// Tags are stored in the <c>CustomFields</c> JSON under the "Tags" key
/// (comma-separated string, consistent with existing custom fields approach).
/// </summary>
public class LeadTaggingService : ILeadTaggingService
{
    private readonly EliteLeadsDbContext _context;
    private readonly ISourceDetectionService _detectionService;
    private readonly ILogger<LeadTaggingService> _logger;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public LeadTaggingService(
        EliteLeadsDbContext context,
        ISourceDetectionService detectionService,
        ILogger<LeadTaggingService> logger)
    {
        _context          = context          ?? throw new ArgumentNullException(nameof(context));
        _detectionService = detectionService ?? throw new ArgumentNullException(nameof(detectionService));
        _logger           = logger           ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<TaggingResultDto> AutoTagLeadAsync(
        Lead lead, string importType, long? agencyId)
    {
        var result = new TaggingResultDto { LeadId = lead.LeadId };

        // ── Source Detection ────────────────────────────────────────────────
        DetectionResultDto detection;
        try
        {
            detection = await _detectionService.DetectSourceAsync(lead, agencyId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Source detection failed for LeadId={LeadId}. Tagging will proceed without source.",
                lead.LeadId);
            detection = new DetectionResultDto { Confidence = 0 };
        }

        result.DetectedSourceMappingId = detection.MappingId;
        result.DetectionConfidence     = detection.Confidence;

        // If we detected a source with confidence > 0 and the lead has no source set,
        // assign the detected source's TargetId (the Lookup SourceId).
        if (detection.IsMatch && lead.SourceId == null)
        {
            var mapping = await _context.SourceMappings
                .AsNoTracking()
                .Where(sm => sm.MappingId == detection.MappingId)
                .Select(sm => new { sm.TargetId, sm.Name })
                .FirstOrDefaultAsync();

            if (mapping?.TargetId is not null)
            {
                lead.SourceId = mapping.TargetId;
                _logger.LogInformation(
                    "Auto-detected source for LeadId={LeadId}: MappingId={MappingId} " +
                    "SourceId={SourceId} Confidence={Confidence:F2}",
                    lead.LeadId, detection.MappingId, mapping.TargetId, detection.Confidence);
            }
        }

        // ── Tag Building ────────────────────────────────────────────────────
        var existingTags = ParseTags(lead.CustomFields);

        var newTags = new List<string>();

        // Import type tag (API / CSV / Webhook)
        var importTag = $"import:{importType.ToLowerInvariant()}";
        if (!existingTags.Contains(importTag, StringComparer.OrdinalIgnoreCase))
            newTags.Add(importTag);

        // Source name tag (from detection result)
        if (!string.IsNullOrWhiteSpace(detection.MappingName))
        {
            var sourceTag = $"source:{Slugify(detection.MappingName)}";
            if (!existingTags.Contains(sourceTag, StringComparer.OrdinalIgnoreCase))
                newTags.Add(sourceTag);
        }

        // Date-based tag: month the lead was created
        var dateTag = $"month:{DateTime.UtcNow:yyyy-MM}";
        if (!existingTags.Contains(dateTag, StringComparer.OrdinalIgnoreCase))
            newTags.Add(dateTag);

        if (newTags.Count > 0)
        {
            existingTags.AddRange(newTags);
            lead.CustomFields = MergeTags(lead.CustomFields, existingTags);
            result.TagsApplied = newTags;

            _logger.LogDebug(
                "Auto-tagged LeadId={LeadId} with tags: {Tags}",
                lead.LeadId, string.Join(", ", newTags));
        }

        // Persist changes to this lead entity (caller's DbContext tracks it)
        await _context.SaveChangesAsync();

        return result;
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private static List<string> ParseTags(string? customFieldsJson)
    {
        if (string.IsNullOrWhiteSpace(customFieldsJson))
            return new List<string>();

        try
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(customFieldsJson, JsonOpts);
            if (dict is not null && dict.TryGetValue("Tags", out var rawTags))
            {
                return rawTags
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();
            }
        }
        catch { /* ignore */ }

        return new List<string>();
    }

    private static string MergeTags(string? customFieldsJson, List<string> tags)
    {
        Dictionary<string, string> dict;
        try
        {
            dict = string.IsNullOrWhiteSpace(customFieldsJson)
                ? new Dictionary<string, string>()
                : JsonSerializer.Deserialize<Dictionary<string, string>>(customFieldsJson, JsonOpts)
                  ?? new Dictionary<string, string>();
        }
        catch
        {
            dict = new Dictionary<string, string>();
        }

        dict["Tags"] = string.Join(",", tags.Distinct(StringComparer.OrdinalIgnoreCase));
        return JsonSerializer.Serialize(dict, JsonOpts);
    }

    private static string Slugify(string text) =>
        System.Text.RegularExpressions.Regex
            .Replace(text.ToLowerInvariant(), @"[^a-z0-9]+", "-")
            .Trim('-');
}
