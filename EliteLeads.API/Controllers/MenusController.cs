using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MenusController : ControllerBase
{
    private readonly IMenuService _menuService;

    public MenusController(IMenuService menuService)
    {
        _menuService = menuService;
    }

    /// <summary>Returns the menu tree for the currently authenticated user.</summary>
    [HttpGet("my-menus")]
    public async Task<IActionResult> GetMyMenus()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var result = await _menuService.GetMenusForUserAsync(userId);
        return Ok(result);
    }

    /// <summary>Returns the full flat menu list (admin use).</summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllMenus()
    {
        var result = await _menuService.GetAllMenusAsync();
        return Ok(result);
    }

    /// <summary>Returns all roles with IDs for the assignment dropdown.</summary>
    [HttpGet("roles")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllRoles()
    {
        var result = await _menuService.GetAllRolesAsync();
        return Ok(result);
    }

    /// <summary>Returns a role's currently assigned menu IDs.</summary>
    [HttpGet("roles/{roleId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetRoleMenuAssignment(long roleId)
    {
        var result = await _menuService.GetRoleMenuAssignmentAsync(roleId);
        if (!result.Success)
            return NotFound(result);
        return Ok(result);
    }

    /// <summary>Replaces all menu assignments for a role.</summary>
    [HttpPut("roles/{roleId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateRoleMenus(long roleId, [FromBody] UpdateRoleMenusDto dto)
    {
        var result = await _menuService.UpdateRoleMenusAsync(roleId, dto.MenuIds);
        if (!result.Success)
            return BadRequest(result);
        return Ok(result);
    }

    /// <summary>Returns all menus with role + override state for a specific user.</summary>
    [HttpGet("users/{userId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetUserMenuAssignment(long userId)
    {
        var result = await _menuService.GetUserMenuAssignmentAsync(userId);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    /// <summary>Saves user menu overrides. null value = clear override.</summary>
    [HttpPut("users/{userId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateUserMenus(long userId, [FromBody] UpdateUserMenuOverridesDto dto)
    {
        var result = await _menuService.UpdateUserMenusAsync(userId, dto.Overrides);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>Clears all menu overrides for a user, reverting to pure role.</summary>
    [HttpDelete("users/{userId:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ClearUserMenuOverrides(long userId)
    {
        var result = await _menuService.ClearUserMenuOverridesAsync(userId);
        return Ok(result);
    }
}
