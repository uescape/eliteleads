using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/super-admin")]
[Authorize(Roles = "SuperAdmin")]
public class SuperAdminController : ControllerBase
{
    private readonly ISuperAdminService _service;

    public SuperAdminController(ISuperAdminService service)
    {
        _service = service;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
    {
        var result = await _service.GetPlatformOverviewAsync();
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("agencies")]
    public async Task<IActionResult> GetAgencies()
    {
        var result = await _service.GetAgenciesAsync();
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("agencies/{id:long}")]
    public async Task<IActionResult> GetAgencyDetail(long id)
    {
        var result = await _service.GetAgencyDetailAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPut("agencies/{id:long}/plan")]
    public async Task<IActionResult> UpdateAgencyPlan(long id, [FromBody] UpdateAgencyPlanDto dto)
    {
        var result = await _service.UpdateAgencyPlanAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("agencies/{id:long}/quota")]
    public async Task<IActionResult> OverrideAgencyQuota(long id, [FromBody] OverrideAgencyQuotaDto dto)
    {
        var result = await _service.OverrideAgencyQuotaAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("agencies/{id:long}/credit")]
    public async Task<IActionResult> AdjustAgencyCredit(long id, [FromBody] AdjustAgencyCreditDto dto)
    {
        var result = await _service.AdjustAgencyCreditAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
