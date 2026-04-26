using EliteLeads.Application.DTOs;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Applies automatic tags to a lead based on source detection results,
/// import type, and date-based conventions.
/// </summary>
public interface ILeadTaggingService
{
    /// <summary>
    /// Runs source detection, updates <see cref="Lead.SourceId"/> if a match is
    /// found, and appends tags to <see cref="Lead.CustomFields"/> (under "Tags").
    /// Persists the changes to the database.
    /// </summary>
    Task<TaggingResultDto> AutoTagLeadAsync(Lead lead, string importType, long? agencyId);
}
