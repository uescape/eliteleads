using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MarketplaceController : ControllerBase
{
    private readonly IMarketplaceService _marketplace;

    public MarketplaceController(IMarketplaceService marketplace)
    {
        _marketplace = marketplace;
    }

    /// <summary>
    /// Publishes a lead to the public pool. Awards credits and applies quota boost.
    /// </summary>
    [HttpPost("leads/{leadId:long}/publish")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> PublishLead(long leadId)
    {
        var result = await _marketplace.PublishLeadAsync(leadId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Acquires a lead. Creates a LeadAcquisition record, deducts credits if from public pool.
    /// Returns 402 if quota exceeded, 400 if credits insufficient or already acquired.
    /// </summary>
    [HttpPost("leads/{leadId:long}/acquire")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> AcquireLead(long leadId)
    {
        var result = await _marketplace.AcquireLeadAsync(leadId, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Returns paginated masked public leads available to acquire.
    /// Accepts optional free-text search and a JSON filter object via query string.
    /// </summary>
    [HttpGet("listings")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> GetListings(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? filters = null)
    {
        var query = new MarketplaceListingsQueryDto
        {
            Search      = search,
            Page        = page,
            PageSize    = pageSize,
            FiltersJson = filters
        };
        var result = await _marketplace.GetListingsAsync(query, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Returns the credit balance and 10 most recent transactions for the current user/agency.
    /// </summary>
    [HttpGet("credits")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> GetCredits()
    {
        var result = await _marketplace.GetCreditBalanceAsync(GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpGet("config")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GetConfig()
    {
        var result = await _marketplace.GetConfigAsync();
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("config")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> UpdateConfig([FromBody] UpdateMarketplaceConfigDto dto)
    {
        var result = await _marketplace.UpdateConfigAsync(dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
