// EliteLeads.API/Controllers/SubscriptionRequestsController.cs
using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/subscription-requests")]
[Authorize]
public class SubscriptionRequestsController : ControllerBase
{
    private readonly ISubscriptionRequestService _service;

    public SubscriptionRequestsController(ISubscriptionRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionRequestDto dto)
    {
        var result = await _service.CreateAsync(dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine()
    {
        var result = await _service.GetMyRequestsAsync(GetCurrentUserId());
        return Ok(result);
    }

    [HttpGet("~/api/super-admin/subscription-requests")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GetPending()
    {
        var result = await _service.GetPendingAsync();
        return Ok(result);
    }

    [HttpPut("~/api/super-admin/subscription-requests/{id:long}/approve")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Approve(long id)
    {
        var result = await _service.ApproveAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("~/api/super-admin/subscription-requests/{id:long}/reject")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Reject(long id, [FromBody] RejectSubscriptionRequestDto dto)
    {
        var result = await _service.RejectAsync(id, dto.Reason, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
