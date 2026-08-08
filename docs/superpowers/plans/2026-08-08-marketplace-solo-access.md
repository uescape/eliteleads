# Marketplace Browsing Screen & Solo-User Role Access Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let a SuperAdmin seed the marketplace public lead pool directly (not just via agencies publishing their own leads), let any user with Admin/Sales Manager/Sales Rep actually browse and acquire from that pool through a real screen (closing audit finding H-1), and let a solo Pro-tier subscriber reach that screen and the existing Pipeline board at all by granting them the "Sales Rep" role on approval (closing H-2).

**Architecture:** Two small backend additions (a platform-only Excel import path that creates unowned, already-public leads; one new line in `SubscriptionRequestService.ApproveAsync`'s solo branch) plus two new Angular screens that consume backend surface that already exists and is fully tested (`MarketplaceService`, `MarketplaceController`/`MarketplaceService`, the existing Pipeline board). No existing screen or endpoint's behavior changes except two authorization attributes.

**Tech Stack:** ASP.NET Core Web API, EF Core (Code First), ASP.NET Identity, ClosedXML (existing Excel import/export library already used elsewhere in this codebase), Angular standalone components + PrimeNG, xUnit + EF InMemory + Moq.

## Global Constraints

- No new lead-credit rule beyond what's already built: platform-seeded leads cost the same `MarketplaceConfig.CostToAcquireLead` as any listing to acquire, and no `LeadCreditTransaction` "Earned" row is created for them (nobody published them).
- Role elevation happens **only** on Pro-tier solo approval, inside `SubscriptionRequestService.ApproveAsync`. Free-tier approvals get no role change. There is no separate self-service "promote me" action, and no code path removes a role once granted (downgrade handling is explicitly out of scope).
- `MarketplaceController`'s new role gate (`Admin,Sales Manager,Sales Rep`) must be applied **per-action**, not at the class level — the controller already has two SuperAdmin-only actions (`GetConfig`/`UpdateConfig`) with their own method-level `[Authorize(Roles = "SuperAdmin")]`. ASP.NET Core combines class-level and method-level `[Authorize(Roles=...)]` with AND, not OR — a class-level `Admin,Sales Manager,Sales Rep` restriction would make `GetConfig`/`UpdateConfig` unreachable by anyone, since SuperAdmin doesn't appear in that list. Gate `PublishLead`, `AcquireLead`, `GetListings`, `GetCredits` individually instead.
- Full spec: `docs/superpowers/specs/2026-08-08-marketplace-solo-access-design.md`.
- Migrations command (only needed if a task below says so): `dotnet ef migrations add <Name> --project EliteLeads.Infrastructure --startup-project EliteLeads.API` (files land in `EliteLeads.API/Migrations` per `Program.cs`'s `MigrationsAssembly("EliteLeads.API")`).
- `dotnet test`/`dotnet build` need `-p:MSBuildEnableWorkloadResolver=false` in this environment (pre-existing, unrelated MSBuild workload-manifest issue).

---

### Task 1: Platform lead import — backend

**Files:**
- Modify: `EliteLeads.Application/Interfaces/ILeadService.cs`
- Modify: `EliteLeads.Application/Services/LeadService.cs`
- Modify: `EliteLeads.API/Controllers/LeadsController.cs`
- Create: `EliteLeads.Tests/LeadServiceTests.cs` (add tests — file already exists, do not overwrite)

**Interfaces:**
- Consumes: existing `ImportResultDto` (`EliteLeads.Application/DTOs/ImportResultDto.cs` — `TotalRows`, `Succeeded`, `Failed`, `Errors`), existing `Lead`/`Company` entities, `ClosedXML.Excel.XLWorkbook` (already a project dependency, used by `ImportLeadsFromExcelAsync`/`GenerateImportTemplate` in the same file).
- Produces: `ILeadService.ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId) : Task<ImportResultDto>`, and `POST /api/leads/platform-import` — used by Task 6's Angular screen.

- [ ] **Step 1: Write the failing test**

Add to `EliteLeads.Tests/LeadServiceTests.cs` (inside the existing test class — read the file first to match its exact constructor/seeding helper names, e.g. how it builds the `LeadService` under test and seeds a `Lookup` row for `StatusId`):

```csharp
[Fact]
public async Task ImportPlatformLeadsFromExcelAsync_ValidRows_CreatesUnownedPublicLeadsWithNoCreditTransaction()
{
    await EnsureLeadStatusLookupAsync(); // existing helper in this file (seeds Lookup Id=1, TypeCode="LEAD_STATUS") — used by this file's other tests for the same StatusId=1 requirement

    using var workbook = new ClosedXML.Excel.XLWorkbook();
    var ws = workbook.Worksheets.Add("Lead_Import_Template");
    string[] headers = {
        "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
        "Department", "Company Name", "Industry", "Website",
        "City", "State", "Postal Code", "Country",
        "LinkedIn URL", "Lead Rating", "Lead Score", "Budget",
        "Do Not Call", "Do Not Email",
        "UTM Source", "UTM Medium", "UTM Campaign", "Referred By",
        "Annual Revenue"
    };
    for (int i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
    ws.Cell(2, 1).Value = "Jordan";
    ws.Cell(2, 2).Value = "Rivera";
    ws.Cell(2, 3).Value = "jordan.rivera@example.com";
    ws.Cell(2, 8).Value = "Acme Platform Co";

    using var stream = new MemoryStream();
    workbook.SaveAs(stream);
    stream.Position = 0;

    var result = await _sut.ImportPlatformLeadsFromExcelAsync(stream, superAdminUserId: 500);

    Assert.Equal(1, result.Succeeded);
    Assert.Empty(result.Errors);
    var lead = await _context.Leads.SingleAsync();
    Assert.Null(lead.AgencyId);
    Assert.Null(lead.OwnerId);
    Assert.True(lead.IsPublic);
    Assert.Equal("Jordan", lead.FirstName);
    Assert.False(await _context.LeadCreditTransactions.AnyAsync());
    Assert.False(await _context.LeadAcquisitions.AnyAsync());
}
```

`_sut` is the existing `LeadService` instance this test file's constructor already builds (`_sut = new LeadService(_context, _notificationServiceMock.Object, _planEnforcementMock.Object)`), and `_context` is the same shared `EliteLeadsDbContext` other tests in this file use.

- [ ] **Step 2: Run the test to verify it fails**

Run: `dotnet test --filter "FullyQualifiedName~ImportPlatformLeadsFromExcelAsync_ValidRows" -p:MSBuildEnableWorkloadResolver=false`
Expected: compile error (`ImportPlatformLeadsFromExcelAsync` does not exist on `LeadService`/`ILeadService` yet).

- [ ] **Step 3: Add the interface method**

In `EliteLeads.Application/Interfaces/ILeadService.cs`, add after the existing `ImportLeadsFromExcelAsync` line:

```csharp
    Task<ImportResultDto> ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId);
```

- [ ] **Step 4: Implement `ImportPlatformLeadsFromExcelAsync`**

In `EliteLeads.Application/Services/LeadService.cs`, add a new method right after `ImportLeadsFromExcelAsync` (reuses that method's row-parsing shape, but skips `agencyId` resolution, skips creating a `LeadAcquisition`, and forces `IsPublic = true`/`OwnerId = null`/`AgencyId = null`):

```csharp
    public async Task<ImportResultDto> ImportPlatformLeadsFromExcelAsync(Stream fileStream, long superAdminUserId)
    {
        var result = new ImportResultDto();
        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);
        var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1);
        if (rows == null) return result;

        foreach (var row in rows)
        {
            try
            {
                string companyName = row.Cell(8).GetValue<string>();
                if (string.IsNullOrWhiteSpace(companyName)) continue;

                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyName == companyName && c.IsDeleted != true);

                if (company == null)
                {
                    company = new Company
                    {
                        CompanyName = companyName,
                        Industry = row.Cell(9).GetValue<string>(),
                        Website = row.Cell(10).GetValue<string>(),
                        City = row.Cell(11).GetValue<string>(),
                        AnnualRevenue = row.Cell(25).GetValue<decimal?>(),
                        CreatedBy = superAdminUserId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Companies.Add(company);
                    await _context.SaveChangesAsync();
                }

                var lead = new Lead
                {
                    FirstName = row.Cell(1).GetValue<string>(),
                    LastName = row.Cell(2).GetValue<string>(),
                    Email = row.Cell(3).GetValue<string>(),
                    Phone = row.Cell(4).GetValue<string>(),
                    MobilePhone = row.Cell(5).GetValue<string>(),
                    Title = row.Cell(6).GetValue<string>(),
                    Department = row.Cell(7).GetValue<string>(),
                    CompanyName = companyName,
                    Industry = row.Cell(9).GetValue<string>(),
                    Website = row.Cell(10).GetValue<string>(),
                    City = row.Cell(11).GetValue<string>(),
                    State = row.Cell(12).GetValue<string>(),
                    PostalCode = row.Cell(13).GetValue<string>(),
                    Country = row.Cell(14).GetValue<string>(),
                    LinkedInUrl = row.Cell(15).GetValue<string>(),
                    LeadRating = row.Cell(16).GetValue<string>(),
                    LeadScore = row.Cell(17).GetValue<int?>(),
                    Budget = row.Cell(18).GetValue<decimal?>(),
                    DoNotCall = (row.Cell(19).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    DoNotEmail = (row.Cell(20).GetValue<string>() ?? "").Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    UTMSource = row.Cell(21).GetValue<string>(),
                    UTMMedium = row.Cell(22).GetValue<string>(),
                    UTMCampaign = row.Cell(23).GetValue<string>(),
                    ReferredBy = row.Cell(24).GetValue<string>(),
                    CompanyId = company.CompanyId,
                    StatusId = 1,
                    OwnerId = null,
                    AgencyId = null,
                    CreatedBy = superAdminUserId,
                    CreatedAt = DateTime.UtcNow,
                    IsPublic = true
                };
                _context.Leads.Add(lead);

                result.Succeeded++;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Row {row.RowNumber()}: {ex.Message}");
            }
        }

        await _context.SaveChangesAsync();
        return result;
    }
```

- [ ] **Step 5: Run the test to verify it passes**

Run: `dotnet test --filter "FullyQualifiedName~ImportPlatformLeadsFromExcelAsync_ValidRows" -p:MSBuildEnableWorkloadResolver=false`
Expected: `Passed! - Failed: 0, Passed: 1`

- [ ] **Step 6: Add the controller endpoint**

In `EliteLeads.API/Controllers/LeadsController.cs`, add after the existing `ImportLeads` action:

```csharp
    [HttpPost("platform-import")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> ImportPlatformLeads(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(Common.Models.ApiResponse.Fail("No file uploaded."));

        var userId = GetCurrentUserId();
        await using var stream = file.OpenReadStream();
        var result = await _leadService.ImportPlatformLeadsFromExcelAsync(stream, userId);

        return Ok(Common.Models.ApiResponse<ImportResultDto>.Ok(result,
            $"Import complete: {result.SuccessCount} succeeded, {result.Errors.Count} errors."));
    }
```

- [ ] **Step 7: Run the full backend test suite**

Run: `dotnet test -p:MSBuildEnableWorkloadResolver=false`
Expected: all tests pass, no regressions (check the current count before this task and confirm it went up by exactly 1).

- [ ] **Step 8: Commit**

```bash
git add EliteLeads.Application/Interfaces/ILeadService.cs EliteLeads.Application/Services/LeadService.cs EliteLeads.API/Controllers/LeadsController.cs EliteLeads.Tests/LeadServiceTests.cs
git commit -m "feat: add SuperAdmin platform-lead import (unowned, pre-published leads)"
```

---

### Task 2: Solo-user role elevation on Pro approval (H-2)

**Files:**
- Modify: `EliteLeads.Application/Services/SubscriptionRequestService.cs`
- Modify: `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`

**Interfaces:**
- Consumes: `_userManager.IsInRoleAsync(ApplicationUser, string)`, `_userManager.AddToRoleAsync(ApplicationUser, string)` (both already used by this file's agency branch — no new dependency).
- Produces: extends `ApproveAsync`'s existing solo-plan branch — no new public interface.

- [ ] **Step 1: Write the failing tests**

Add to `EliteLeads.Tests/SubscriptionRequestServiceTests.cs`, inside the test class (near the existing `ApproveAsync_SoloPlanRequest_SetsUserPlanAndStatus` test):

```csharp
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
        var user = await _context.Users.SingleAsync(u => u.Id == 1);
        var roles = await _userManager.GetRolesAsync(user);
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
        var user = await _context.Users.SingleAsync(u => u.Id == 1);
        var roles = await _userManager.GetRolesAsync(user);
        Assert.Empty(roles);
    }
```

- [ ] **Step 2: Run the tests to verify they fail**

Run: `dotnet test --filter "FullyQualifiedName~ApproveAsync_SoloProPlanRequest_GrantsSalesRepRole|FullyQualifiedName~ApproveAsync_SoloFreePlanRequest_GrantsNoRole" -p:MSBuildEnableWorkloadResolver=false`
Expected: `ApproveAsync_SoloProPlanRequest_GrantsSalesRepRole` FAILS (`Assert.Contains` finds nothing — no role granted yet). `ApproveAsync_SoloFreePlanRequest_GrantsNoRole` PASSES already (confirms it's a true control case, not a tautology) — that's expected and fine, only the first test needs to flip.

- [ ] **Step 3: Implement the role grant**

In `EliteLeads.Application/Services/SubscriptionRequestService.cs`, in `ApproveAsync`, replace:

```csharp
        if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))
        {
            user.SubscriptionPlanId = request.RequestedPlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;
        }
```

with:

```csharp
        if (string.IsNullOrWhiteSpace(request.RequestedAgencyName))
        {
            user.SubscriptionPlanId = request.RequestedPlanId;
            user.SubscriptionStatus = "Active";
            user.SubscriptionStart = DateTime.UtcNow;

            // Pro-tier solo subscribers get a working role so they can actually reach
            // Lead Center/Workflow/Marketplace — "Viewer" (the only role a solo user
            // otherwise ever holds) is excluded from all three. Free stays Viewer.
            if (request.RequestedPlan.PlanName == "Pro" && !await _userManager.IsInRoleAsync(user, "Sales Rep"))
                await _userManager.AddToRoleAsync(user, "Sales Rep");
        }
```

- [ ] **Step 4: Run the tests to verify they pass**

Run: `dotnet test --filter "FullyQualifiedName~ApproveAsync_SoloProPlanRequest_GrantsSalesRepRole|FullyQualifiedName~ApproveAsync_SoloFreePlanRequest_GrantsNoRole" -p:MSBuildEnableWorkloadResolver=false`
Expected: both `Passed`.

- [ ] **Step 5: Run the full backend test suite**

Run: `dotnet test -p:MSBuildEnableWorkloadResolver=false`
Expected: all tests pass, count up by exactly 2 from before this task.

- [ ] **Step 6: Commit**

```bash
git add EliteLeads.Application/Services/SubscriptionRequestService.cs EliteLeads.Tests/SubscriptionRequestServiceTests.cs
git commit -m "feat: grant Sales Rep role to solo users on Pro-tier approval (H-2)"
```

---

### Task 3: MarketplaceController role gate

**Files:**
- Modify: `EliteLeads.API/Controllers/MarketplaceController.cs`

**Interfaces:**
- Consumes: nothing new.
- Produces: nothing new — authorization-only change to existing endpoints.

- [ ] **Step 1: Add method-level role attributes**

In `EliteLeads.API/Controllers/MarketplaceController.cs`, add `[Authorize(Roles = "Admin,Sales Manager,Sales Rep")]` directly above each of these four actions (leave the class-level `[Authorize]` and the two existing `[Authorize(Roles = "SuperAdmin")]` actions — `GetConfig`, `UpdateConfig` — completely untouched, per the Global Constraints note on attribute-combination semantics):

```csharp
    [HttpPost("leads/{leadId:long}/publish")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> PublishLead(long leadId)
```

```csharp
    [HttpPost("leads/{leadId:long}/acquire")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> AcquireLead(long leadId)
```

```csharp
    [HttpGet("listings")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> GetListings(
```

```csharp
    [HttpGet("credits")]
    [Authorize(Roles = "Admin,Sales Manager,Sales Rep")]
    public async Task<IActionResult> GetCredits()
```

- [ ] **Step 2: Build**

Run: `dotnet build EliteLeads.API`
Expected: `Build succeeded.`

- [ ] **Step 3: Manual verification**

Start the API (`dotnet run --project EliteLeads.API`). With no auth header, `curl -i http://localhost:5100/api/marketplace/listings` (adjust port to match your `launchSettings.json`) → expect `401`. Log in as `superadmin@eliteleads.com` (SuperAdmin, no Admin/Sales Manager/Sales Rep role) and call the same endpoint with that token → expect `403` (confirms the class-level bare `[Authorize]` no longer suffices, and confirms `GetConfig`/`UpdateConfig` still work for SuperAdmin — `curl` those two with the same token, expect `200`).

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Controllers/MarketplaceController.cs
git commit -m "fix: gate Marketplace browsing/acquiring to Admin, Sales Manager, Sales Rep"
```

---

### Task 4: Marketplace nav entry (RoleMenus seed)

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/SeedData.cs`

**Interfaces:**
- Consumes: existing `Menu`/`RoleMenu` entities, existing `EnsureAgencyDashboardMenuAsync`-style idempotent-migration pattern (same file, ~line 641).
- Produces: a "Marketplace" nav item under "Lead Center" for Admin/Sales Manager/Sales Rep, picked up automatically by the existing `GET /api/menus/my-menus` endpoint and rendered by the existing (unmodified) sidebar — used by Task 5's screen to actually be discoverable, closing the nav/guard-mismatch class of bug the earlier access audit found elsewhere.

- [ ] **Step 1: Add the new menu-seeding method**

In `EliteLeads.Infrastructure/Data/SeedData.cs`, add a new private method right after `EnsureAgencyDashboardMenuAsync` (~line 685, matching its exact shape):

```csharp
    private static async Task EnsureMarketplaceMenuAsync(
        EliteLeadsDbContext context,
        RoleManager<ApplicationRole> roleManager)
    {
        const string menuName = "Marketplace";
        const string menuPath = "/leads/marketplace";

        if (await context.Menus.AnyAsync(m => m.MenuName == menuName))
            return;

        var leadCenterParent = await context.Menus
            .FirstOrDefaultAsync(m => m.MenuName == "Lead Center");
        if (leadCenterParent == null)
            return;

        var menu = new Menu
        {
            MenuName = menuName,
            MenuPath = menuPath,
            ParentMenuId = leadCenterParent.MenuId,
            DisplayOrder = 7,
            Icon = "pi pi-shopping-cart"
        };
        context.Menus.Add(menu);

        var roleNames = new[] { "Admin", "Sales Manager", "Sales Rep" };
        foreach (var roleName in roleNames)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role == null) continue;

            context.RoleMenus.Add(new RoleMenu
            {
                RoleId = role.Id,
                Menu = menu,
                GrantedAt = DateTime.UtcNow
            });
        }

        await context.SaveChangesAsync();
    }
```

- [ ] **Step 2: Wire it into `EnsureSeedDataAsync`**

In the same file, find (~line 25):

```csharp
        await EnsureLeadInboxMenuAsync(context, roleManager);
```

Add directly after it:

```csharp
        await EnsureMarketplaceMenuAsync(context, roleManager);
```

- [ ] **Step 3: Build and run the API to apply the seed**

Run: `dotnet build EliteLeads.API` — expect `Build succeeded.`
Start the API (`dotnet run --project EliteLeads.API`) — `EnsureSeedDataAsync` runs unconditionally on startup (per `Program.cs`), so the new menu row is created automatically. Confirm via `curl` (with a Sales Rep token) `GET /api/menus/my-menus` and check "Marketplace" appears under "Lead Center" in the response.

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Infrastructure/Data/SeedData.cs
git commit -m "feat: add Marketplace nav entry for Admin, Sales Manager, Sales Rep"
```

---

### Task 5: Angular — Marketplace browsing screen

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.scss`
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts`

**Interfaces:**
- Consumes: `MarketplaceService.getListings`, `.acquireLead`, `.getCreditBalance` (`core/services/marketplace.service.ts` — already fully built, no changes), `MarketplaceListing`/`MarketplaceListingsPage`/`MarketplaceFilter`/`CreditBalance` (`core/models/marketplace.model.ts` — already fully built).
- Produces: the `/leads/marketplace` route, reachable via the nav entry Task 4 seeded.

- [ ] **Step 1: Write the component**

```typescript
// frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.ts
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { OverlayPanelModule } from 'primeng/overlaypanel';
import { MessageService } from 'primeng/api';
import { MarketplaceService } from '../../../../core/services/marketplace.service';
import {
  MarketplaceListing,
  MarketplaceFilter,
  CreditBalance
} from '../../../../core/models/marketplace.model';

@Component({
  selector: 'app-marketplace-listings',
  standalone: true,
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, InputTextModule, TagModule, ToastModule, OverlayPanelModule],
  providers: [MessageService],
  templateUrl: './marketplace-listings.component.html',
  styleUrl: './marketplace-listings.component.scss'
})
export class MarketplaceListingsComponent implements OnInit {
  listings: MarketplaceListing[] = [];
  loading = true;
  totalCount = 0;
  page = 1;
  pageSize = 20;
  search = '';

  filter: MarketplaceFilter = {};
  filterPanelVisible = false;

  credits: CreditBalance | null = null;
  acquiringLeadId: number | null = null;

  constructor(
    private marketplaceService: MarketplaceService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.load();
    this.loadCredits();
  }

  load(): void {
    this.loading = true;
    this.marketplaceService.getListings({
      search: this.search,
      page: this.page,
      pageSize: this.pageSize,
      filters: this.filter
    }).subscribe({
      next: (res) => {
        this.listings = res.data?.items ?? [];
        this.totalCount = res.data?.totalCount ?? 0;
        this.loading = false;
      },
      error: (err) => {
        this.loading = false;
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Could not load listings.' });
      }
    });
  }

  loadCredits(): void {
    this.marketplaceService.getCreditBalance().subscribe({
      next: (res) => { this.credits = res.data ?? null; },
      error: () => {}
    });
  }

  onSearch(): void {
    this.page = 1;
    this.load();
  }

  applyFilter(): void {
    this.filterPanelVisible = false;
    this.page = 1;
    this.load();
  }

  clearFilter(): void {
    this.filter = {};
    this.page = 1;
    this.load();
  }

  onPageChange(event: { first: number; rows: number }): void {
    this.page = Math.floor(event.first / event.rows) + 1;
    this.pageSize = event.rows;
    this.load();
  }

  acquire(listing: MarketplaceListing): void {
    if (listing.isAcquired || this.acquiringLeadId === listing.leadId) return;
    this.acquiringLeadId = listing.leadId;
    this.marketplaceService.acquireLead(listing.leadId).subscribe({
      next: (res) => {
        this.acquiringLeadId = null;
        if (res.success) {
          this.messageService.add({ severity: 'success', summary: 'Acquired', detail: `${listing.maskedName} added to your pipeline.` });
          this.load();
          this.loadCredits();
        } else {
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message });
        }
      },
      error: (err) => {
        this.acquiringLeadId = null;
        this.messageService.add({ severity: 'error', summary: 'Failed', detail: err?.error?.message ?? 'Could not acquire lead.' });
      }
    });
  }
}
```

- [ ] **Step 2: Write the template**

```html
<!-- frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.html -->
<p-toast></p-toast>
<div class="marketplace-page">
  <div class="marketplace-header">
    <h2>Marketplace</h2>
    <div class="credit-widget" *ngIf="credits">
      <span class="credit-balance">{{ credits.balance }} credits</span>
      <p-button icon="pi pi-history" [text]="true" size="small" (onClick)="creditsPanel.toggle($event)"></p-button>
      <p-overlayPanel #creditsPanel>
        <div class="credit-history">
          <h4>Recent Activity</h4>
          <div *ngFor="let t of credits.recentTransactions" class="credit-row">
            <span>{{ t.reason }}</span>
            <span [class.positive]="t.credits > 0" [class.negative]="t.credits < 0">{{ t.credits > 0 ? '+' : '' }}{{ t.credits }}</span>
          </div>
          <div *ngIf="!credits.recentTransactions.length">No activity yet.</div>
        </div>
      </p-overlayPanel>
    </div>
  </div>

  <div class="marketplace-toolbar">
    <input type="text" pInputText [(ngModel)]="search" placeholder="Search by name, title, company..." (keyup.enter)="onSearch()" />
    <p-button label="Search" icon="pi pi-search" (onClick)="onSearch()"></p-button>
    <p-button label="Filters" icon="pi pi-filter" severity="secondary" (onClick)="filterPanelVisible = !filterPanelVisible"></p-button>
  </div>

  <div class="filter-panel" *ngIf="filterPanelVisible">
    <input type="text" pInputText [(ngModel)]="filter.company" placeholder="Company" />
    <input type="text" pInputText [(ngModel)]="filter.title" placeholder="Title" />
    <p-button label="Apply" size="small" (onClick)="applyFilter()"></p-button>
    <p-button label="Clear" size="small" severity="secondary" (onClick)="clearFilter()"></p-button>
  </div>

  <p-table [value]="listings" [loading]="loading" [paginator]="true" [rows]="pageSize" [totalRecords]="totalCount"
           [lazy]="true" (onPage)="onPageChange($event)" dataKey="leadId">
    <ng-template pTemplate="header">
      <tr>
        <th>Name</th>
        <th>Title</th>
        <th>Company</th>
        <th>Published</th>
        <th>Cost</th>
        <th>Actions</th>
      </tr>
    </ng-template>
    <ng-template pTemplate="body" let-listing>
      <tr>
        <td>{{ listing.maskedName }}</td>
        <td>{{ listing.title || '—' }}</td>
        <td>{{ listing.companyName || '—' }}</td>
        <td>{{ listing.publishedAt | date: 'short' }}</td>
        <td>{{ listing.costInCredits }} credits</td>
        <td>
          <p-tag *ngIf="listing.isAcquired" value="Acquired" severity="success"></p-tag>
          <p-button *ngIf="!listing.isAcquired" label="Acquire" size="small"
                    [loading]="acquiringLeadId === listing.leadId" (onClick)="acquire(listing)"></p-button>
        </td>
      </tr>
    </ng-template>
    <ng-template pTemplate="emptymessage">
      <tr><td colspan="6">No leads available right now.</td></tr>
    </ng-template>
  </p-table>
</div>
```

- [ ] **Step 3: Add an empty scss file**

```scss
// frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/marketplace-listings.component.scss
.marketplace-page {
  padding: 1rem;
}
.marketplace-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.marketplace-toolbar {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 1rem;
}
.filter-panel {
  display: flex;
  gap: 0.5rem;
  margin-bottom: 1rem;
}
.credit-history .credit-row {
  display: flex;
  justify-content: space-between;
  gap: 1rem;
  padding: 0.25rem 0;
}
.positive { color: var(--p-green-500); }
.negative { color: var(--p-red-500); }
```

- [ ] **Step 4: Register the route**

In `frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts`, add after the `archived` route entry (before the `leads/:id` entry):

```typescript
  {
    path: 'marketplace',
    loadComponent: () => import('./components/marketplace-listings/marketplace-listings.component').then(m => m.MarketplaceListingsComponent),
    data: { breadcrumbs: [{ label: 'Marketplace' }] }
  },
```

- [ ] **Step 5: Confirm the Angular app compiles**

Run: `cd frontend/eliteleads-ui && npx ng build --configuration development`
Expected: build completes with no new errors (existing unrelated template warnings are fine).

- [ ] **Step 6: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/lead-center/components/marketplace-listings/ frontend/eliteleads-ui/src/app/features/lead-center/lead-center.routes.ts
git commit -m "feat: add Marketplace browsing screen"
```

---

### Task 6: Angular — SuperAdmin platform-lead upload screen

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/super-admin/components/platform-leads/platform-leads.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/super-admin/components/platform-leads/platform-leads.component.html`
- Create: `frontend/eliteleads-ui/src/app/core/services/platform-leads.service.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/super-admin/super-admin.routes.ts`
- Modify: `frontend/eliteleads-ui/src/app/layout/super-admin-layout/super-admin-layout.component.html`

**Interfaces:**
- Consumes: `POST /api/leads/platform-import` (Task 1), `ApiResponse<T>` (`core/models/api-response.model.ts`), `ImportResultDto`-equivalent shape.
- Produces: the `/super-admin/platform-leads` route and nav link.

- [ ] **Step 1: Write the Angular service**

```typescript
// frontend/eliteleads-ui/src/app/core/services/platform-leads.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';

export interface ImportResult {
  totalRows: number;
  succeeded: number;
  failed: number;
  errors: string[];
}

@Injectable({ providedIn: 'root' })
export class PlatformLeadsService {
  private readonly base = `${environment.apiUrl}/leads/platform-import`;

  constructor(private http: HttpClient) {}

  upload(file: File): Observable<ApiResponse<ImportResult>> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ApiResponse<ImportResult>>(this.base, formData);
  }
}
```

- [ ] **Step 2: Write the component**

```typescript
// frontend/eliteleads-ui/src/app/features/super-admin/components/platform-leads/platform-leads.component.ts
import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FileUploadModule } from 'primeng/fileupload';
import { ButtonModule } from 'primeng/button';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { PlatformLeadsService, ImportResult } from '../../../../core/services/platform-leads.service';

