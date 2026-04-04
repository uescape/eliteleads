using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class MenuService : IMenuService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public MenuService(
        EliteLeadsDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<ApiResponse<List<MenuItemDto>>> GetMenusForUserAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse<List<MenuItemDto>>.Fail("User not found.");

        var roleNames = await _userManager.GetRolesAsync(user);
        var roleIds = await _context.Roles
            .Where(r => roleNames.Contains(r.Name!))
            .Select(r => r.Id)
            .ToListAsync();

        var assignedMenuIds = await _context.RoleMenus
            .Where(rm => roleIds.Contains(rm.RoleId))
            .Select(rm => rm.MenuId)
            .Distinct()
            .ToListAsync();

        var leafMenus = await _context.Menus
            .Where(m => assignedMenuIds.Contains(m.MenuId) && m.IsDeleted != true)
            .AsNoTracking()
            .ToListAsync();

        var parentIds = leafMenus
            .Where(m => m.ParentMenuId.HasValue)
            .Select(m => m.ParentMenuId!.Value)
            .Distinct()
            .Where(id => !assignedMenuIds.Contains(id))
            .ToList();

        if (parentIds.Count > 0)
        {
            var parents = await _context.Menus
                .Where(m => parentIds.Contains(m.MenuId) && m.IsDeleted != true)
                .AsNoTracking()
                .ToListAsync();
            leafMenus.AddRange(parents);
        }

        var tree = BuildTree(leafMenus);
        return ApiResponse<List<MenuItemDto>>.Ok(tree);
    }

    public async Task<ApiResponse<List<MenuItemDto>>> GetAllMenusAsync()
    {
        var menus = await _context.Menus
            .Where(m => m.IsDeleted != true)
            .AsNoTracking()
            .OrderBy(m => m.ParentMenuId)
            .ThenBy(m => m.DisplayOrder)
            .ToListAsync();

        var result = menus.Select(m => new MenuItemDto
        {
            MenuId = m.MenuId,
            MenuName = m.MenuName,
            MenuPath = m.MenuPath,
            ParentMenuId = m.ParentMenuId,
            DisplayOrder = m.DisplayOrder ?? 0,
            Icon = m.Icon
        }).ToList();

        return ApiResponse<List<MenuItemDto>>.Ok(result);
    }

    public async Task<ApiResponse<List<RoleDto>>> GetAllRolesAsync()
    {
        var roles = await _roleManager.Roles
            .OrderBy(r => r.Name)
            .Select(r => new RoleDto { RoleId = r.Id, RoleName = r.Name! })
            .ToListAsync();

        return ApiResponse<List<RoleDto>>.Ok(roles);
    }

    public async Task<ApiResponse<RoleMenuAssignmentDto>> GetRoleMenuAssignmentAsync(long roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
            return ApiResponse<RoleMenuAssignmentDto>.Fail("Role not found.");

        var assignedMenuIds = await _context.RoleMenus
            .Where(rm => rm.RoleId == roleId)
            .Select(rm => rm.MenuId)
            .ToListAsync();

        var dto = new RoleMenuAssignmentDto
        {
            RoleId = roleId,
            RoleName = role.Name!,
            AssignedMenuIds = assignedMenuIds
        };

        return ApiResponse<RoleMenuAssignmentDto>.Ok(dto);
    }

    public async Task<ApiResponse<object>> UpdateRoleMenusAsync(long roleId, List<long> menuIds)
    {
        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role == null)
            return ApiResponse<object>.Fail("Role not found.");

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var existing = await _context.RoleMenus
            .Where(rm => rm.RoleId == roleId)
            .ToListAsync();

        _context.RoleMenus.RemoveRange(existing);

        var newEntries = menuIds.Select(menuId => new RoleMenu
        {
            RoleId = roleId,
            MenuId = menuId,
            GrantedAt = DateTime.UtcNow
        }).ToList();

        await _context.RoleMenus.AddRangeAsync(newEntries);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ApiResponse<object>.Ok(new { });
    }

    private static List<MenuItemDto> BuildTree(List<Menu> menus)
    {
        return menus
            .Where(m => m.ParentMenuId == null)
            .OrderBy(m => m.DisplayOrder)
            .Select(parent => new MenuItemDto
            {
                MenuId = parent.MenuId,
                MenuName = parent.MenuName,
                MenuPath = parent.MenuPath,
                ParentMenuId = parent.ParentMenuId,
                DisplayOrder = parent.DisplayOrder ?? 0,
                Icon = parent.Icon,
                Children = menus
                    .Where(c => c.ParentMenuId == parent.MenuId)
                    .OrderBy(c => c.DisplayOrder)
                    .Select(c => new MenuItemDto
                    {
                        MenuId = c.MenuId,
                        MenuName = c.MenuName,
                        MenuPath = c.MenuPath,
                        ParentMenuId = c.ParentMenuId,
                        DisplayOrder = c.DisplayOrder ?? 0,
                        Icon = c.Icon
                    })
                    .ToList()
            })
            .ToList();
    }
}
