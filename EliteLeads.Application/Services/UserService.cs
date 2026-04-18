using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<ApiResponse<List<UserResponseDto>>> GetAllUsersAsync()
    {
        var users = await _userManager.Users.ToListAsync();
        var result = new List<UserResponseDto>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(MapToDto(user, roles));
        }

        return ApiResponse<List<UserResponseDto>>.Ok(result);
    }

    public async Task<ApiResponse<UserResponseDto>> GetUserByIdAsync(long id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse<UserResponseDto>.Fail("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles));
    }

    public async Task<ApiResponse<UserResponseDto>> CreateUserAsync(CreateUserDto dto)
    {
        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing != null)
            return ApiResponse<UserResponseDto>.Fail("Email is already in use.");

        var user = new ApplicationUser
        {
            UserName = dto.Email.Split('@')[0],
            Email = dto.Email,
            FullName = dto.FullName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<UserResponseDto>.Fail("Failed to create user.", errors);
        }

        if (await _roleManager.RoleExistsAsync(dto.Role))
            await _userManager.AddToRoleAsync(user, dto.Role);

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles), "User created successfully.");
    }

    public async Task<ApiResponse<UserResponseDto>> UpdateUserAsync(long id, UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse<UserResponseDto>.Fail("User not found.");

        if (dto.FullName != null)
            user.FullName = dto.FullName;

        if (dto.Email != null && dto.Email != user.Email)
        {
            var emailTaken = await _userManager.FindByEmailAsync(dto.Email);
            if (emailTaken != null && emailTaken.Id != id)
                return ApiResponse<UserResponseDto>.Fail("Email is already in use.");

            user.Email = dto.Email;
            user.NormalizedEmail = dto.Email.ToUpperInvariant();
        }

        if (dto.IsActive.HasValue)
            user.IsActive = dto.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<UserResponseDto>.Fail("Failed to update user.", errors);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles), "User updated successfully.");
    }

    public async Task<ApiResponse> DeleteUserAsync(long id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        // Soft delete
        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return ApiResponse.Ok("User deactivated successfully.");
    }

    public async Task<ApiResponse> AssignRoleAsync(long userId, AssignRoleDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        if (!await _roleManager.RoleExistsAsync(dto.Role))
            return ApiResponse.Fail($"Role '{dto.Role}' does not exist.");

        if (await _userManager.IsInRoleAsync(user, dto.Role))
            return ApiResponse.Fail($"User already has role '{dto.Role}'.");

        await _userManager.AddToRoleAsync(user, dto.Role);
        return ApiResponse.Ok($"Role '{dto.Role}' assigned successfully.");
    }

    public async Task<ApiResponse> RemoveRoleAsync(long userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        if (!await _userManager.IsInRoleAsync(user, role))
            return ApiResponse.Fail($"User does not have role '{role}'.");

        await _userManager.RemoveFromRoleAsync(user, role);
        return ApiResponse.Ok($"Role '{role}' removed successfully.");
    }

    public async Task<ApiResponse> ChangePasswordAsync(long userId, ChangePasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse.Fail("Failed to change password.", errors);
        }

        return ApiResponse.Ok("Password changed successfully.");
    }

    public async Task<ApiResponse<List<string>>> GetAvailableRolesAsync()
    {
        var roles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        return ApiResponse<List<string>>.Ok(roles);
    }

    public async Task<long?> ResolveAgencyIdAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user?.AgencyId;
    }

    private static UserResponseDto MapToDto(ApplicationUser user, IList<string> roles)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName ?? string.Empty,
            UserName = user.UserName,
            IsActive = user.IsActive ?? true,
            LastLogin = user.LastLogin,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToList()
        };
    }
}
