# Subscription Request → Approval → Agency Creation Lifecycle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let a user request Pro or Agency tier (naming their agency if requesting Agency), have a Super Admin approve/reject the request, and on approval activate the plan or create the agency, migrate the user's leads into it, and promote them — closing the gap identified in `docs/SUBSCRIPTION_AGENCY_LIFECYCLE_GAP_ANALYSIS.md`.

**Architecture:** One new entity (`SubscriptionRequest`, plain-string `Status` matching codebase convention) backs a new service/controller pair. Two Angular entry points (Pricing page CTA, registration plan choice) create requests; a new Super Admin queue screen approves/rejects them. Existing `NotificationService`, `AgencyDashboardService`/`AgencyMembers` screens, and role-assignment mechanics (`AddToRoleAsync` loop) are reused as-is.

**Tech Stack:** ASP.NET Core Web API, EF Core (Code First), ASP.NET Identity, Angular standalone components + PrimeNG, xUnit + EF InMemory + Moq.

## Global Constraints

- No payment gateway — approval is a manual Super Admin action only.
- `SubscriptionRequest.Status` is a plain `string` (`Pending`/`Approved`/`Rejected`), not an enum — matches `WebhookEventQueue`/`PayoutRecord`/`LeadTask` convention.
- Whether a request is solo-plan or agency-upgrade is inferred from `RequestedAgencyName` being non-null — no separate request-type field.
- A user may have at most one `Pending` request at a time (service-enforced). Resubmission after rejection is immediate, no cooldown.
- Changing an *existing* agency's plan stays out of scope (already handled by `SuperAdminService.UpdateAgencyPlanAsync`).
- Migrations command: `dotnet ef migrations add <Name> --project EliteLeads.Infrastructure --startup-project EliteLeads.API` (DbContext lives in `EliteLeads.Infrastructure`, but `MigrationsAssembly("EliteLeads.API")` in `Program.cs:37` means files land in `EliteLeads.API/Migrations`).
- Full spec: `docs/superpowers/specs/2026-07-24-subscription-agency-lifecycle-design.md`.

---

### Task 1: `SubscriptionRequest` entity, DbContext registration, migration

**Files:**
- Create: `EliteLeads.Core/Entities/SubscriptionRequest.cs`
- Modify: `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs` (add `DbSet`, add fluent config block, add to `OnModelCreating`)
- Create: migration via `dotnet ef migrations add AddSubscriptionRequests`

**Interfaces:**
- Produces: `SubscriptionRequest` entity with `SubscriptionRequestId`, `UserId`, `RequestedPlanId`, `RequestedAgencyName`, `Status`, `RejectionReason`, `ReviewedBy`, `ReviewedAt`, `CreatedAt`, navigation properties `User`, `RequestedPlan`, `ReviewedByNavigation`. Used by all later tasks.

- [ ] **Step 1: Create the entity**

```csharp
// EliteLeads.Core/Entities/SubscriptionRequest.cs
namespace EliteLeads.Domain.Entities;

public class SubscriptionRequest
{
    public long SubscriptionRequestId { get; set; }
    public long UserId { get; set; }
    public long RequestedPlanId { get; set; }
    public string? RequestedAgencyName { get; set; }
    public string Status { get; set; } = "Pending"; // Pending / Approved / Rejected
    public string? RejectionReason { get; set; }
    public long? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ApplicationUser User { get; set; } = null!;
    public virtual SubscriptionPlan RequestedPlan { get; set; } = null!;
    public virtual ApplicationUser? ReviewedByNavigation { get; set; }
}
```

- [ ] **Step 2: Register the DbSet**

In `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`, find the line `public virtual DbSet<ContactSubmission> ContactSubmissions { get; set; }` (around line 84) and add directly after it:

```csharp
        public virtual DbSet<SubscriptionRequest> SubscriptionRequests { get; set; }
```

- [ ] **Step 3: Add fluent configuration**

