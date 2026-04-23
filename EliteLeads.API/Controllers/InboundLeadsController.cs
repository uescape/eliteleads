using EliteLeads.API.Authorization;
using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace EliteLeads.API.Controllers;

/// <summary>
/// Inbound API endpoint that allows external systems to push leads into EliteLeads
/// using an API key (X-API-Key header) instead of a JWT token.
///
/// <para>Base route: <c>/api/inbound/leads</c></para>
///
/// <para>All endpoints on this controller require the <c>X-API-Key</c> header.
/// JWT <c>Authorization: Bearer</c> is NOT required here.</para>
///
/// <para>Example request:</para>
/// <code>
/// POST /api/inbound/leads
/// X-API-Key: sk-xxxxxxxxxxxxxxxx
/// Content-Type: application/json
///
/// {
///   "firstName": "Jane",
///   "lastName": "Smith",
///   "email": "jane@example.com",
///   "phone": "+1-555-0100",
///   "companyId": null,
///   "sourceId": null,
///   "notes": "Interested in premium plan",
///   "externalLeadId": "CRM-9871"
/// }
/// </code>
///
/// <para>Successful response (201 Created):</para>
/// <code>
/// {
///   "success": true,
///   "data": {
///     "leadId": 1042,
///     "firstName": "Jane",
///     "lastName": "Smith",
///     "email": "jane@example.com",
///     "phone": "+1-555-0100",
///     "createdAt": "2026-04-23T10:00:00Z",
///     "message": "Lead created successfully."
///   },
///   "message": ""
/// }
/// </code>
///
/// <para>Error codes:</para>
/// <list type="table">
///   <item><term>400</term><description>Model validation failed (DataAnnotations).</description></item>
///   <item><term>401</term><description>X-API-Key header absent, or key is invalid/revoked.</description></item>
///   <item><term>422</term><description>Business validation failed (e.g. both Email and Phone missing).</description></item>
/// </list>
///
/// <para>Rate limiting: controlled by plan quota on the API key owner's agency (future).</para>
/// </summary>
[ApiController]
[Route("api/inbound/leads")]
[ApiKeyAuthorize]
public class InboundLeadsController : ControllerBase
{
    private readonly ILeadsApiService _leadsApiService;
    private readonly IApiKeyAuditService _auditService;

    public InboundLeadsController(
        ILeadsApiService leadsApiService,
        IApiKeyAuditService auditService)
    {
        _leadsApiService = leadsApiService
            ?? throw new ArgumentNullException(nameof(leadsApiService));
        _auditService = auditService
            ?? throw new ArgumentNullException(nameof(auditService));
    }

    /// <summary>
    /// Creates a new lead in the agency associated with the supplied API key.
    /// </summary>
    /// <remarks>
    /// At least one of <c>email</c> or <c>phone</c> must be present in the request body.
    /// The lead is automatically assigned to the agency owner and tagged with an "API" source.
    /// </remarks>
    /// <param name="dto">Lead payload from the external system.</param>
    /// <returns>
    /// 201 Created with the new lead's ID and summary.
    /// 400 if model annotations fail.
    /// 401 if the API key is missing or invalid.
    /// 422 if business validation fails (missing contact info).
    /// </returns>
    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateLead([FromBody] CreateLeadApiDto dto)
    {
        var sw = Stopwatch.StartNew();

        // Retrieve the key context placed by [ApiKeyAuthorize]
        var keyCtx = HttpContext.Items[ApiKeyContext.HttpContextItemKey] as ApiKeyContext;
        if (keyCtx == null)
        {
            // Should never happen — [ApiKeyAuthorize] short-circuits before we get here
            return Unauthorized(new { success = false, message = "API key context missing." });
        }

        var result = await _leadsApiService.CreateLeadAsync(dto, keyCtx.AgencyId, keyCtx.ApiKeyId);

        sw.Stop();

        // Audit the request (fire-and-forget — no await to keep response fast)
        var statusCode = result.Success ? StatusCodes.Status201Created : StatusCodes.Status422UnprocessableEntity;
        var endpoint = $"POST /api/inbound/leads";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        _ = _auditService.RecordAsync(keyCtx.ApiKeyId, endpoint, statusCode, (int)sw.ElapsedMilliseconds, ip);

        if (!result.Success)
        {
            return UnprocessableEntity(new { success = false, message = result.Message, errors = result.Errors });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.LeadId }, new
        {
            success = true,
            data = result.Data,
            message = string.Empty
        });
    }

    /// <summary>
    /// Retrieves a previously created lead by its EliteLeads ID.
    /// Only leads belonging to the agency associated with the API key are accessible.
    /// </summary>
    /// <param name="id">EliteLeads lead ID returned by the create endpoint.</param>
    /// <returns>200 with lead summary, or 404 if the lead does not exist in this agency.</returns>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id)
    {
        var keyCtx = HttpContext.Items[ApiKeyContext.HttpContextItemKey] as ApiKeyContext;
        if (keyCtx == null)
            return Unauthorized(new { success = false, message = "API key context missing." });

        // Defer to a lightweight inline query — avoids coupling to the full JWT-based LeadService
        var lead = await ResolveLeadAsync(id, keyCtx.AgencyId);
        if (lead == null)
            return NotFound(new { success = false, message = "Lead not found." });

        return Ok(new
        {
            success = true,
            data = lead,
            message = string.Empty
        });
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Inline lightweight lead query scoped to the agency.
    /// Using the DbContext directly here is acceptable because the controller
    /// merely delegates to the service layer for writes; this GET is a minimal
    /// read-only lookup that doesn't require a separate service method.
    /// </summary>
    private async Task<InboundLeadResponseDto?> ResolveLeadAsync(long leadId, long agencyId)
    {
        var ctx = HttpContext.RequestServices.GetRequiredService<EliteLeads.Infrastructure.Data.EliteLeadsDbContext>();
        var lead = await ctx.Leads
            .AsNoTracking()
            .Where(l => l.LeadId == leadId && l.AgencyId == agencyId && l.IsDeleted != true)
            .Select(l => new InboundLeadResponseDto
            {
                LeadId = l.LeadId,
                FirstName = l.FirstName,
                LastName = l.LastName,
                Email = l.Email,
                Phone = l.Phone,
                CreatedAt = l.CreatedAt ?? DateTime.UtcNow,
                Message = "OK"
            })
            .FirstOrDefaultAsync();

        return lead;
    }
}
