using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IMenuService
{
    Task<ApiResponse<List<MenuItemDto>>> GetMenusForUserAsync(long userId);
    Task<ApiResponse<List<MenuItemDto>>> GetAllMenusAsync();
    Task<ApiResponse<List<RoleDto>>> GetAllRolesAsync();
    Task<ApiResponse<RoleMenuAssignmentDto>> GetRoleMenuAssignmentAsync(long roleId);
    Task<ApiResponse<object>> UpdateRoleMenusAsync(long roleId, List<long> menuIds);
    Task<ApiResponse<List<UserMenuAssignmentDto>>> GetUserMenuAssignmentAsync(long userId);
    Task<ApiResponse<object>> UpdateUserMenusAsync(long userId, Dictionary<long, bool?> overrides);
    Task<ApiResponse<object>> ClearUserMenuOverridesAsync(long userId);
}
