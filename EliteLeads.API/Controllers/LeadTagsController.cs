using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/lead-tags")]
[Authorize]
public class LeadTagsController : ControllerBase
{
    private readonly ILeadTagService _tagService;

    public LeadTagsController(ILeadTagService tagService)
    {
        _tagService = tagService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTags()
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.GetTagsAsync(agencyId.Value);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTag([FromBody] CreateLeadTagDto dto)
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.CreateTagAsync(agencyId.Value, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteTag(long id)
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.DeleteTagAsync(agencyId.Value, id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    private long GetCurrentUserId() =>
        long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private long? GetAgencyId()
    {
        var claim = User.FindFirstValue("AgencyId");
        return claim != null && long.TryParse(claim, out var id) ? id : null;
    }
}