@Component({
  selector: 'app-platform-leads',
  standalone: true,
  imports: [CommonModule, FileUploadModule, ButtonModule, MessageModule, ToastModule],
  providers: [MessageService],
  templateUrl: './platform-leads.component.html'
})
export class PlatformLeadsComponent {
  uploading = false;
  lastResult: ImportResult | null = null;

  constructor(
    private platformLeadsService: PlatformLeadsService,
    private messageService: MessageService
  ) {}

  onUpload(event: { files: File[] }): void {
    const file = event.files?.[0];
    if (!file) return;

    this.uploading = true;
    this.lastResult = null;
    this.platformLeadsService.upload(file).subscribe({
      next: (res) => {
        this.uploading = false;
        this.lastResult = res.data ?? null;
        this.messageService.add({
          severity: 'success',
          summary: 'Import Complete',
          detail: res.message
        });
      },
      error: (err) => {
        this.uploading = false;
        this.messageService.add({
          severity: 'error',
          summary: 'Import Failed',
          detail: err?.error?.message ?? 'Could not import the file.'
        });
      }
    });
  }
}
```

- [ ] **Step 3: Write the template**

```html
<!-- frontend/eliteleads-ui/src/app/features/super-admin/components/platform-leads/platform-leads.component.html -->
<p-toast></p-toast>
<div class="platform-leads-page" style="padding: 1rem;">
  <h2>Platform Leads</h2>
  <p>Upload an Excel workbook (same column layout as the standard lead import template) to seed leads directly into the public marketplace pool — no owning agency, immediately available to acquire.</p>

  <p-fileUpload
    mode="basic"
    accept=".xlsx"
    chooseLabel="Choose File"
    [auto]="true"
    [customUpload]="true"
    (uploadHandler)="onUpload($event)"
    [disabled]="uploading">
  </p-fileUpload>

  <div *ngIf="lastResult" style="margin-top: 1.5rem;">
    <p-message severity="info" text="{{ lastResult.succeeded }} succeeded, {{ lastResult.failed }} failed, {{ lastResult.totalRows }} total rows."></p-message>
    <ul *ngIf="lastResult.errors.length">
      <li *ngFor="let e of lastResult.errors">{{ e }}</li>
    </ul>
  </div>
