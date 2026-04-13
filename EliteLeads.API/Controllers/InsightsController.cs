using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InsightsController : ControllerBase
{
    private readonly IInsightsService _insights;

    public InsightsController(IInsightsService insights)
    {
        _insights = insights;
    }

    [HttpGet("agency-performance")]
    public async Task<IActionResult> GetAgencyPerformance([FromQuery] string? from, [FromQuery] string? to)
    {
        if (!TryParseDateRange(from, to, out var fromDt, out var toDt))
            return BadRequest(new { success = false, message = "Invalid date range. Provide from and to as ISO dates (e.g. 2026-04-01)." });

        var result = await _insights.GetAgencyPerformanceAsync(fromDt, toDt, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("lead-velocity")]
    public async Task<IActionResult> GetLeadVelocity([FromQuery] string? from, [FromQuery] string? to)
    {
        if (!TryParseDateRange(from, to, out var fromDt, out var toDt))
            return BadRequest(new { success = false, message = "Invalid date range. Provide from and to as ISO dates (e.g. 2026-04-01)." });

        var result = await _insights.GetLeadVelocityAsync(fromDt, toDt, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("conversion-reports")]
    public async Task<IActionResult> GetConversionReports([FromQuery] string? from, [FromQuery] string? to)
    {
        if (!TryParseDateRange(from, to, out var fromDt, out var toDt))
            return BadRequest(new { success = false, message = "Invalid date range. Provide from and to as ISO dates (e.g. 2026-04-01)." });

        var result = await _insights.GetConversionReportsAsync(fromDt, toDt, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (claim is null || !long.TryParse(claim, out var id))
            throw new UnauthorizedAccessException("User identity claim is missing or invalid.");
        return id;
    }

    private static bool TryParseDateRange(string? from, string? to, out DateTime fromDt, out DateTime toDt)
    {
        fromDt = default;
        toDt = default;
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) return false;
        if (!DateTime.TryParse(from, out fromDt) || !DateTime.TryParse(to, out toDt)) return false;
        if (fromDt > toDt) return false;
        fromDt = DateTime.SpecifyKind(fromDt.Date, DateTimeKind.Utc);
        toDt = DateTime.SpecifyKind(toDt.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
        return true;
    }
}