In the same file, inside `OnModelCreating`, after the existing `builder.Entity<ContactSubmission>` block (or, if there isn't one, anywhere alongside the other `builder.Entity<...>` calls), add:

```csharp
            builder.Entity<SubscriptionRequest>(entity =>
            {
                entity.HasKey(e => e.SubscriptionRequestId);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.RequestedAgencyName).HasMaxLength(200);
                entity.Property(e => e.RejectionReason).HasMaxLength(500);

                entity.HasIndex(e => new { e.UserId, e.Status });
                entity.HasIndex(e => e.Status);

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FkSubscriptionRequestsUser");

                entity.HasOne(d => d.RequestedPlan)
                    .WithMany()
                    .HasForeignKey(d => d.RequestedPlanId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FkSubscriptionRequestsPlan");

                entity.HasOne(d => d.ReviewedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.ReviewedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FkSubscriptionRequestsReviewer");
            });
```

- [ ] **Step 4: Generate and apply the migration**

Run: `dotnet ef migrations add AddSubscriptionRequests --project EliteLeads.Infrastructure --startup-project EliteLeads.API`
Expected: a new file appears under `EliteLeads.API/Migrations/` named `<timestamp>_AddSubscriptionRequests.cs`, containing `migrationBuilder.CreateTable(name: "SubscriptionRequests", ...)`.

Run: `dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API`
Expected: `Done.` with no errors; the `SubscriptionRequests` table now exists in `EliteLeadsDB`.

- [ ] **Step 5: Build to confirm no compile errors**

Run: `dotnet build EliteLeads.Infrastructure`
Expected: `Build succeeded.`

- [ ] **Step 6: Commit**

```bash
git add EliteLeads.Core/Entities/SubscriptionRequest.cs EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs EliteLeads.API/Migrations/
git commit -m "feat: add SubscriptionRequest entity and migration"
```

---

### Task 2: DTOs

**Files:**
- Create: `EliteLeads.Application/DTOs/SubscriptionRequestDto.cs`

**Interfaces:**
- Consumes: nothing.
- Produces: `CreateSubscriptionRequestDto`, `SubscriptionRequestDto`, `RejectSubscriptionRequestDto` — used by Task 3's service and Task 7's controller.

- [ ] **Step 1: Write the DTO file**

```csharp
// EliteLeads.Application/DTOs/SubscriptionRequestDto.cs
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class CreateSubscriptionRequestDto
{
    [Required]
    public long RequestedPlanId { get; set; }

    [MaxLength(200)]
    public string? RequestedAgencyName { get; set; }
}

public class SubscriptionRequestDto
{
    public long SubscriptionRequestId { get; set; }
    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public long RequestedPlanId { get; set; }
    public string RequestedPlanName { get; set; } = string.Empty;
    public string? RequestedAgencyName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class RejectSubscriptionRequestDto
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}
```

- [ ] **Step 2: Build to confirm no compile errors**

Run: `dotnet build EliteLeads.Application`
Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/DTOs/SubscriptionRequestDto.cs
git commit -m "feat: add SubscriptionRequest DTOs"
```

---

### Task 3: `ISubscriptionRequestService.CreateAsync` + guards

**Files:**
- Create: `EliteLeads.Application/Interfaces/ISubscriptionRequestService.cs`
- Create: `EliteLeads.Application/Services/SubscriptionRequestService.cs`
- Create: `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`

**Interfaces:**
- Consumes: `EliteLeadsDbContext` (constructor), `UserManager<ApplicationUser>` (constructor), `INotificationService.CreateAsync(long userId, long agencyId, string type, string title, string message, string? entityType = null, long? entityId = null)` (from `EliteLeads.Application.Interfaces`).
- Produces: `ISubscriptionRequestService.CreateAsync(CreateSubscriptionRequestDto dto, long userId) : Task<ApiResponse<SubscriptionRequestDto>>` — used by Task 7's controller.

- [ ] **Step 1: Write the interface**

```csharp
// EliteLeads.Application/Interfaces/ISubscriptionRequestService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ISubscriptionRequestService
{
    Task<ApiResponse<SubscriptionRequestDto>> CreateAsync(CreateSubscriptionRequestDto dto, long userId);
    Task<ApiResponse<List<SubscriptionRequestDto>>> GetPendingAsync();
    Task<ApiResponse<List<SubscriptionRequestDto>>> GetMyRequestsAsync(long userId);
    Task<ApiResponse<SubscriptionRequestDto>> ApproveAsync(long requestId, long reviewerId);
    Task<ApiResponse<SubscriptionRequestDto>> RejectAsync(long requestId, string reason, long reviewerId);
}
```

- [ ] **Step 2: Write the failing test for `CreateAsync`**

```csharp
// EliteLeads.Tests/SubscriptionRequestServiceTests.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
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
}
```

- [ ] **Step 3: Run the tests to verify they fail**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: compile error (`SubscriptionRequestService` does not exist yet) — confirms the tests are wired to a real, not-yet-built class.

- [ ] **Step 4: Implement `SubscriptionRequestService.CreateAsync`**

```csharp
// EliteLeads.Application/Services/SubscriptionRequestService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class SubscriptionRequestService : ISubscriptionRequestService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;

    public SubscriptionRequestService(
        EliteLeadsDbContext context,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
    }

    public async Task<ApiResponse<SubscriptionRequestDto>> CreateAsync(CreateSubscriptionRequestDto dto, long userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("User not found.");

        var plan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanId == dto.RequestedPlanId && p.IsActive);
        if (plan == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Plan not found or inactive.");

        var hasPending = await _context.SubscriptionRequests
            .AnyAsync(r => r.UserId == userId && r.Status == "Pending");
        if (hasPending)
            return ApiResponse<SubscriptionRequestDto>.Fail("You already have a pending request.");

        if (!string.IsNullOrWhiteSpace(dto.RequestedAgencyName) && user.AgencyId != null)
            return ApiResponse<SubscriptionRequestDto>.Fail("You are already part of an agency.");

        var request = new SubscriptionRequest
        {
            UserId = userId,
            RequestedPlanId = dto.RequestedPlanId,
            RequestedAgencyName = string.IsNullOrWhiteSpace(dto.RequestedAgencyName) ? null : dto.RequestedAgencyName.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _context.SubscriptionRequests.Add(request);
        await _context.SaveChangesAsync();

        var superAdmins = await _userManager.GetUsersInRoleAsync("SuperAdmin");
        foreach (var admin in superAdmins)
        {
            await _notificationService.CreateAsync(
                admin.Id, admin.AgencyId ?? 0, "SubscriptionRequestCreated",
                "New subscription request",
                $"{user.FullName ?? user.Email} requested {plan.PlanName}" +
                    (request.RequestedAgencyName != null ? $" (agency: {request.RequestedAgencyName})" : "") + ".",
                nameof(SubscriptionRequest), request.SubscriptionRequestId);
        }

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, user, plan), "Request submitted.");
    }

    private static SubscriptionRequestDto MapToDto(SubscriptionRequest r, ApplicationUser user, SubscriptionPlan plan)
    {
        return new SubscriptionRequestDto
        {
            SubscriptionRequestId = r.SubscriptionRequestId,
            UserId = r.UserId,
            UserFullName = user.FullName ?? user.Email ?? string.Empty,
            UserEmail = user.Email ?? string.Empty,
            RequestedPlanId = r.RequestedPlanId,
            RequestedPlanName = plan.PlanName,
            RequestedAgencyName = r.RequestedAgencyName,
            Status = r.Status,
            RejectionReason = r.RejectionReason,
            CreatedAt = r.CreatedAt,
            ReviewedAt = r.ReviewedAt
        };
    }
}
```

- [ ] **Step 5: Run the tests to verify they pass**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: `Passed! - Failed: 0, Passed: 4`

- [ ] **Step 6: Register the service in DI**

In `EliteLeads.API/Program.cs`, find `builder.Services.AddScoped<IContactSubmissionService, ContactSubmissionService>();` (around line 176) and add directly after it:

```csharp
builder.Services.AddScoped<ISubscriptionRequestService, SubscriptionRequestService>();
```

- [ ] **Step 7: Build the API project to confirm DI wiring compiles**

Run: `dotnet build EliteLeads.API`
Expected: `Build succeeded.`

- [ ] **Step 8: Commit**

```bash
git add EliteLeads.Application/Interfaces/ISubscriptionRequestService.cs EliteLeads.Application/Services/SubscriptionRequestService.cs EliteLeads.Tests/SubscriptionRequestServiceTests.cs EliteLeads.API/Program.cs
git commit -m "feat: add SubscriptionRequestService.CreateAsync with duplicate/agency-member guards"
```

---

### Task 4: `ApproveAsync` — solo-plan path

**Files:**
- Modify: `EliteLeads.Application/Services/SubscriptionRequestService.cs`
- Modify: `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`

**Interfaces:**
- Consumes: `SubscriptionRequestService` fields from Task 3 (`_context`, `_userManager`, `_notificationService`).
- Produces: `ApproveAsync(long requestId, long reviewerId) : Task<ApiResponse<SubscriptionRequestDto>>` (solo-plan branch only — agency branch added in Task 5).

- [ ] **Step 1: Write the failing tests**

Add to `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`, inside the class:

```csharp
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
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: 4 new tests FAIL with "does not contain a definition for 'ApproveAsync'" (compile error) since `ApproveAsync` doesn't exist on the class yet — only the interface declares it.

