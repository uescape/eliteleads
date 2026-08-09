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
        // SecurityStamp must be non-null for any UserManager operation that calls
        // UpdateUserAsync (e.g. AddToRoleAsync) — UserManager.ValidateUserAsync throws
        // "User security stamp cannot be null" otherwise. UserManager.CreateAsync would
        // normally generate this automatically; since we seed users directly via the
        // DbContext (bypassing CreateAsync), it must be set explicitly here.
        var user = new ApplicationUser { Id = userId, UserName = $"user{userId}", Email = $"user{userId}@example.com", AgencyId = agencyId, SecurityStamp = Guid.NewGuid().ToString() };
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
        // Default plan name is "Pro", so ApproveAsync's Sales Rep role grant fires — seed it.
        _context.Roles.Add(new ApplicationRole { Id = 700, Name = "Sales Rep", NormalizedName = "Sales Rep", RoleName = "Sales Rep" });
        await _context.SaveChangesAsync();
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.True(result.Success, result.Message);
        Assert.Equal("Approved", result.Data!.Status);
        var user = await _context.Users.SingleAsync(u => u.Id == 1);
        Assert.Equal(1, user.SubscriptionPlanId);
        Assert.Equal("Active", user.SubscriptionStatus);
    }

    [Fact]
    public async Task ApproveAsync_SoloProPlanRequest_GrantsSalesRepRole()
    {
        await SeedPlanAsync(1); // defaults to PlanName = "Pro"
        await SeedUserAsync(1);
        await SeedUserAsync(99); // reviewer
        _context.Roles.Add(new ApplicationRole { Id = 700, Name = "Sales Rep", NormalizedName = "Sales Rep", RoleName = "Sales Rep" });
        await _context.SaveChangesAsync();
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.True(result.Success, result.Message);
        var user2 = await _context.Users.SingleAsync(u => u.Id == 1);
        var roles = await _userManager.GetRolesAsync(user2);
        Assert.Contains("Sales Rep", roles);
    }

    [Fact]
    public async Task ApproveAsync_SoloFreePlanRequest_GrantsNoRole()
    {
        await SeedPlanAsync(1, "Free");
        await SeedUserAsync(1);
        await SeedUserAsync(99);
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.True(result.Success, result.Message);
        var user2 = await _context.Users.SingleAsync(u => u.Id == 1);
        var roles = await _userManager.GetRolesAsync(user2);
        Assert.Empty(roles);
    }

    [Fact]
    public async Task ApproveAsync_AlreadyProcessedRequest_Fails()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(99);
        // Default plan name is "Pro", so ApproveAsync's Sales Rep role grant fires — seed it.
        _context.Roles.Add(new ApplicationRole { Id = 700, Name = "Sales Rep", NormalizedName = "Sales Rep", RoleName = "Sales Rep" });
        await _context.SaveChangesAsync();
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

    [Fact]
    public async Task ApproveAsync_AgencyRequest_CreatesAgencyMigratesLeadsAndAssignsRoles()
    {
        var teamPlan = await SeedPlanAsync(2, "Team");
        teamPlan.MaxUsers = -1;
        await _context.SaveChangesAsync();
        var requester = await SeedUserAsync(1);
        await SeedUserAsync(99); // reviewer

        // A lead the requester already owns as a solo user (AgencyId null)
        _context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New" });
        _context.Leads.Add(new Lead { FirstName = "Pre", LastName = "Existing", OwnerId = 1, StatusId = 1, AgencyId = null, IsDeleted = false, CreatedAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();

        var created = await _sut.CreateAsync(
            new CreateSubscriptionRequestDto { RequestedPlanId = 2, RequestedAgencyName = "Acme Agency" }, userId: 1);

        // ApproveAsync's agency branch assigns these four roles via _userManager.AddToRoleAsync,
        // which (per UserStore.AddToRoleAsync) requires a matching role row to already exist —
        // seed them the same way CreateAsync_NotifiesAllSuperAdmins seeds "SuperAdmin" above,
        // since this test's UserManager has a null ILookupNormalizer (NormalizeName is a no-op,
        // so NormalizedName must match the role name verbatim).
        var rolesToSeed = new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" };
        var roleId = 600L;
        foreach (var roleName in rolesToSeed)
        {
            _context.Roles.Add(new ApplicationRole { Id = ++roleId, Name = roleName, NormalizedName = roleName, RoleName = roleName });
        }
        await _context.SaveChangesAsync();

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.True(result.Success, result.Message);
        var agency = await _context.Agencies.SingleAsync();
        Assert.Equal("Acme Agency", agency.AgencyName);
        Assert.Equal(1, agency.OwnerUserId);
        Assert.Equal(2, agency.SubscriptionPlanId);

        var user = await _context.Users.SingleAsync(u => u.Id == 1);
        Assert.Equal(agency.AgencyId, user.AgencyId);

        var lead = await _context.Leads.SingleAsync();
        Assert.Equal(agency.AgencyId, lead.AgencyId);

        var roles = await _userManager.GetRolesAsync(user);
        Assert.Contains("Admin", roles);
        Assert.Contains("Sales Manager", roles);
        Assert.Contains("Sales Rep", roles);
        Assert.Contains("Viewer", roles);
    }

    [Fact]
    public async Task ApproveAsync_AgencyRequest_UserAlreadyInAgency_FailsWithoutCreatingDuplicateAgency()
    {
        var teamPlan = await SeedPlanAsync(2, "Team");
        teamPlan.MaxUsers = -1;
        await _context.SaveChangesAsync();
        var requester = await SeedUserAsync(1);
        await SeedUserAsync(99); // reviewer

        var created = await _sut.CreateAsync(
            new CreateSubscriptionRequestDto { RequestedPlanId = 2, RequestedAgencyName = "Acme Agency" }, userId: 1);
        Assert.True(created.Success, created.Message);

        // Simulate a retry-after-partial-failure or a race: the user already belongs to an
        // agency by the time approval runs, even though (for this test) the request itself is
        // still Pending.
        requester.AgencyId = 12345;
        await _context.SaveChangesAsync();

        var result = await _sut.ApproveAsync(created.Data!.SubscriptionRequestId, reviewerId: 99);

        Assert.False(result.Success);
        Assert.Equal(0, await _context.Agencies.CountAsync());
        var stillPending = await _context.SubscriptionRequests.SingleAsync();
        Assert.Equal("Pending", stillPending.Status);
    }

    [Fact]
    public async Task RejectAsync_PendingRequest_SetsReasonAndStatus()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(99);
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        var result = await _sut.RejectAsync(created.Data!.SubscriptionRequestId, "Not eligible yet.", reviewerId: 99);

        Assert.True(result.Success, result.Message);
        Assert.Equal("Rejected", result.Data!.Status);
        Assert.Equal("Not eligible yet.", result.Data.RejectionReason);
    }

    [Fact]
    public async Task RejectAsync_ThenUserCanImmediatelyResubmit_NoCooldown()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(99);
        var created = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);
        await _sut.RejectAsync(created.Data!.SubscriptionRequestId, "Try again later.", reviewerId: 99);

        var resubmit = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);

        Assert.True(resubmit.Success, resubmit.Message);
    }

    [Fact]
    public async Task GetPendingAsync_ReturnsOnlyPendingRequests()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(2);
        await SeedUserAsync(99);
        var r1 = await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);
        await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 2);
        await _sut.RejectAsync(r1.Data!.SubscriptionRequestId, "no", reviewerId: 99);

        var pending = await _sut.GetPendingAsync();

        Assert.True(pending.Success);
        Assert.Single(pending.Data!);
        Assert.Equal(2, pending.Data![0].UserId);
    }

    [Fact]
    public async Task GetMyRequestsAsync_ReturnsOnlyThatUsersRequests()
    {
        await SeedPlanAsync(1);
        await SeedUserAsync(1);
        await SeedUserAsync(2);
        await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 1);
        await _sut.CreateAsync(new CreateSubscriptionRequestDto { RequestedPlanId = 1 }, userId: 2);

        var mine = await _sut.GetMyRequestsAsync(1);

        Assert.True(mine.Success);
        Assert.Single(mine.Data!);
        Assert.Equal(1, mine.Data![0].UserId);
    }
}
