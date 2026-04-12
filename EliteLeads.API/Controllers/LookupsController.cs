using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LookupsController : ControllerBase
{
    private readonly ILookupService _lookupService;

    public LookupsController(ILookupService lookupService)
    {
        _lookupService = lookupService;
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetTypeCodes()
    {
        var result = await _lookupService.GetTypeCodesAsync(GetCurrentAgencyId());
        return Ok(result);
    }

    [HttpGet("type/{typeCode}")]
    public async Task<IActionResult> GetByTypeCode(string typeCode, [FromQuery] bool activeOnly = true)
    {
        var result = await _lookupService.GetByTypeCodeAsync(typeCode, GetCurrentAgencyId(), activeOnly);
        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _lookupService.GetByIdAsync(id);
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> Create([FromBody] CreateLookupDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _lookupService.CreateAsync(dto, userId);
        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin,Sales Manager")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateLookupDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _lookupService.UpdateAsync(id, dto, userId);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _lookupService.DeleteAsync(id);
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }

    private long? GetCurrentAgencyId()
    {
        // SuperAdmin has no AgencyId → returns null (sees master lookups)
        var agencyIdStr = User.FindFirstValue("AgencyId");
        return long.TryParse(agencyIdStr, out var id) ? id : null;
    }
}