- [ ] **Step 3: Implement the solo-plan branch of `ApproveAsync`**

Add to `SubscriptionRequestService`, after `CreateAsync`:

```csharp
    public async Task<ApiResponse<SubscriptionRequestDto>> ApproveAsync(long requestId, long reviewerId)
    {
        var request = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .FirstOrDefaultAsync(r => r.SubscriptionRequestId == requestId);

        if (request == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Request not found.");
        if (request.Status != "Pending")
            return ApiResponse<SubscriptionRequestDto>.Fail("Request already processed.");

        var user = request.User;
        if (user.IsActive == false)
            return ApiResponse<SubscriptionRequestDto>.Fail("User is deactivated.");

        if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))
        {
            user.SubscriptionPlanId = request.RequestedPlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;
        }

        request.Status = "Approved";
        request.ReviewedBy = reviewerId;
        request.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            user.Id, user.AgencyId ?? 0, "SubscriptionRequestApproved",
            "Subscription request approved",
            $"Your request for {request.RequestedPlan.PlanName} has been approved.",
            nameof(SubscriptionRequest), request.SubscriptionRequestId);

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, user, request.RequestedPlan), "Request approved.");
    }
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: `Passed! - Failed: 0, Passed: 8`

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/Services/SubscriptionRequestService.cs EliteLeads.Tests/SubscriptionRequestServiceTests.cs
git commit -m "feat: implement solo-plan approval in SubscriptionRequestService"
```

---

### Task 5: `ApproveAsync` — agency path (create agency, migrate leads, assign roles)

**Files:**
- Modify: `EliteLeads.Application/Services/SubscriptionRequestService.cs`
- Modify: `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`

**Interfaces:**
- Consumes: `Agency` entity (`AgencyId`, `AgencyName`, `OwnerUserId`, `SubscriptionPlanId`, `SubscriptionStatus`, `SubscriptionStart`, `MaxUsers`, `IsActive`, `CreatedAt` — from `EliteLeads.Core/Entities/Agency.cs`), `Lead.AgencyId`/`Lead.OwnerId` (from `EliteLeads.Core/Entities/Lead.cs`), `_userManager.AddToRoleAsync(ApplicationUser, string)`, `_userManager.RemoveFromRoleAsync(ApplicationUser, string)`, `_userManager.IsInRoleAsync(ApplicationUser, string)`.
- Produces: extends `ApproveAsync` from Task 4 with the agency branch.

- [ ] **Step 1: Write the failing test**

Add to `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run the test to verify it fails**

Run: `dotnet test --filter "FullyQualifiedName~ApproveAsync_AgencyRequest_CreatesAgencyMigratesLeadsAndAssignsRoles"`
Expected: FAIL — `agency` query throws (no `Agencies` row created yet), since the agency branch of `ApproveAsync` doesn't exist.

- [ ] **Step 3: Implement the agency branch**

In `SubscriptionRequestService.ApproveAsync`, replace the `if (string.IsNullOrWhiteSpace(...))` block with:

```csharp
        if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))
        {
            user.SubscriptionPlanId = request.RequestedPlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;
        }
        else
        {
            var agency = new Agency
            {
                AgencyName = request.RequestedAgencyName,
                OwnerUserId = user.Id,
                SubscriptionPlanId = request.RequestedPlanId,
                SubscriptionStatus = "Active",
                SubscriptionStart = DateTime.UtcNow,
                MaxUsers = request.RequestedPlan.MaxUsers,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.Agencies.Add(agency);
            await _context.SaveChangesAsync();

            user.AgencyId = agency.AgencyId;

            await _context.Leads
                .Where(l => l.OwnerId == user.Id && l.AgencyId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.AgencyId, agency.AgencyId));

            foreach (var role in new[] { "Admin", "Sales Manager", "Sales Rep", "Viewer" })
            {
                if (!await _userManager.IsInRoleAsync(user, role))
                    await _userManager.AddToRoleAsync(user, role);
            }
        }
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: `Passed! - Failed: 0, Passed: 9`

