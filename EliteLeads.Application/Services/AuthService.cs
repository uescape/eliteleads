using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EliteLeads.Application.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtSettings _jwtSettings;
    private readonly IPermissionService _permissionService;
    private readonly ISubscriptionRequestService _subscriptionRequestService;
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<JwtSettings> jwtSettings,
        IPermissionService permissionService,
        ISubscriptionRequestService subscriptionRequestService,
        EliteLeadsDbContext context,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtSettings = jwtSettings.Value;
        _permissionService = permissionService;
        _subscriptionRequestService = subscriptionRequestService;
        _context = context;
        _logger = logger;
    }

    public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return ApiResponse<AuthResponseDto>.Fail("Invalid email or password.");

        if (user.IsActive == false)
            return ApiResponse<AuthResponseDto>.Fail("Account is deactivated.");

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            return ApiResponse<AuthResponseDto>.Fail("Account is locked. Try again later.");

        if (!result.Succeeded)
            return ApiResponse<AuthResponseDto>.Fail("Invalid email or password.");

        // Update last login
        user.LastLogin = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        var authResponse = await GenerateAuthResponseAsync(user);
        return ApiResponse<AuthResponseDto>.Ok(authResponse, "Login successful.");
    }

    public async Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser != null)
            return ApiResponse<AuthResponseDto>.Fail("Email is already registered.");

        var freePlan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanName == "Free" && p.IsActive);

        var user = new ApplicationUser
        {
            UserName = dto.Email.Split('@')[0],
            Email = dto.Email,
            FullName = dto.FullName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
            LastLogin = DateTime.UtcNow
        };

        if (freePlan != null)
        {
            user.SubscriptionPlanId = freePlan.PlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;
        }

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<AuthResponseDto>.Fail("Registration failed.", errors);
        }

        // Assign default Viewer role
        await _userManager.AddToRoleAsync(user, "Viewer");

        if (dto.PlanChoice is "Pro" or "Agency")
        {
            // PlanChoice == "Agency" with a blank AgencyName would otherwise fall through to
            // SubscriptionRequestService.CreateAsync, which normalizes a blank
            // RequestedAgencyName to null — and null is the system's discriminator for "this
            // is a solo plan request," not an agency request. That would silently turn a
            // malformed Agency registration into a solo Team-plan request with no agency ever
            // created. The Angular form guards this client-side, but /api/auth/register is
            // anonymous, so direct API callers aren't protected by that. Registration itself
            // still succeeds (consistent with this method's tolerant handling of subscription
            // request failures below); we just skip creating a request that would have the
            // wrong shape.
            if (dto.PlanChoice == "Agency" && string.IsNullOrWhiteSpace(dto.AgencyName))
            {
                _logger.LogWarning(
                    "Registration for user {UserId} requested PlanChoice=Agency without an AgencyName; skipping subscription request creation.",
                    user.Id);
            }
            else
            {
                var planName = dto.PlanChoice == "Pro" ? "Pro" : "Team";
                var plan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanName == planName && p.IsActive);
                if (plan != null)
                {
                    var subscriptionRequestResult = await _subscriptionRequestService.CreateAsync(new CreateSubscriptionRequestDto
                    {
                        RequestedPlanId = plan.PlanId,
                        RequestedAgencyName = dto.PlanChoice == "Agency" ? dto.AgencyName : null
                    }, user.Id);

                    if (!subscriptionRequestResult.Success)
                    {
                        _logger.LogWarning(
                            "Subscription request creation failed for user {UserId} after registration: {Message}",
                            user.Id, subscriptionRequestResult.Message);
                    }
                }
            }
        }

        var authResponse = await GenerateAuthResponseAsync(user);
        return ApiResponse<AuthResponseDto>.Ok(authResponse, "Registration successful.");
    }

    public async Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(RefreshTokenDto dto)
    {
        var principal = GetPrincipalFromExpiredToken(dto.Token);
        if (principal == null)
            return ApiResponse<AuthResponseDto>.Fail("Invalid token.");

        var email = principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email))
            return ApiResponse<AuthResponseDto>.Fail("Invalid token.");

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || user.IsActive == false)
            return ApiResponse<AuthResponseDto>.Fail("Invalid token.");

        var authResponse = await GenerateAuthResponseAsync(user);
        return ApiResponse<AuthResponseDto>.Ok(authResponse, "Token refreshed.");
    }

    public async Task<List<string>> GetCurrentUserPermissionsAsync(long userId)
    {
        var perms = await _permissionService.GetUserPermissionsAsync(userId);
        return perms.ToList();
    }

    public async Task<ApiResponse<string>> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email);
        // Always return success to avoid email enumeration
        if (user == null || user.IsActive == false)
            return ApiResponse<string>.Ok(string.Empty, "If that email is registered, a reset link has been sent.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        // In production this token would be emailed. Returned here for demo/dev only.
        return ApiResponse<string>.Ok(token, "If that email is registered, a reset link has been sent.");
    }

    public async Task<ApiResponse<string>> ResetPasswordAsync(ResetPasswordDto dto)
    {
        if (dto.NewPassword != dto.ConfirmPassword)
            return ApiResponse<string>.Fail("Passwords do not match.");

        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null)
            return ApiResponse<string>.Fail("Invalid reset request.");

        var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<string>.Fail(errors.FirstOrDefault() ?? "Password reset failed.", errors);
        }

        return ApiResponse<string>.Ok(string.Empty, "Password reset successfully. You can now sign in.");
    }

    private async Task<AuthResponseDto> GenerateAuthResponseAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var token = GenerateJwtToken(user, roles);
        var refreshToken = GenerateRefreshToken();
        var permissions = await _permissionService.GetUserPermissionsAsync(user.Id);

        return new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken,
            Expiration = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            User = new UserInfoDto
            {
                Id = user.Id,
                Email = user.Email!,
                FullName = user.FullName ?? string.Empty,
                Roles = roles.ToList(),
                Permissions = permissions.ToList(),
                ThemePreferences = user.ThemePreferences
            }
        };
    }

    private string GenerateJwtToken(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, user.FullName ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("AgencyId", user.AgencyId?.ToString() ?? "")
        };

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationInMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    private ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = false, // Allow expired tokens for refresh
            ValidIssuer = _jwtSettings.Issuer,
            ValidAudience = _jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey))
        };

        try
        {
            var principal = new JwtSecurityTokenHandler()
                .ValidateToken(token, tokenValidationParameters, out var securityToken);

            if (securityToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                return null;

            return principal;
        }
        catch
        {
            return null;
        }
    }
}
