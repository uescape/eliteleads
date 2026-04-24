using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Identifies potential duplicate leads within an incoming CSV dataset and
/// against the existing database records.
/// </summary>
public interface IDuplicateDetectionService
{
    /// <summary>
    /// Scans the supplied list of raw CSV rows and the database to identify
    /// duplicate candidates based on email, phone, company+name, or external ID.
    /// </summary>
    /// <param name="agencyId">Optional agency scope for multi-tenant isolation.</param>
    /// <param name="userId">ID of the requesting user.</param>
    /// <param name="rows">
    /// Parsed CSV rows as dictionaries keyed by original column name.
    /// </param>
    /// <returns>A result object listing every potential duplicate found.</returns>
    Task<DuplicateDetectionResultDto> FindDuplicatesAsync(
        long? agencyId,
        long userId,
        IReadOnlyList<Dictionary<string, string>> rows);

    /// <summary>
    /// Merges non-empty field values from the source lead into the target lead.
    /// The source lead is soft-deleted after merging.
    /// </summary>
    /// <param name="agencyId">Optional agency scope.</param>
    /// <param name="userId">ID of the user performing the merge.</param>
    /// <param name="sourceLeadId">Lead whose data will be merged (then deleted).</param>
    /// <param name="targetLeadId">Lead that receives the merged data.</param>
    Task MergeLeadsAsync(long? agencyId, long userId, long sourceLeadId, long targetLeadId);

    /// <summary>
    /// Applies the caller's chosen duplicate resolution strategy for a single
    /// incoming CSV row against the matched existing lead.
    /// </summary>
    /// <param name="agencyId">Optional agency scope.</param>
    /// <param name="userId">ID of the user performing the resolution.</param>
    /// <param name="incomingRow">The raw CSV row dictionary.</param>
    /// <param name="existingLeadId">The database lead ID that was matched.</param>
    /// <param name="strategy">Skip, Replace, or Merge.</param>
    Task ResolveConflictAsync(
        long? agencyId,
        long userId,
        Dictionary<string, string> incomingRow,
        long existingLeadId,
        DuplicateStrategy strategy);
}