</div>
```

- [ ] **Step 4: Register the route**

In `frontend/eliteleads-ui/src/app/features/super-admin/super-admin.routes.ts`, add after the `subscription-requests` route entry:

```typescript
      {
        path: 'platform-leads',
        loadComponent: () => import('./components/platform-leads/platform-leads.component').then(m => m.PlatformLeadsComponent)
      }
```

- [ ] **Step 5: Add the nav link**

In `frontend/eliteleads-ui/src/app/layout/super-admin-layout/super-admin-layout.component.html`, add after the "Subscription Requests" link in **both** the desktop nav (~line 32) and the mobile drawer nav (~line 94):

```html
<a routerLink="/super-admin/platform-leads" routerLinkActive="active" class="sa-nav-item">
  <i class="pi pi-upload"></i><span>Platform Leads</span>
</a>
```

(For the mobile drawer copy, also add `(click)="mobileDrawerOpen=false"` matching the sibling links there.)

- [ ] **Step 6: Confirm the Angular app compiles**

Run: `cd frontend/eliteleads-ui && npx ng build --configuration development`
Expected: build completes with no new errors.

- [ ] **Step 7: Commit**

```bash
git add frontend/eliteleads-ui/src/app/features/super-admin/components/platform-leads/ frontend/eliteleads-ui/src/app/core/services/platform-leads.service.ts frontend/eliteleads-ui/src/app/features/super-admin/super-admin.routes.ts frontend/eliteleads-ui/src/app/layout/super-admin-layout/super-admin-layout.component.html
git commit -m "feat: add SuperAdmin platform-lead upload screen"
```

---

### Task 7: Full end-to-end verification pass

**Files:** none (verification only).

- [ ] **Step 1: Run the full backend test suite**

Run: `dotnet test -p:MSBuildEnableWorkloadResolver=false`
Expected: all tests pass, 0 failures.

- [ ] **Step 2: Run a fresh Angular build**

Run: `cd frontend/eliteleads-ui && npx ng build --configuration development`
Expected: build completes with no new errors.

- [ ] **Step 3: Drive the complete lifecycle live**

With both dev servers running (check for port conflicts first — a stray unrelated process may already hold 4200; use a different `--port` if so, same as earlier sessions on this project):

1. Log in as `superadmin@eliteleads.com`, open Platform Leads, upload a small `.xlsx` (2-3 rows, following the column layout from `GenerateImportTemplate`/`DownloadTemplate`). Confirm the success summary shows the right counts.
2. Log out. Register a brand-new user choosing "Pro" as the plan choice on the registration form. Confirm they land on the dashboard as Viewer (not yet elevated) — no "Marketplace" entry in their sidebar, `/leads/marketplace` redirects to `/no-access` if visited directly.
3. Log back in as `superadmin@eliteleads.com`, open Subscription Requests, approve the Pro request.
4. Log back in as the new user. Confirm: they now hold the "Sales Rep" role (check via `/api/users/me`'s `roles` array or the Agency Members-style role display if reachable), "Marketplace" appears in their Lead Center sidebar, and `/leads/marketplace` is reachable (not `/no-access`).
5. On the Marketplace screen, confirm the platform-seeded leads from Step 1 appear as listings. Acquire one. Confirm a success toast, the row now shows "Acquired," and the credit balance widget reflects the deduction.
6. Navigate to `/leads/pipeline`. Confirm the acquired lead appears on the board and can be moved to a different stage.
7. Confirm a solo Free-tier user (unelevated) still cannot reach `/leads/marketplace` (redirects to `/no-access`) — the Free/Pro distinction from H-2 holds.

No further step needed — the access audit that motivated this plan was delivered as a chat artifact, not a file committed to this repo, so there is no tracking document to update. This plan's own commits are the record.
