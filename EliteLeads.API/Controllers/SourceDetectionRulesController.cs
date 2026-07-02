using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EliteLeads.API.Controllers;

/// <summary>
/// Manages source detection rules and provides a test endpoint for
/// evaluating rules against sample lead data.
/// </summary>
[ApiController]
[Route("api/source-detection")]
[Authorize(Roles = "Admin")]
public class SourceDetectionRulesController : ControllerBase
{
    private readonly ISourceDetectionService _detectionService;

    public SourceDetectionRulesController(ISourceDetectionService detectionService)
    {
        _detectionService = detectionService ?? throw new ArgumentNullException(nameof(detectionService));
    }

    // ── Rules CRUD ─────────────────────────────────────────────────────────

    /// <summary>Returns all detection rules for the given source mapping.</summary>
    [HttpGet("mappings/{mappingId:long}/rules")]
    public async Task<IActionResult> GetRules([FromRoute] long mappingId)
    {
        var agencyId = GetAgencyId();
        var rules = await _detectionService.GetRulesAsync(mappingId, agencyId);
        return Ok(ApiResponse<List<SourceDetectionRuleResponseDto>>.Ok(rules));
    }

    /// <summary>Creates a new detection rule for the specified source mapping.</summary>
    [HttpPost("mappings/{mappingId:long}/rules")]
    public async Task<IActionResult> CreateRule(
        [FromRoute] long mappingId,
        [FromBody] CreateSourceDetectionRuleDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed."));

        // Ensure the dto targets the route's mapping
        dto.MappingId = mappingId;

        var agencyId = GetAgencyId();
        try
        {
            var rule = await _detectionService.CreateRuleAsync(dto, agencyId);
            return CreatedAtAction(nameof(GetRules),
                new { mappingId },
                ApiResponse<SourceDetectionRuleResponseDto>.Ok(rule));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>Updates an existing detection rule.</summary>
    [HttpPut("rules/{ruleId:long}")]
    public async Task<IActionResult> UpdateRule(
        [FromRoute] long ruleId,
        [FromBody] UpdateSourceDetectionRuleDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<object>.Fail("Validation failed."));

        var agencyId = GetAgencyId();
        var rule = await _detectionService.UpdateRuleAsync(ruleId, dto, agencyId);
        if (rule is null)
            return NotFound(ApiResponse<object>.Fail("Rule not found."));

        return Ok(ApiResponse<SourceDetectionRuleResponseDto>.Ok(rule));
    }

    /// <summary>Deletes a detection rule.</summary>
    [HttpDelete("rules/{ruleId:long}")]
    public async Task<IActionResult> DeleteRule([FromRoute] long ruleId)
    {
        var agencyId = GetAgencyId();
        var deleted = await _detectionService.DeleteRuleAsync(ruleId, agencyId);
        if (!deleted)
            return NotFound(ApiResponse<object>.Fail("Rule not found."));

        return Ok(ApiResponse.Ok("Rule deleted."));
    }

    // ── Detection Test ─────────────────────────────────────────────────────

    /// <summary>
    /// Tests the current detection rules against a sample lead payload.
    /// Returns the matched source mapping and confidence score.
    /// </summary>
    [HttpPost("test")]
    public async Task<IActionResult> TestDetection([FromBody] TestDetectionRequestDto request)
    {
        var agencyId = GetAgencyId();

        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Email"]   = request.Email,
            ["Phone"]   = request.Phone,
            ["Company"] = request.Company,
            ["Notes"]   = request.Notes
        };

        foreach (var (k, v) in request.CustomFields)
            fields[k] = v;

        var result = await _detectionService.DetectSourceFromFieldsAsync(fields, agencyId);
        return Ok(ApiResponse<DetectionResultDto>.Ok(result));
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private long? GetAgencyId()
    {
        var raw = User.FindFirstValue("AgencyId");
        if (long.TryParse(raw, out var id))
            return id;
        return null;
    }
}
