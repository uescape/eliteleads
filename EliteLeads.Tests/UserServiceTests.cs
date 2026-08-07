// EliteLeads.Tests/UserServiceTests.cs
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="UserService"/>, focused on the agency/self scoping rule enforced
/// by GetUserByIdAsync (mirrors the LeadService scoping rule: agency callers see only their own
/// agency's users, solo callers see only themselves, SuperAdmin bypasses scoping entirely).
/// </summary>
public class UserServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly UserService _sut;

    public UserServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);

        var userStore = new UserStore<ApplicationUser, ApplicationRole, EliteLeadsDbContext, long>(_context);
        _userManager = new UserManager<ApplicationUser>(
            userStore, null!, new PasswordHasher<ApplicationUser>(), null!, null!, null!, null!, null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        var roleStore = new RoleStore<ApplicationRole, EliteLeadsDbContext, long>(_context);
        _roleManager = new RoleManager<ApplicationRole>(
            roleStore, Array.Empty<IRoleValidator<ApplicationRole>>(), null!, null!,
            NullLogger<RoleManager<ApplicationRole>>.Instance);

        _sut = new UserService(_userManager, _roleManager, _context);
    }

    public void Dispose() => _context.Dispose();

    private async Task<ApplicationUser> SeedUserAsync(long userId, long? agencyId)
    {
        // SecurityStamp must be non-null for UserManager operations that validate the user
        // (see the identical note in SubscriptionRequestServiceTests); harmless here but kept
        // for consistency with the established convention in this test suite.
        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"user{userId}",
            Email = $"user{userId}@example.com",
            AgencyId = agencyId,
            SecurityStamp = Guid.NewGuid().ToString()
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task GetUserByIdAsync_TargetInDifferentAgency_ReturnsFailure()
    {
        var target = await SeedUserAsync(userId: 1, agencyId: 1);

        var result = await _sut.GetUserByIdAsync(target.Id, callerUserId: 99, callerAgencyId: 2, callerIsSuperAdmin: false);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task GetUserByIdAsync_TargetInSameAgency_ReturnsUser()
    {
        var target = await SeedUserAsync(userId: 1, agencyId: 1);

        var result = await _sut.GetUserByIdAsync(target.Id, callerUserId: 99, callerAgencyId: 1, callerIsSuperAdmin: false);

        Assert.True(result.Success, result.Message);
        Assert.Equal(target.Id, result.Data!.Id);
    }

    [Fact]
    public async Task GetUserByIdAsync_SoloCallerRequestsOwnRecord_ReturnsUser()
    {
        var solo = await SeedUserAsync(userId: 7, agencyId: null);

        var result = await _sut.GetUserByIdAsync(solo.Id, callerUserId: 7, callerAgencyId: null, callerIsSuperAdmin: false);

        Assert.True(result.Success, result.Message);
        Assert.Equal(solo.Id, result.Data!.Id);
    }

    [Fact]
    public async Task GetUserByIdAsync_SoloCallerRequestsAnotherUser_ReturnsFailure()
    {
        var otherSolo = await SeedUserAsync(userId: 8, agencyId: null);

        var result = await _sut.GetUserByIdAsync(otherSolo.Id, callerUserId: 7, callerAgencyId: null, callerIsSuperAdmin: false);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task GetUserByIdAsync_CallerIsSuperAdmin_ReturnsAnyUser()
    {
        var target = await SeedUserAsync(userId: 1, agencyId: 1);

        var result = await _sut.GetUserByIdAsync(target.Id, callerUserId: 99, callerAgencyId: 2, callerIsSuperAdmin: true);

        Assert.True(result.Success, result.Message);
        Assert.Equal(target.Id, result.Data!.Id);
    }
}
