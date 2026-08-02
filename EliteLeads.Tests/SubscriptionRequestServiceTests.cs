// EliteLeads.Tests/SubscriptionRequestServiceTests.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EliteLeads.Tests;

public class SubscriptionRequestServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SubscriptionRequestService _sut;

    public SubscriptionRequestServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);
        _notificationServiceMock = new Mock<INotificationService>();

        var userStore = new UserStore<ApplicationUser, ApplicationRole, EliteLeadsDbContext, long>(_context);
        _userManager = new UserManager<ApplicationUser>(
            userStore, null!, new PasswordHasher<ApplicationUser>(), null!, null!, null!, null!, null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        _sut = new SubscriptionRequestService(_context, _userManager, _notificationServiceMock.Object);
    }

    public void Dispose() => _context.Dispose();

    private async Task<SubscriptionPlan> SeedPlanAsync(long planId, string name = "Pro")
    {
        var plan = new SubscriptionPlan { PlanId = planId, PlanName = name, IsActive = true, QuotaResetType = "Monthly", MaxLeads = 500, MaxUsers = 1 };
        _context.SubscriptionPlans.Add(plan);
        await _context.SaveChangesAsync();
        return plan;
    }

    private async Task<ApplicationUser> SeedUserAsync(long userId, long? agencyId = null)
    {
        var user = new ApplicationUser { Id = userId, UserName = $"user{userId}", Email = $"user{userId}@example.com", AgencyId = agencyId };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task CreateAsync_ValidSoloPlanRequest_CreatesPendingRequest()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);

        var result = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        Assert.True(result.Success, result.Message);
        Assert.Equal("Pending", result.Data!.Status);
        var stored = await _context.SubscriptionRequests.SingleAsync();
        Assert.Equal(1, stored.UserId);
        Assert.Null(stored.RequestedAgencyName);
    }

    [Fact]
    public async Task CreateAsync_UserAlreadyHasPendingRequest_Fails()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        Assert.False(result.Success);
        Assert.Equal(1, await _context.SubscriptionRequests.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_AgencyRequestFromExistingAgencyMember_Fails()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1, agencyId: 99);

        var result = await _sut.CreateAsync(
            new CreateSubscriptionRequestDto { RequestedPlanId = 1, RequestedAgencyName = "Acme" }, userId: 1);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CreateAsync_InactivePlan_Fails()
    {
        var plan = await SeedPlanAsync(1);
        plan.IsActive = false;
        await _context.SaveChangesAsync();
        await SeedUserAsync(1);

        var result = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CreateAsync_NotifiesAllSuperAdmins()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);

        var admin = await SeedUserAsync(2);
        // Note: the UserManager in this test is constructed with a null ILookupNormalizer,
        // so NormalizeName() is a no-op and GetUsersInRoleAsync("SuperAdmin") looks up
        // NormalizedName == "SuperAdmin" verbatim (not the upper-invariant "SUPERADMIN").
        var role = new ApplicationRole { Id = 500, Name = "SuperAdmin", NormalizedName = "SuperAdmin", RoleName = "SuperAdmin" };
        _context.Roles.Add(role);
        _context.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<long> { UserId = admin.Id, RoleId = role.Id });
        await _context.SaveChangesAsync();

        await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        _notificationServiceMock.Verify(x => x.CreateAsync(
            admin.Id, It.IsAny<long>(), "SubscriptionRequestCreated", It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<long?>()),
            Times.Once());
    }

    [Fact]
    public async Task ApproveAsync_SoloPlanRequest_SetsUserPlanAndStatus()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(99); // reviewer
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.True(result.Success, result.Message);
        Assert.Equal("Approved", result.Data!.Status);
        var user = await _context.Users.SingleAsync(u => u.Id == 1);
        Assert.Equal(1, user.SubscriptionPlanId);
        Assert.Equal("Active", user.SubscriptionStatus);
    }

    [Fact]
    public async Task ApproveAsync_AlreadyProcessedRequest_Fails()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(99);
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);
        await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task ApproveAsync_NonExistentRequest_Fails()
    {
        var result = await _sut.ApproveAsync(9999, reviewerId: 1);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task ApproveAsync_DeactivatedUser_Fails()
    {
        await SeedPlanAsync(1);
        var user = await SeedUserAsync(1);
        await SeedUserAsync(99);
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);
        user.IsActive = false;
        await _context.SaveChangesAsync();

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.False(result.Success);
        var stillPending = await _context.SubscriptionRequests.SingleAsync();
        Assert.Equal("Pending", stillPending.Status);
    }
}
