using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Identifies potential duplicate leads within an incoming CSV dataset and
/// against existing database records.
/// All duplicate-detection queries use indexed columns (Email, Phone) to remain
/// fast even at large data volumes.
/// </summary>
public class DuplicateDetectionService : IDuplicateDetectionService
{
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<DuplicateDetectionService> _logger;

    public DuplicateDetectionService(
        EliteLeadsDbContext context,
        ILogger<DuplicateDetectionService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<DuplicateDetectionResultDto> FindDuplicatesAsync(
        long? agencyId,
        long userId,
        IReadOnlyList<Dictionary<string, string>> rows)
    {
        var result = new DuplicateDetectionResultDto();

        // Collect all non-empty emails and phones from the incoming batch for a
        // single database query instead of one query per row.
        var incomingEmails = rows
            .Select((r, i) => (Index: i, Value: GetValue(r, "Email", "email")))
            .Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .ToList();

        var incomingPhones = rows
            .Select((r, i) => (Index: i, Value: GetValue(r, "Phone", "phone")))
            .Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .ToList();

        var emailSet = incomingEmails.Select(x => x.Value!.ToLowerInvariant()).Distinct().ToList();
        var phoneSet = incomingPhones.Select(x => x.Value!).Distinct().ToList();

        // Build base query honouring multi-tenant scope.
        var baseQuery = _context.Leads
            .Where(l => l.IsDeleted != true);

        if (agencyId.HasValue)
            baseQuery = baseQuery.Where(l => l.AgencyId == agencyId);

        // ── Email duplicates ─────────────────────────────────────────────
        if (emailSet.Count > 0)
        {
            var matchedEmails = await baseQuery
                .Where(l => l.Email != null && emailSet.Contains(l.Email.ToLower()))
                .Select(l => new { l.LeadId, Email = l.Email!.ToLower() })
                .AsNoTracking()
                .ToListAsync();

            var emailLookup = matchedEmails.ToDictionary(m => m.Email, m => m.LeadId);

            foreach (var (idx, value) in incomingEmails)
            {
                if (value == null) continue;
                var key = value.ToLowerInvariant();
                if (emailLookup.TryGetValue(key, out var leadId))
                {
                    result.Matches.Add(new DuplicateMatchDto
                    {
                        Reason = "EmailMatch",
                        Description = $"Email '{value}' already exists in the database.",
                        IncomingRowNumber = idx + 1,
                        MatchedValue = value,
                        ExistingLeadId = leadId,
                        SuggestedStrategy = "Skip"
                    });
                }
            }
        }

        // ── Phone duplicates ─────────────────────────────────────────────
        if (phoneSet.Count > 0)
        {
            var matchedPhones = await baseQuery
                .Where(l => l.Phone != null && phoneSet.Contains(l.Phone))
                .Select(l => new { l.LeadId, l.Phone })
                .AsNoTracking()
                .ToListAsync();

            var phoneLookup = matchedPhones.ToDictionary(m => m.Phone!, m => m.LeadId);

            foreach (var (idx, value) in incomingPhones)
            {
                if (value == null) continue;
                // Skip if this row was already flagged as an email duplicate.
                if (result.Matches.Any(m => m.IncomingRowNumber == idx + 1 && m.Reason == "EmailMatch"))
                    continue;

                if (phoneLookup.TryGetValue(value, out var leadId))
                {
                    result.Matches.Add(new DuplicateMatchDto
                    {
                        Reason = "PhoneMatch",
                        Description = $"Phone '{value}' already exists in the database.",
                        IncomingRowNumber = idx + 1,
                        MatchedValue = value,
                        ExistingLeadId = leadId,
                        SuggestedStrategy = "Skip"
                    });
                }
            }
        }

        // ── Within-CSV email duplicates ─────────────────────────────────
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (idx, value) in incomingEmails)
        {
            if (value == null) continue;
            if (!seenEmails.Add(value))
            {
                // Already flagged?
                if (!result.Matches.Any(m => m.IncomingRowNumber == idx + 1))
                {
                    result.Matches.Add(new DuplicateMatchDto
                    {
                        Reason = "EmailMatch",
                        Description = $"Email '{value}' appears more than once in the uploaded file.",
                        IncomingRowNumber = idx + 1,
                        MatchedValue = value,
                        ExistingLeadId = null,
                        SuggestedStrategy = "Skip"
                    });
                }
            }
        }

        result.TotalDuplicates = result.Matches.Count;
        _logger.LogInformation("Duplicate detection: {Count} matches found across {Rows} rows",
            result.TotalDuplicates, rows.Count);

        return result;
    }

