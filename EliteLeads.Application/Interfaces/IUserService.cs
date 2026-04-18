using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IUserService
{
    Task<ApiResponse<List<UserResponseDto>>> GetAllUsersAsync();
    Task<ApiResponse<UserResponseDto>> GetUserByIdAsync(long id);
    Task<ApiResponse<UserResponseDto>> CreateUserAsync(CreateUserDto dto);
    Task<ApiResponse<UserResponseDto>> UpdateUserAsync(long id, UpdateUserDto dto);
    Task<ApiResponse> DeleteUserAsync(long id);
    Task<ApiResponse> AssignRoleAsync(long userId, AssignRoleDto dto);
    Task<ApiResponse> RemoveRoleAsync(long userId, string role);
    Task<ApiResponse> ChangePasswordAsync(long userId, ChangePasswordDto dto);
    Task<ApiResponse<List<string>>> GetAvailableRolesAsync();
    Task<long?> ResolveAgencyIdAsync(long userId);
}