- [ ] **Step 5: Run the full test suite to check for regressions**

Run: `dotnet test`
Expected: all tests pass (previous count was 96 before Task 3–5 added 9 new ones — expect 105, all passing).

- [ ] **Step 6: Commit**

```bash
git add EliteLeads.Application/Services/SubscriptionRequestService.cs EliteLeads.Tests/SubscriptionRequestServiceTests.cs
git commit -m "feat: implement agency-creation approval path with lead migration and role assignment"
```

---

### Task 6: `RejectAsync`, `GetPendingAsync`, `GetMyRequestsAsync`

**Files:**
- Modify: `EliteLeads.Application/Services/SubscriptionRequestService.cs`
- Modify: `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`

**Interfaces:**
- Produces: `RejectAsync`, `GetPendingAsync`, `GetMyRequestsAsync` — used by Task 7's controller.

- [ ] **Step 1: Write the failing tests**

Add to `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: compile errors for `RejectAsync`/`GetPendingAsync`/`GetMyRequestsAsync` not existing on the class.

- [ ] **Step 3: Implement the three methods**

Add to `SubscriptionRequestService`, after `ApproveAsync`:

```csharp
    public async Task<ApiResponse<SubscriptionRequestDto>> RejectAsync(long requestId, string reason, long reviewerId)
    {
        var request = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .FirstOrDefaultAsync(r => r.SubscriptionRequestId == requestId);

        if (request == null)
            return ApiResponse<SubscriptionRequestDto>.Fail("Request not found.");
        if (request.Status != "Pending")
            return ApiResponse<SubscriptionRequestDto>.Fail("Request already processed.");

        request.Status = "Rejected";
        request.RejectionReason = reason;
        request.ReviewedBy = reviewerId;
        request.ReviewedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _notificationService.CreateAsync(
            request.User.Id, request.User.AgencyId ?? 0, "SubscriptionRequestRejected",
            "Subscription request rejected",
            $"Your request for {request.RequestedPlan.PlanName} was rejected: {reason}",
            nameof(SubscriptionRequest), request.SubscriptionRequestId);

        return ApiResponse<SubscriptionRequestDto>.Ok(MapToDto(request, request.User, request.RequestedPlan), "Request rejected.");
    }

    public async Task<ApiResponse<List<SubscriptionRequestDto>>> GetPendingAsync()
    {
        var requests = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .Where(r => r.Status == "Pending")
            .OrderBy(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<SubscriptionRequestDto>>.Ok(
            requests.Select(r => MapToDto(r, r.User, r.RequestedPlan)).ToList());
    }

    public async Task<ApiResponse<List<SubscriptionRequestDto>>> GetMyRequestsAsync(long userId)
    {
        var requests = await _context.SubscriptionRequests
            .Include(r => r.User)
            .Include(r => r.RequestedPlan)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return ApiResponse<List<SubscriptionRequestDto>>.Ok(
            requests.Select(r => MapToDto(r, r.User, r.RequestedPlan)).ToList());
    }
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `dotnet test --filter "FullyQualifiedName~SubscriptionRequestServiceTests"`
Expected: `Passed! - Failed: 0, Passed: 13`

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/Services/SubscriptionRequestService.cs EliteLeads.Tests/SubscriptionRequestServiceTests.cs
git commit -m "feat: implement reject/list methods on SubscriptionRequestService"
```

---

### Task 7: Controller

**Files:**
- Create: `EliteLeads.API/Controllers/SubscriptionRequestsController.cs`

**Interfaces:**
- Consumes: `ISubscriptionRequestService` (all 5 methods from Tasks 3–6).
- Produces: the 5 HTTP endpoints listed in the spec, used by Angular services in Tasks 9 and 12.

- [ ] **Step 1: Write the controller**

```csharp
// EliteLeads.API/Controllers/SubscriptionRequestsController.cs
using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/subscription-requests")]
[Authorize]
public class SubscriptionRequestsController : ControllerBase
{
    private readonly ISubscriptionRequestService _service;

    public SubscriptionRequestsController(ISubscriptionRequestService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionRequestDto dto)
    {
        var result = await _service.CreateAsync(dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine()
    {
        var result = await _service.GetMyRequestsAsync(GetCurrentUserId());
        return Ok(result);
    }

    [HttpGet("~/api/super-admin/subscription-requests")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GetPending()
    {
        var result = await _service.GetPendingAsync();
        return Ok(result);
    }

    [HttpPut("~/api/super-admin/subscription-requests/{id:long}/approve")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Approve(long id)
    {
        var result = await _service.ApproveAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPut("~/api/super-admin/subscription-requests/{id:long}/reject")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> Reject(long id, [FromBody] RejectSubscriptionRequestDto dto)
    {
        var result = await _service.RejectAsync(id, dto.Reason, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
```

- [ ] **Step 2: Build**

Run: `dotnet build EliteLeads.API`
Expected: `Build succeeded.`

- [ ] **Step 3: Manual smoke test via Swagger**

Start the API (`dotnet run --project EliteLeads.API`), open `https://localhost:7100/swagger`, confirm `SubscriptionRequests` group appears with all 5 endpoints listed and correct route templates (`/api/subscription-requests`, `/api/subscription-requests/mine`, `/api/super-admin/subscription-requests`, `/api/super-admin/subscription-requests/{id}/approve`, `/api/super-admin/subscription-requests/{id}/reject`).

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Controllers/SubscriptionRequestsController.cs
git commit -m "feat: add SubscriptionRequestsController"
```

---

### Task 8: Registration integration (`RegisterDto` + `AuthService`)

**Files:**
- Modify: `EliteLeads.Application/DTOs/RegisterDto.cs`
- Modify: `EliteLeads.Application/Services/AuthService.cs:59-88` (`RegisterAsync`)

**Interfaces:**
- Consumes: `ISubscriptionRequestService.CreateAsync` (Task 3).
- Produces: `RegisterDto.PlanChoice`, `RegisterDto.AgencyName` — consumed by Task 11's Angular register component.

- [ ] **Step 1: Add fields to `RegisterDto`**

```csharp
// EliteLeads.Application/DTOs/RegisterDto.cs — add inside the class, after ConfirmPassword
    public string PlanChoice { get; set; } = "Free"; // Free | Pro | Agency

    [MaxLength(200)]
    public string? AgencyName { get; set; }
```

- [ ] **Step 2: Inject `ISubscriptionRequestService` and `EliteLeadsDbContext` into `AuthService`**

In `EliteLeads.Application/Services/AuthService.cs`, update the constructor:

```csharp
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtSettings _jwtSettings;
    private readonly IPermissionService _permissionService;
    private readonly ISubscriptionRequestService _subscriptionRequestService;
    private readonly EliteLeadsDbContext _context;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptions<JwtSettings> jwtSettings,
        IPermissionService permissionService,
        ISubscriptionRequestService subscriptionRequestService,
        EliteLeadsDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtSettings = jwtSettings.Value;
        _permissionService = permissionService;
        _subscriptionRequestService = subscriptionRequestService;
        _context = context;
    }
```

Add `using EliteLeads.Application.DTOs;` and `using EliteLeads.Infrastructure.Data;` at the top of the file if not already present.

- [ ] **Step 3: Call the request service from `RegisterAsync`**

In `RegisterAsync`, replace:

```csharp
        // Assign default Viewer role
        await _userManager.AddToRoleAsync(user, "Viewer");

        var authResponse = await GenerateAuthResponseAsync(user);
        return ApiResponse<AuthResponseDto>.Ok(authResponse, "Registration successful.");
```

with:

```csharp
        // Assign default Viewer role
        await _userManager.AddToRoleAsync(user, "Viewer");

        if (dto.PlanChoice is "Pro" or "Agency")
        {
            var planName = dto.PlanChoice == "Pro" ? "Pro" : "Team";
            var plan = await _context.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanName == planName && p.IsActive);
            if (plan != null)
            {
                await _subscriptionRequestService.CreateAsync(new CreateSubscriptionRequestDto
                {
                    RequestedPlanId = plan.PlanId,
                    RequestedAgencyName = dto.PlanChoice == "Agency" ? dto.AgencyName : null
                }, user.Id);
            }
        }

        var authResponse = await GenerateAuthResponseAsync(user);
        return ApiResponse<AuthResponseDto>.Ok(authResponse, "Registration successful.");
```

Add `using Microsoft.EntityFrameworkCore;` at the top of the file if not already present (needed for `FirstOrDefaultAsync`).

- [ ] **Step 4: Build**

Run: `dotnet build EliteLeads.API`
Expected: `Build succeeded.`

- [ ] **Step 5: Run the full backend test suite**

Run: `dotnet test`
Expected: all tests pass (no existing `AuthService` tests exist in this codebase, so no test changes are needed here — confirmed by `EliteLeads.Tests` containing no `AuthServiceTests.cs`).

- [ ] **Step 6: Commit**

```bash
git add EliteLeads.Application/DTOs/RegisterDto.cs EliteLeads.Application/Services/AuthService.cs
git commit -m "feat: wire Pro/Agency plan choice into registration"
```

---

### Task 9: Angular — subscription request service + models

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/subscription-request.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/subscription-request.service.ts`

**Interfaces:**
- Consumes: `ApiResponse<T>` (`core/models/api-response.model.ts`), `environment.apiUrl`.
- Produces: `SubscriptionRequestDto`, `SubscriptionRequestService` with `create`, `getMine`, `getPending`, `approve`, `reject` — used by Tasks 10, 11, 12, 13.

- [ ] **Step 1: Write the model**

```typescript
// frontend/eliteleads-ui/src/app/core/models/subscription-request.model.ts
export interface SubscriptionRequestDto {
  subscriptionRequestId: number;
  userId: number;
  userFullName: string;
  userEmail: string;
  requestedPlanId: number;
  requestedPlanName: string;
  requestedAgencyName: string | null;
  status: string;
  rejectionReason: string | null;
  createdAt: string;
  reviewedAt: string | null;
}
```

- [ ] **Step 2: Write the service**

```typescript
// frontend/eliteleads-ui/src/app/core/services/subscription-request.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { SubscriptionRequestDto } from '../models/subscription-request.model';

@Injectable({ providedIn: 'root' })
export class SubscriptionRequestService {
  private readonly base = `${environment.apiUrl}/subscription-requests`;
  private readonly superAdminBase = `${environment.apiUrl}/super-admin/subscription-requests`;

  constructor(private http: HttpClient) {}

  create(requestedPlanId: number, requestedAgencyName?: string): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.post<ApiResponse<SubscriptionRequestDto>>(this.base, { requestedPlanId, requestedAgencyName });
  }

  getMine(): Observable<ApiResponse<SubscriptionRequestDto[]>> {
    return this.http.get<ApiResponse<SubscriptionRequestDto[]>>(`${this.base}/mine`);
  }

  getPending(): Observable<ApiResponse<SubscriptionRequestDto[]>> {
    return this.http.get<ApiResponse<SubscriptionRequestDto[]>>(this.superAdminBase);
  }

  approve(id: number): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.put<ApiResponse<SubscriptionRequestDto>>(`${this.superAdminBase}/${id}/approve`, {});
  }

  reject(id: number, reason: string): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.put<ApiResponse<SubscriptionRequestDto>>(`${this.superAdminBase}/${id}/reject`, { reason });
  }
}
```

- [ ] **Step 3: Confirm the Angular app still compiles**

Run: `cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -30`
Expected: build completes with no new errors (existing template warnings unrelated to this change are fine).

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/subscription-request.model.ts frontend/eliteleads-ui/src/app/core/services/subscription-request.service.ts
git commit -m "feat: add Angular SubscriptionRequestService and model"
```

---

### Task 10: Angular — Pricing page CTA rewire

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/pricing/pricing.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/pricing/pricing.component.html` (only the CTA button markup for the Pro/Team cards)

**Interfaces:**
- Consumes: `SubscriptionRequestService.create` (Task 9), `SubscriptionRequestService.getMine` (Task 9).

- [ ] **Step 1: Update the component**

In `pricing.component.ts`, add the import and inject the service:

```typescript
import { SubscriptionRequestService } from '../../core/services/subscription-request.service';
```

Add a field and update the constructor:

```typescript
  hasPendingRequest = false;

  constructor(
    private authService: AuthService,
    private userService: UserService,
    private subscriptionRequestService: SubscriptionRequestService
  ) {}
```

In `ngOnInit`, after the existing `getMyPlan()` subscribe block, add:

```typescript
    if (this.isAuthenticated) {
      this.subscriptionRequestService.getMine().subscribe({
        next: (res) => {
          this.hasPendingRequest = !!res.data?.some(r => r.status === 'Pending');
        },
        error: () => {}
      });
    }
```

Replace the `getCtaLabel` method:

```typescript
  getCtaLabel(planName: string): string {
    if (!this.isAuthenticated) {
      if (planName === 'Free') return 'Get Started Free';
      if (planName === 'Pro') return 'Start Free Trial';
      return 'Contact Sales';
    }
    if (this.isCurrentPlan(planName)) return `✓ Your Current Plan`;
    if (this.hasPendingRequest) return 'Request Pending';
    if (planName === 'Free' && this.currentPlanName !== '') return 'Downgrade to Free';
    if (planName === 'Pro') return 'Request Pro';
    if (planName === 'Team') return 'Request Agency Upgrade';
    return 'Contact Sales';
  }
```

Add a new method `requestUpgrade`, and remove `getCtaRoute` (replaced by direct calls from the template):

```typescript
  requestUpgrade(planName: string): void {
    if (!this.isAuthenticated || this.hasPendingRequest || this.isCurrentPlan(planName)) return;

    if (planName === 'Team') {
      const agencyName = window.prompt('What would you like to name your agency?');
      if (!agencyName || !agencyName.trim()) return;
      this.submitRequest(planName, agencyName.trim());
    } else {
      this.submitRequest(planName);
    }
  }

  private submitRequest(planName: string, agencyName?: string): void {
    // Plan IDs are seeded (1=Free, 2=Pro, 3=Team) and stable — confirmed via SeedData.cs.
    const planId = planName === 'Pro' ? 2 : 3;
    this.subscriptionRequestService.create(planId, agencyName).subscribe({
      next: (res) => {
        if (res.success) this.hasPendingRequest = true;
      }
    });
  }
```

- [ ] **Step 2: Update the template CTA button**

In `pricing.component.html`, find the CTA link/button for each plan card (currently uses `getCtaRoute(plan.name)` as a `routerLink`). Replace the Pro and Team card's CTA with a button that calls `requestUpgrade` when authenticated, falling back to the existing register link when not:

```html
<a *ngIf="!isAuthenticated" routerLink="/auth/register" class="cta-button">{{ getCtaLabel('Pro') }}</a>
<button *ngIf="isAuthenticated" (click)="requestUpgrade('Pro')" [disabled]="hasPendingRequest || isCurrentPlan('Pro')" class="cta-button">
  {{ getCtaLabel('Pro') }}
</button>
```

(Repeat the same `*ngIf`/button pattern for the Team card, passing `'Team'` instead of `'Pro'`.) Leave the Free card's CTA untouched (`routerLink="/auth/register"`, unaffected by this change).

- [ ] **Step 3: Manually verify in the browser**

Start the API and Angular dev servers, log in as `gaptest.solo@example.com` (or another solo user with no pending request), navigate to `/pricing`, click "Request Pro". Confirm a success response (check Network tab: `POST /api/subscription-requests` → `200`), and that the button now reads "Request Pending" and is disabled.

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/pricing/pricing.component.ts frontend/eliteleads-ui/src/app/features/pricing/pricing.component.html
git commit -m "feat: wire Pricing page CTA to real subscription requests"
```

---

### Task 11: Angular — registration plan choice

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/auth/components/register/register.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/auth/components/register/register.component.html`

**Interfaces:**
- Consumes: `RegisterDto` shape now includes `planChoice`/`agencyName` (Task 8, camelCase on the wire per `System.Text.Json` default).

- [ ] **Step 1: Update the component**

In `register.component.ts`, add fields and update `onRegister`:

```typescript
  planChoice: 'Free' | 'Pro' | 'Agency' = 'Free';
  agencyName = '';
```

In `onRegister`, before the existing validation, add:

```typescript
    if (this.planChoice === 'Agency' && !this.agencyName.trim()) {
      this.errorMessage = 'Agency name is required when registering as an Agency.';
      return;
    }
```

Update the `authService.register(...)` call to include the new fields:

```typescript
    this.authService.register({
      fullName: this.fullName,
      email: this.email,
      password: this.password,
      confirmPassword: this.confirmPassword,
      planChoice: this.planChoice,
      agencyName: this.planChoice === 'Agency' ? this.agencyName.trim() : undefined
    }).subscribe({
```

- [ ] **Step 2: Update `AuthService.register` signature (frontend)**

Check `frontend/eliteleads-ui/src/app/core/services/auth.service.ts` for the `register` method's parameter type (likely a `RegisterRequest` interface) and add `planChoice: string` and `agencyName?: string` to that interface, following whatever shape already exists for `fullName`/`email`/`password`/`confirmPassword`.

- [ ] **Step 3: Add the plan-choice UI to the template**

In `register.component.html`, after the Confirm Password field and before the submit button, add:

```html
<div class="form-group">
  <label>Account Type</label>
  <select [(ngModel)]="planChoice" name="planChoice" class="form-select">
    <option value="Free">Free</option>
    <option value="Pro">Pro (request — requires approval)</option>
    <option value="Agency">Agency (request — requires approval)</option>
  </select>
</div>
<div class="form-group" *ngIf="planChoice === 'Agency'">
  <label>Agency Name</label>
  <input type="text" [(ngModel)]="agencyName" name="agencyName" placeholder="Acme Sales Agency" />
</div>
```

- [ ] **Step 4: Manually verify in the browser**

Register a brand-new user choosing "Agency", entering an agency name. Confirm registration succeeds and lands on the dashboard (still Free/Viewer until approved). Log in as `superadmin@eliteleads.com`, navigate to the new Subscription Requests queue (built in Task 12) and confirm the request appears with the correct agency name.

- [ ] **Step 5: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/auth/components/register/register.component.ts frontend/eliteleads-ui/src/app/features/auth/components/register/register.component.html frontend/eliteleads-ui/src/app/core/services/auth.service.ts
git commit -m "feat: add Pro/Agency plan choice to registration form"
```

---

### Task 12: Angular — Super Admin Subscription Requests queue screen

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/super-admin/components/subscription-request-list/subscription-request-list.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/super-admin/components/subscription-request-list/subscription-request-list.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/super-admin/components/subscription-request-list/subscription-request-list.component.scss`
- Modify: `frontend/eliteleads-ui/src/app/features/super-admin/super-admin.routes.ts`
- Modify: `frontend/eliteleads-ui/src/app/layout/super-admin-layout/super-admin-layout.component.html`

**Interfaces:**
- Consumes: `SubscriptionRequestService.getPending`, `.approve`, `.reject` (Task 9).

- [ ] **Step 1: Write the component**

```typescript
// subscription-request-list.component.ts
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { SubscriptionRequestService } from '../../../../core/services/subscription-request.service';
import { SubscriptionRequestDto } from '../../../../core/models/subscription-request.model';

@Component({
  selector: 'app-subscription-request-list',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, TagModule, DialogModule, InputTextModule, ToastModule],
  providers: [MessageService],
  templateUrl: './subscription-request-list.component.html',
  styleUrl: './subscription-request-list.component.scss'
})
export class SubscriptionRequestListComponent implements OnInit {
  requests: SubscriptionRequestDto[] = [];
  loading = true;
  rejectDialogVisible = false;
  rejectReason = '';
  requestPendingRejection: SubscriptionRequestDto | null = null;

  constructor(
    private service: SubscriptionRequestService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.service.getPending().subscribe({
      next: (res) => {
        this.requests = res.data ?? [];
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  approve(request: SubscriptionRequestDto): void {
    this.service.approve(request.subscriptionRequestId).subscribe({
      next: (res) => {
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Approved', detail: `Request for ${request.userFullName} approved.` });
          this.load();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      }
    });
  }

  openRejectDialog(request: SubscriptionRequestDto): void {
    this.requestPendingRejection = request;
    this.rejectReason = '';
    this.rejectDialogVisible = true;
  }

  confirmReject(): void {
    if (!this.requestPendingRejection || !this.rejectReason.trim()) return;
    this.service.reject(this.requestPendingRejection.subscriptionRequestId, this.rejectReason.trim()).subscribe({
      next: (res) => {
        this.rejectDialogVisible = false;
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Rejected', detail: 'Request rejected.' });
          this.load();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      }
    });
  }
}
```

- [ ] **Step 2: Write the template**

```html
<!-- subscription-request-list.component.html -->
<p-toast></p-toast>
<div class="sr-list">
  <h2>Subscription Requests</h2>

  <p-table [value]="requests" [loading]="loading" dataKey="subscriptionRequestId">
    <ng-template pTemplate="header">
      <tr>
        <th>User</th>
        <th>Requested Plan</th>
        <th>Agency Name</th>
        <th>Submitted</th>
        <th>Actions</th>
      </tr>
    </ng-template>
    <ng-template pTemplate="body" let-req>
      <tr>
        <td>{{ req.userFullName }} <br /><small>{{ req.userEmail }}</small></td>
        <td><p-tag [value]="req.requestedPlanName"></p-tag></td>
        <td>{{ req.requestedAgencyName || '—' }}</td>
        <td>{{ req.createdAt | date: 'short' }}</td>
        <td>
          <p-button label="Approve" severity="success" size="small" (onClick)="approve(req)"></p-button>
          <p-button label="Reject" severity="danger" size="small" (onClick)="openRejectDialog(req)"></p-button>
        </td>
      </tr>
    </ng-template>
    <ng-template pTemplate="emptymessage">
      <tr><td colspan="5">No pending requests.</td></tr>
    </ng-template>
  </p-table>
</div>

<p-dialog header="Reject Request" [(visible)]="rejectDialogVisible" [modal]="true" [style]="{ width: '30rem' }">
  <label for="rejectReason">Reason</label>
  <input id="rejectReason" type="text" pInputText [(ngModel)]="rejectReason" style="width: 100%" />
  <ng-template pTemplate="footer">
    <p-button label="Cancel" severity="secondary" (onClick)="rejectDialogVisible = false"></p-button>
    <p-button label="Confirm Reject" severity="danger" (onClick)="confirmReject()" [disabled]="!rejectReason.trim()"></p-button>
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Add an empty scss file**

```scss
// subscription-request-list.component.scss
.sr-list {
  padding: 1rem;
}
```

- [ ] **Step 4: Register the route**

In `super-admin.routes.ts`, add after the `marketplace` route entry:

```typescript
      {
        path: 'subscription-requests',
        loadComponent: () => import('./components/subscription-request-list/subscription-request-list.component').then(m => m.SubscriptionRequestListComponent)
      }
```

- [ ] **Step 5: Add the nav link**

In `super-admin-layout.component.html`, add after the "Marketplace Config" link in **both** the desktop nav (around line 29) and the mobile drawer nav (around line 88):

```html
<a routerLink="/super-admin/subscription-requests" routerLinkActive="active" class="sa-nav-item">
  <i class="pi pi-inbox"></i><span>Subscription Requests</span>
</a>
```

(For the mobile drawer copy, also add `(click)="mobileDrawerOpen=false"` matching the sibling links there.)

- [ ] **Step 6: Manually verify in the browser**

Log in as `superadmin@eliteleads.com`, confirm "Subscription Requests" appears in the sidebar, navigate to it, confirm the pending request created in Task 11's manual test appears, click Approve, confirm a success toast and the row disappears from the (now-empty) pending list. Log in as the agency-registrant, confirm they can now reach `/agencies/settings` and `/agencies/members` (previously blocked with no agency).

- [ ] **Step 7: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/super-admin/components/subscription-request-list/ frontend/eliteleads-ui/src/app/features/super-admin/super-admin.routes.ts frontend/eliteleads-ui/src/app/layout/super-admin-layout/super-admin-layout.component.html
git commit -m "feat: add Super Admin subscription-requests queue screen"
```

---

### Task 13: Angular — "My Request Status" indicator

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/admin/components/profile/profile.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/admin/components/profile/profile.component.html`

**Interfaces:**
- Consumes: `SubscriptionRequestService.getMine` (Task 9).

- [ ] **Step 1: Update the component**

In `profile.component.ts`, import `SubscriptionRequestService` and `SubscriptionRequestDto`, inject the service, add a field:

```typescript
  myRequests: SubscriptionRequestDto[] = [];
```

In `ngOnInit`, add:

```typescript
    this.subscriptionRequestService.getMine().subscribe({
      next: (res) => { this.myRequests = res.data ?? []; }
    });
```

- [ ] **Step 2: Add the read-only indicator to the template**

In `profile.component.html`, near the existing plan-info display, add:

```html
<div *ngIf="myRequests.length > 0" class="request-status-panel">
  <h4>Subscription Requests</h4>
  <div *ngFor="let r of myRequests" class="request-row">
    <span>{{ r.requestedPlanName }}{{ r.requestedAgencyName ? ' — ' + r.requestedAgencyName : '' }}</span>
    <p-tag [value]="r.status" [severity]="r.status === 'Approved' ? 'success' : (r.status === 'Rejected' ? 'danger' : 'warn')"></p-tag>
    <small *ngIf="r.status === 'Rejected'">{{ r.rejectionReason }}</small>
  </div>
</div>
```

Add `TagModule` to the component's `imports` array if not already present.

- [ ] **Step 3: Manually verify in the browser**

Log in as the user from Task 11/12's approved request, navigate to `/admin/profile`, confirm the request shows with status "Approved".

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/admin/components/profile/profile.component.ts frontend/eliteleads-ui/src/app/features/admin/components/profile/profile.component.html
git commit -m "feat: show subscription request status on profile page"
```

---

### Task 14: Full end-to-end verification pass

**Files:** none (verification only).

- [ ] **Step 1: Run the full backend test suite**

Run: `dotnet test`
Expected: all tests pass, 0 failures.

- [ ] **Step 2: Run a fresh Angular build**

Run: `cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -30`
Expected: build completes with no new errors.

- [ ] **Step 3: Drive the complete lifecycle live**

With both dev servers running:
1. Register a brand-new user choosing "Agency", name it "Verification Agency".
2. Confirm the dashboard shows a "Request Pending" state and the Pricing page CTA is disabled.
3. Log in as `superadmin@eliteleads.com`, open Subscription Requests, approve the request.
4. Log back in as the new user. Confirm: `/agencies/settings` shows "Verification Agency", `/agencies/members` is reachable, the user holds Admin/Sales Manager/Sales Rep/Viewer roles (visible in Agency Members table).
5. From Agency Members, add a new Sales Rep.
6. Log in as that new Sales Rep, create a lead, confirm it appears in the Leads list (regression check against the bug fixed earlier in `LeadService.CreateAsync`).
7. Register a second new user choosing "Pro" (no agency). Approve it as Super Admin. Confirm `GET /api/subscription-plans` / profile page shows their plan as Pro and they remain solo (no `AgencyId`).

- [ ] **Step 4: Update the gap-analysis doc**

In `docs/SUBSCRIPTION_AGENCY_LIFECYCLE_GAP_ANALYSIS.md`, add a note at the top of section A (A1–A4) marking those findings as resolved by this implementation, linking to `docs/superpowers/specs/2026-07-24-subscription-agency-lifecycle-design.md`.

- [ ] **Step 5: Commit**

```bash
git add docs/SUBSCRIPTION_AGENCY_LIFECYCLE_GAP_ANALYSIS.md
git commit -m "docs: mark subscription/agency lifecycle gaps as resolved"
```
