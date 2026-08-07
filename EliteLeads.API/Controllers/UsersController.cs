using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IPlanResolverService _planResolver;

    public UsersController(IUserService userService, IPlanResolverService planResolver)
    {
        _userService = userService;
        _planResolver = planResolver;
    }

    /// <summary>
    /// Get users. SuperAdmin sees all or filters by agencyId. Admin sees only their agency.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin,Sales Manager,SuperAdmin")]
    public async Task<IActionResult> GetAll([FromQuery] long? agencyId = null)
    {
        long? filterAgency;

        if (User.IsInRole("SuperAdmin"))
        {
            // Super admin: optional agency filter via query param
            filterAgency = agencyId;
        }
        else
        {
            // Regular admin/manager: always scoped to their own agency
            filterAgency = GetCurrentUserAgencyId();
        }

        var result = await _userService.GetAllUsersAsync(filterAgency);
        return Ok(result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _userService.GetUserByIdAsync(id, GetCurrentUserId(), GetCurrentUserAgencyId(), User.IsInRole("SuperAdmin"));
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = GetCurrentUserId();
        var result = await _userService.GetUserByIdAsync(userId, userId, GetCurrentUserAgencyId(), User.IsInRole("SuperAdmin"));
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        // For regular admins: force AgencyId to their own agency
        if (!User.IsInRole("SuperAdmin"))
        {
            dto.AgencyId = GetCurrentUserAgencyId();
        }
        // For SuperAdmin: dto.AgencyId comes from the request body (they pick the agency)

        var result = await _userService.CreateUserAsync(dto);
        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserDto dto)
    {
        var result = await _userService.UpdateUserAsync(id, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _userService.DeleteUserAsync(id);
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    [HttpPost("{id:long}/roles")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> AssignRole(long id, [FromBody] AssignRoleDto dto)
    {
        var result = await _userService.AssignRoleAsync(id, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpDelete("{id:long}/roles/{role}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> RemoveRole(long id, string role)
    {
        var result = await _userService.RemoveRoleAsync(id, role);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpGet("me/plan")]
    public async Task<IActionResult> GetMyPlan()
    {
        var userId = GetCurrentUserId();
        var info = await _planResolver.GetPlanInfoAsync(userId);
        return Ok(ApiResponse<PlanInfoDto>.Ok(info));
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _userService.ChangePasswordAsync(userId, dto);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPut("me/preferences")]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateUserPreferencesDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _userService.UpdateThemePreferencesAsync(userId, dto.ThemePreferences);
        if (!result.Success)
            return BadRequest(result);
        return Ok(result);
    }

    [HttpGet("roles")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> GetRoles()
    {
        var result = await _userService.GetAvailableRolesAsync();
        return Ok(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }

    private long? GetCurrentUserAgencyId()
    {
        var claim = User.FindFirstValue("AgencyId");
        if (long.TryParse(claim, out var id) && id > 0)
            return id;
        return null;
    }
}
