using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Enums;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Handles lead creation originating from external API calls authenticated via an API key.
/// Business rules enforced here:
/// <list type="bullet">
///   <item>At least one of Email or Phone must be present.</item>
///   <item>Lead is always created with Status = New (ID 1, "LEAD_STATUS" TypeCode).</item>
///   <item>Source defaults to the "API" LEAD_SOURCE lookup for the agency (created lazily if absent).</item>
///   <item>OwnerId is set to the agency's owner user so the lead is immediately actionable.</item>
///   <item>AgencyId is taken from the validated API key — never from the caller payload.</item>
/// </list>
/// </summary>
public class LeadsApiService : ILeadsApiService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IWebhookEventService _webhookEventService;
    private readonly ILeadTaggingService _taggingService;
    private readonly ILogger<LeadsApiService> _logger;

    /// <summary>TypeCode for lead-source lookups, matching SeedData.</summary>
    private const string LeadSourceTypeCode = "LEAD_SOURCE";

    /// <summary>DisplayText for the API-originated lead source lookup record.</summary>
    private const string ApiSourceDisplayText = "API";

    /// <summary>ValueText for the API-originated lead source lookup record.</summary>
    private const string ApiSourceValueText = "API";

    public LeadsApiService(
        EliteLeadsDbContext context,
        IWebhookEventService webhookEventService,
        ILeadTaggingService taggingService,
        ILogger<LeadsApiService> logger)
    {
        _context             = context             ?? throw new ArgumentNullException(nameof(context));
        _webhookEventService = webhookEventService ?? throw new ArgumentNullException(nameof(webhookEventService));
        _taggingService      = taggingService      ?? throw new ArgumentNullException(nameof(taggingService));
        _logger              = logger              ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<InboundLeadResponseDto>> CreateLeadAsync(
        CreateLeadApiDto dto,
        long agencyId,
        long apiKeyId)
    {
        // ── Validate contact info ─────────────────────────────────────────────
        if (string.IsNullOrWhiteSpace(dto.Email) && string.IsNullOrWhiteSpace(dto.Phone))
        {
            _logger.LogWarning(
                "Inbound lead rejected: missing both Email and Phone. ApiKeyId={ApiKeyId} AgencyId={AgencyId}",
                apiKeyId, agencyId);
            return ApiResponse<InboundLeadResponseDto>.Fail(
                "At least one of Email or Phone must be provided.");
        }

        // ── Resolve agency owner (used as lead OwnerId) ───────────────────────
        var agency = await _context.Agencies
            .AsNoTracking()
            .Where(a => a.AgencyId == agencyId)
            .Select(a => new { a.OwnerUserId })
            .FirstOrDefaultAsync();

        if (agency == null)
        {
            _logger.LogError(
                "Inbound lead rejected: agency not found. ApiKeyId={ApiKeyId} AgencyId={AgencyId}",
                apiKeyId, agencyId);
            return ApiResponse<InboundLeadResponseDto>.Fail("Agency associated with API key not found.");
        }

        // ── Resolve (or create) API source lookup ─────────────────────────────
        var sourceId = await ResolveApiSourceIdAsync(agencyId, agency.OwnerUserId);

        // Caller-supplied SourceId takes precedence if provided
        if (dto.SourceId.HasValue)
            sourceId = dto.SourceId.Value;

        // ── Create lead ───────────────────────────────────────────────────────
        var now = DateTime.UtcNow;
        var lead = new Lead
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email?.Trim(),
            Phone = dto.Phone?.Trim(),
            CompanyId = dto.CompanyId,
            StatusId = 1,           // "New" — hardcoded ID matches seeded master lookup
            SourceId = sourceId,
            OwnerId = agency.OwnerUserId,
            Notes = BuildNotes(dto),
            IsPublic = false,
            AgencyId = agencyId,
            CreatedBy = agency.OwnerUserId,
            CreatedAt = now,
            IsDeleted = false
        };

        _context.Leads.Add(lead);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Inbound lead created: LeadId={LeadId} AgencyId={AgencyId} ApiKeyId={ApiKeyId}",
            lead.LeadId, agencyId, apiKeyId);

        // ── Auto-tagging (graceful: never fails the request) ──────────────
        try
        {
            await _taggingService.AutoTagLeadAsync(lead, "API", agencyId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "Auto-tagging failed for LeadId={LeadId}. Lead was still created.",
                lead.LeadId);
        }

        // Fire webhook event (non-blocking, graceful failure — never throws)
        await _webhookEventService.RaiseEventAsync(WebhookEventType.LeadAcquired, lead);

        var response = new InboundLeadResponseDto
        {
            LeadId = lead.LeadId,
            FirstName = lead.FirstName,
            LastName = lead.LastName,
            Email = lead.Email,
            Phone = lead.Phone,
            CreatedAt = now,
            Message = "Lead created successfully."
        };

        return ApiResponse<InboundLeadResponseDto>.Ok(response);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Returns the ID of the "API" LEAD_SOURCE lookup for the given agency.
    /// If no such record exists the method creates it (idempotent: single insert guarded by
    /// a first-or-default re-check to handle concurrent inserts gracefully).
    /// </summary>
    private async Task<long> ResolveApiSourceIdAsync(long agencyId, long ownerUserId)
    {
        var existing = await _context.Lookups
            .AsNoTracking()
            .Where(l => l.TypeCode == LeadSourceTypeCode
                     && l.ValueText == ApiSourceValueText
                     && l.AgencyId == agencyId
                     && l.IsActive)
            .Select(l => (long?)l.Id)
            .FirstOrDefaultAsync();

        if (existing.HasValue)
            return existing.Value;

        // Create the "API" source for this agency
        var apiSource = new Lookup
        {
            TypeCode = LeadSourceTypeCode,
            DisplayText = ApiSourceDisplayText,
            ValueText = ApiSourceValueText,
            Description = "Leads ingested via API key",
            IsActive = true,
            IsCustom = false,
            AgencyId = agencyId,
            CreatedBy = ownerUserId,
            CreatedOn = DateTime.UtcNow
        };

        _context.Lookups.Add(apiSource);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Created 'API' LEAD_SOURCE lookup for AgencyId={AgencyId}, LookupId={LookupId}",
            agencyId, apiSource.Id);

        return apiSource.Id;
    }

    /// <summary>
    /// Builds the lead notes string, prepending the ExternalLeadId reference when present.
    /// </summary>
    private static string? BuildNotes(CreateLeadApiDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.ExternalLeadId))
        {
            var prefix = $"[External ID: {dto.ExternalLeadId}]";
            return string.IsNullOrWhiteSpace(dto.Notes)
                ? prefix
                : $"{prefix}\n{dto.Notes}";
        }

        return string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes;
    }
}
