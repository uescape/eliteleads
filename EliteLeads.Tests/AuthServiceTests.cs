// EliteLeads.Tests/AuthServiceTests.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EliteLeads.Tests;

public class AuthServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly Mock<IPermissionService> _permissionServiceMock;
    private readonly Mock<ISubscriptionRequestService> _subscriptionRequestServiceMock;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);

        var userStore = new UserStore<ApplicationUser, ApplicationRole, EliteLeadsDbContext, long>(_context);
        _userManager = new UserManager<ApplicationUser>(
            userStore, null!, new PasswordHasher<ApplicationUser>(), null!, null!, null!, null!, null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        // SignInManager is only exercised by LoginAsync, which these RegisterAsync tests never
        // call. Its dependencies are all interfaces (or IOptions<T>), so mocks/defaults are
        // sufficient here purely to satisfy AuthService's constructor.
        var contextAccessorMock = new Mock<IHttpContextAccessor>();
        var claimsFactoryMock = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var schemesMock = new Mock<IAuthenticationSchemeProvider>();
        var confirmationMock = new Mock<IUserConfirmation<ApplicationUser>>();
        _signInManager = new SignInManager<ApplicationUser>(
            _userManager, contextAccessorMock.Object, claimsFactoryMock.Object,
            Options.Create(new IdentityOptions()), NullLogger<SignInManager<ApplicationUser>>.Instance,
            schemesMock.Object, confirmationMock.Object);

        _permissionServiceMock = new Mock<IPermissionService>();
        _permissionServiceMock.Setup(x => x.GetUserPermissionsAsync(It.IsAny<long>()))
            .ReturnsAsync((IReadOnlySet<string>)new HashSet<string>());

        _subscriptionRequestServiceMock = new Mock<ISubscriptionRequestService>();

        var jwtSettings = Options.Create(new JwtSettings
        {
            SecretKey = "this-is-a-test-only-secret-key-that-is-long-enough",
            Issuer = "EliteLeadsTests",
            Audience = "EliteLeadsTests",
            ExpirationInMinutes = 60,
            RefreshTokenExpirationInDays = 7
        });

        _sut = new AuthService(
            _userManager, _signInManager, jwtSettings, _permissionServiceMock.Object,
            _subscriptionRequestServiceMock.Object, _context, NullLogger<AuthService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    /// <summary>
    /// RegisterAsync always calls _userManager.AddToRoleAsync(user, "Viewer"), which (per
    /// UserStore.AddToRoleAsync) requires a matching role row to already exist. This test's
    /// UserManager has a null ILookupNormalizer, so NormalizeName() is a no-op and the role
    /// lookup happens verbatim (matching the pattern in SubscriptionRequestServiceTests).
    /// </summary>
    private async Task SeedViewerRoleAsync()
    {
        _context.Roles.Add(new ApplicationRole { Id = 1, Name = "Viewer", NormalizedName = "Viewer", RoleName = "Viewer" });
        await _context.SaveChangesAsync();
    }

    private async Task<SubscriptionPlan> SeedPlanAsync(long planId, string name)
    {
        var plan = new SubscriptionPlan { PlanId = planId, PlanName = name, IsActive = true, QuotaResetType = "Monthly", MaxLeads = 10, MaxUsers = 1 };
        _context.SubscriptionPlans.Add(plan);
        await _context.SaveChangesAsync();
        return plan;
    }

    private static RegisterDto NewRegisterDto(string planChoice = "Free") => new()
    {
        FullName = "Test User",
        Email = $"user{Guid.NewGuid():N}@example.com",
        Password = "Password123!",
        ConfirmPassword = "Password123!",
        PlanChoice = planChoice
    };

    [Fact]
    public async Task RegisterAsync_NewUser_AssignsFreePlanAndActiveStatus()
    {
        await SeedViewerRoleAsync();
        var freePlan = await SeedPlanAsync(1, "Free");
        var dto = NewRegisterDto("Free");

        var result = await _sut.RegisterAsync(dto);

        Assert.True(result.Success, result.Message);
        var user = await _context.Users.SingleAsync(u => u.Email == dto.Email);
        Assert.Equal(freePlan.PlanId, user.SubscriptionPlanId);
        Assert.Equal("Active", user.SubscriptionStatus);
        Assert.NotNull(user.SubscriptionStart);
    }

    [Fact]
    public async Task RegisterAsync_NoFreePlanSeeded_StillSucceeds()
    {
        await SeedViewerRoleAsync();
        var dto = NewRegisterDto("Free");

        var result = await _sut.RegisterAsync(dto);

        Assert.True(result.Success, result.Message);
        var user = await _context.Users.SingleAsync(u => u.Email == dto.Email);
        Assert.Null(user.SubscriptionPlanId);
        Assert.Null(user.SubscriptionStatus);
    }

    [Fact]
    public async Task RegisterAsync_AgencyPlanChoiceWithoutAgencyName_SkipsSubscriptionRequestAndStillSucceeds()
    {
        await SeedViewerRoleAsync();
        var dto = NewRegisterDto("Agency");
        dto.AgencyName = null;

        var result = await _sut.RegisterAsync(dto);

        Assert.True(result.Success, result.Message);
        var user = await _context.Users.SingleAsync(u => u.Email == dto.Email);
        Assert.NotNull(user);
        _subscriptionRequestServiceMock.Verify(
            x => x.CreateAsync(It.IsAny<CreateSubscriptionRequestDto>(), It.IsAny<long>()),
            Times.Never());
    }

    [Fact]
    public async Task RegisterAsync_AgencyPlanChoiceWithBlankAgencyName_SkipsSubscriptionRequest()
    {
        await SeedViewerRoleAsync();
        var dto = NewRegisterDto("Agency");
        dto.AgencyName = "   ";

        var result = await _sut.RegisterAsync(dto);

        Assert.True(result.Success, result.Message);
        _subscriptionRequestServiceMock.Verify(
            x => x.CreateAsync(It.IsAny<CreateSubscriptionRequestDto>(), It.IsAny<long>()),
            Times.Never());
    }

    [Fact]
    public async Task RegisterAsync_AgencyPlanChoiceWithAgencyName_CreatesSubscriptionRequest()
    {
        await SeedViewerRoleAsync();
        var teamPlan = await SeedPlanAsync(3, "Team");
        _subscriptionRequestServiceMock
            .Setup(x => x.CreateAsync(It.IsAny<CreateSubscriptionRequestDto>(), It.IsAny<long>()))
            .ReturnsAsync(ApiResponse<SubscriptionRequestDto>.Ok(new SubscriptionRequestDto(), "Request submitted."));
        var dto = NewRegisterDto("Agency");
        dto.AgencyName = "Acme Agency";

        var result = await _sut.RegisterAsync(dto);

        Assert.True(result.Success, result.Message);
        _subscriptionRequestServiceMock.Verify(
            x => x.CreateAsync(
                It.Is<CreateSubscriptionRequestDto>(d => d.RequestedPlanId == teamPlan.PlanId && d.RequestedAgencyName == "Acme Agency"),
                It.IsAny<long>()),
            Times.Once());
    }
}