    /// <inheritdoc/>
    public async Task MergeLeadsAsync(long? agencyId, long userId, long sourceLeadId, long targetLeadId)
    {
        var query = _context.Leads.Where(l => l.IsDeleted != true);
        if (agencyId.HasValue) query = query.Where(l => l.AgencyId == agencyId);

        var source = await query.FirstOrDefaultAsync(l => l.LeadId == sourceLeadId);
        var target = await query.FirstOrDefaultAsync(l => l.LeadId == targetLeadId);

        if (source == null) throw new KeyNotFoundException($"Source lead {sourceLeadId} not found.");
        if (target == null) throw new KeyNotFoundException($"Target lead {targetLeadId} not found.");

        // Merge non-empty fields from source into target.
        if (string.IsNullOrWhiteSpace(target.Phone) && !string.IsNullOrWhiteSpace(source.Phone))
            target.Phone = source.Phone;
        if (string.IsNullOrWhiteSpace(target.Notes) && !string.IsNullOrWhiteSpace(source.Notes))
            target.Notes = source.Notes;

        target.UpdatedAt = DateTime.UtcNow;

        // Soft-delete the source.
        source.IsDeleted = true;
        source.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Merged lead {Source} into {Target}", sourceLeadId, targetLeadId);
    }

    /// <inheritdoc/>
    public async Task ResolveConflictAsync(
        long? agencyId,
        long userId,
        Dictionary<string, string> incomingRow,
        long existingLeadId,
        DuplicateStrategy strategy)
    {
        if (strategy == DuplicateStrategy.Skip)
            return;   // Nothing to do.

        var query = _context.Leads.Where(l => l.IsDeleted != true);
        if (agencyId.HasValue) query = query.Where(l => l.AgencyId == agencyId);

        var existing = await query.FirstOrDefaultAsync(l => l.LeadId == existingLeadId);
        if (existing == null) throw new KeyNotFoundException($"Lead {existingLeadId} not found.");

        var firstName = GetValue(incomingRow, "FirstName", "First Name", "first name");
        var lastName = GetValue(incomingRow, "LastName", "Last Name", "last name");
        var email = GetValue(incomingRow, "Email", "email");
        var phone = GetValue(incomingRow, "Phone", "phone");
        var notes = GetValue(incomingRow, "Notes", "notes");

        if (strategy == DuplicateStrategy.Replace)
        {
            if (!string.IsNullOrWhiteSpace(firstName)) existing.FirstName = firstName;
            if (!string.IsNullOrWhiteSpace(lastName)) existing.LastName = lastName;
            if (!string.IsNullOrWhiteSpace(email)) existing.Email = email;
            if (!string.IsNullOrWhiteSpace(phone)) existing.Phone = phone;
            if (!string.IsNullOrWhiteSpace(notes)) existing.Notes = notes;
        }
        else if (strategy == DuplicateStrategy.Merge)
        {
            // Only fill in fields that are currently empty on the existing lead.
            if (string.IsNullOrWhiteSpace(existing.Phone) && !string.IsNullOrWhiteSpace(phone))
                existing.Phone = phone;
            if (string.IsNullOrWhiteSpace(existing.Notes) && !string.IsNullOrWhiteSpace(notes))
                existing.Notes = notes;
        }

        existing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static string? GetValue(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (row.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                return value;
        }
        return null;
    }
}
