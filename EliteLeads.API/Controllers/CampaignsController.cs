using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Sales Manager")]
public class CampaignsController : ControllerBase
{
    private readonly ICampaignService _campaigns;

    public CampaignsController(ICampaignService campaigns)
    {
        _campaigns = campaigns;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _campaigns.GetCampaignsAsync(GetCurrentUserId(), page, pageSize);
        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _campaigns.GetByIdAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCampaignDto dto)
    {
        var result = await _campaigns.CreateAsync(dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCampaignDto dto)
    {
        var result = await _campaigns.UpdateAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _campaigns.DeleteAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("{id:long}/leads/{acquisitionId:long}")]
    public async Task<IActionResult> AddLead(long id, long acquisitionId)
    {
        var result = await _campaigns.AddLeadAsync(id, acquisitionId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:long}/leads/{acquisitionId:long}")]
    public async Task<IActionResult> RemoveLead(long id, long acquisitionId)
    {
        var result = await _campaigns.RemoveLeadAsync(id, acquisitionId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{id:long}/progress")]
    public async Task<IActionResult> GetProgress(long id)
    {
        var result = await _campaigns.GetProgressAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
