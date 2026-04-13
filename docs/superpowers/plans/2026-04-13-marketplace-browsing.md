# Marketplace Browsing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the `/inventory/listings` (marketplace browse + acquire) and `/inventory/logs` (unified lead intake history) Angular screens, backed by two new API endpoints.

**Architecture:** Two new backend endpoints added to existing controllers/new controller; two new Angular feature components under `features/inventory/`; new Angular services in `core/services/`. No DB schema changes — all data already exists across `Lead`, `LeadAcquisition`, `ImportLog`, and `ApplicationUser`.

**Tech Stack:** ASP.NET Core Web API (C#), Entity Framework Core, Angular 19 (standalone components), PrimeNG (Table, Dialog, Paginator, Tag, Toast, ConfirmDialog, InputText, Calendar, Button, Chip), RxJS.

---

## File Map

### Backend — create/modify

| Action | File | Purpose |
|--------|------|---------|
| Modify | `EliteLeads.Application/DTOs/MarketplaceDto.cs` | Add `MarketplaceListingDto`, `MarketplaceListingsPagedDto`, `MarketplaceListingsQueryDto` |
| Create | `EliteLeads.Application/DTOs/InventoryDto.cs` | `InventoryLogEntryDto`, `InventoryLogsPagedDto` |
| Modify | `EliteLeads.Application/Interfaces/IMarketplaceService.cs` | Add `GetListingsAsync` signature |
| Create | `EliteLeads.Application/Interfaces/IInventoryService.cs` | `GetLogsAsync` signature |
| Modify | `EliteLeads.Application/Services/MarketplaceService.cs` | Implement `GetListingsAsync` |
| Create | `EliteLeads.Application/Services/InventoryService.cs` | Implement `GetLogsAsync` |
| Modify | `EliteLeads.API/Controllers/MarketplaceController.cs` | Add `GET /api/marketplace/listings` |
| Create | `EliteLeads.API/Controllers/InventoryController.cs` | `GET /api/inventory/logs` |
| Modify | `EliteLeads.API/Program.cs` | Register `IInventoryService` |

### Frontend — create/modify

| Action | File | Purpose |
|--------|------|---------|
| Create | `frontend/eliteleads-ui/src/app/core/models/marketplace.model.ts` | `MarketplaceListing`, `MarketplaceListingsPage`, `MarketplaceFilter` interfaces |
| Create | `frontend/eliteleads-ui/src/app/core/models/inventory.model.ts` | `InventoryLogEntry`, `InventoryLogsPage`, `InventoryLogType` |
| Create | `frontend/eliteleads-ui/src/app/core/services/marketplace.service.ts` | `getListings()`, `acquireLead()`, `getCreditBalance()` |
| Create | `frontend/eliteleads-ui/src/app/core/services/inventory.service.ts` | `getLogs()` |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.ts` | Listings logic |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.html` | Listings template |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.scss` | Listings styles |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.ts` | Logs logic |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.html` | Logs template |
| Create | `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.scss` | Logs styles |
| Modify | `frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts` | Wire real components |

---

## Task 1: Backend DTOs

**Files:**
- Modify: `EliteLeads.Application/DTOs/MarketplaceDto.cs`
- Create: `EliteLeads.Application/DTOs/InventoryDto.cs`

- [ ] **Step 1: Add listing DTOs to MarketplaceDto.cs**

Open `EliteLeads.Application/DTOs/MarketplaceDto.cs` and append after the existing classes:

```csharp
public class MarketplaceListingsQueryDto
{
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? FiltersJson { get; set; }  // JSON: MarketplaceFilterDto
}

public class MarketplaceFilterDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Title { get; set; }
    public string? Company { get; set; }
    public DateTime? PublishedFrom { get; set; }
    public DateTime? PublishedTo { get; set; }
}

public class MarketplaceListingDto
{
    public long LeadId { get; set; }
    public string MaskedName { get; set; } = null!;
    public string? Title { get; set; }
    public string? CompanyName { get; set; }
    public DateTime? PublishedAt { get; set; }
    public long CostInCredits { get; set; }
    public bool IsAcquired { get; set; }
}

public class MarketplaceListingsPagedDto
{
    public List<MarketplaceListingDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
```

- [ ] **Step 2: Create InventoryDto.cs**

Create `EliteLeads.Application/DTOs/InventoryDto.cs` with this exact content:

```csharp
namespace EliteLeads.Application.DTOs;

public class InventoryLogEntryDto
{
    public string EntryId { get; set; } = null!;        // "acq-123", "imp-456", "add-789"
    public string Type { get; set; } = null!;           // "Acquired" | "Imported" | "Added"
    public string? LeadName { get; set; }               // Masked: "J. Smith"
    public string? Title { get; set; }
    public string? CompanyName { get; set; }
    public string? FileName { get; set; }               // Imported only
    public int? TotalRecords { get; set; }              // Imported only
    public int? SuccessfulRecords { get; set; }         // Imported only
    public int? FailedRecords { get; set; }             // Imported only
    public string PerformedByName { get; set; } = null!;
    public DateTime OccurredAt { get; set; }
    public long? CreditsSpent { get; set; }             // Acquired only
}

public class InventoryLogsPagedDto
{
    public List<InventoryLogEntryDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
```

- [ ] **Step 3: Build to verify no compile errors**

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Application/DTOs/MarketplaceDto.cs EliteLeads.Application/DTOs/InventoryDto.cs
git commit -m "feat: add MarketplaceListing and InventoryLog DTOs"
```

---

## Task 2: Backend Interfaces and Service Registration

**Files:**
- Modify: `EliteLeads.Application/Interfaces/IMarketplaceService.cs`
- Create: `EliteLeads.Application/Interfaces/IInventoryService.cs`
- Modify: `EliteLeads.API/Program.cs`

- [ ] **Step 1: Add GetListingsAsync to IMarketplaceService**

Open `EliteLeads.Application/Interfaces/IMarketplaceService.cs` and add one method before the closing brace:

```csharp
    /// <summary>
    /// Returns a paginated, masked list of public leads available in the marketplace pool.
    /// Filters by search text and/or structured filter object. Marks each listing as
    /// IsAcquired = true if the caller's agency already owns it.
    /// </summary>
    Task<ApiResponse<MarketplaceListingsPagedDto>> GetListingsAsync(MarketplaceListingsQueryDto query, long userId);
```

- [ ] **Step 2: Create IInventoryService.cs**

Create `EliteLeads.Application/Interfaces/IInventoryService.cs`:

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IInventoryService
{
    /// <summary>
    /// Returns a paginated unified intake log for the caller's agency.
    /// Sources: LeadAcquisition (Acquired), ImportLog (Imported), Lead manual adds (Added).
    /// Optionally filtered by type ("Acquired" | "Imported" | "Added") and free-text search.
    /// </summary>
    Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId);
}
```

- [ ] **Step 3: Register IInventoryService in Program.cs**

Open `EliteLeads.API/Program.cs`. After the line:
```csharp
builder.Services.AddScoped<IPermissionService, PermissionService>();
```
Add:
```csharp
builder.Services.AddScoped<IInventoryService, InventoryService>();
```

Also add the using at the top if needed — the using block already covers `EliteLeads.Application.Services` and `EliteLeads.Application.Interfaces` via existing registrations; no new using needed.

- [ ] **Step 4: Build to verify**

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)` (InventoryService not implemented yet — this will fail. See note.)

> **Note:** The build will fail with "InventoryService not found" after Step 3. Create a stub to unblock: create `EliteLeads.Application/Services/InventoryService.cs` with just the class declaration and a `throw new NotImplementedException()` body. Full implementation is in Task 4.

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;

namespace EliteLeads.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly EliteLeadsDbContext _context;

    public InventoryService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId)
        => throw new NotImplementedException();
}
```

Then build again:

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/Interfaces/IMarketplaceService.cs \
        EliteLeads.Application/Interfaces/IInventoryService.cs \
        EliteLeads.Application/Services/InventoryService.cs \
        EliteLeads.API/Program.cs
git commit -m "feat: add IInventoryService interface, stub, and DI registration"
```

---

## Task 3: Implement GetListingsAsync in MarketplaceService

**Files:**
- Modify: `EliteLeads.Application/Services/MarketplaceService.cs`

- [ ] **Step 1: Add using for JSON deserialization**

At the top of `MarketplaceService.cs`, ensure this using is present (add if missing):

```csharp
using System.Text.Json;
```

- [ ] **Step 2: Implement GetListingsAsync**

Add the following method to `MarketplaceService` (before the closing brace of the class):

```csharp
public async Task<ApiResponse<MarketplaceListingsPagedDto>> GetListingsAsync(
    MarketplaceListingsQueryDto query, long userId)
{
    await _enforcement.CheckFeatureAsync(userId, PlanFeature.Marketplace);

    var user = await _context.Users.FindAsync(userId);
    if (user == null)
        return ApiResponse<MarketplaceListingsPagedDto>.Fail("User not found.");

    var config = await _context.MarketplaceConfigs.FindAsync(1L);
    long costPerLead = config?.CostToAcquireLead ?? 5;

    // Parse advanced filter JSON
    MarketplaceFilterDto? filter = null;
    if (!string.IsNullOrWhiteSpace(query.FiltersJson))
    {
        try
        {
            filter = JsonSerializer.Deserialize<MarketplaceFilterDto>(query.FiltersJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch { /* invalid JSON — ignore filter */ }
    }

    // Base query: public leads not deleted
    var q = _context.Leads
        .Include(l => l.Company)
        .Where(l => l.IsPublic == true && l.IsDeleted != true)
        .AsNoTracking();

    // Free-text search across masked name, title, company
    if (!string.IsNullOrWhiteSpace(query.Search))
    {
        var s = query.Search.Trim().ToLower();
        q = q.Where(l =>
            (l.FirstName != null && l.FirstName.ToLower().Contains(s)) ||
            (l.LastName  != null && l.LastName.ToLower().Contains(s)) ||
            (l.Title     != null && l.Title.ToLower().Contains(s)) ||
            (l.Company   != null && l.Company.CompanyName != null && l.Company.CompanyName.ToLower().Contains(s)));
    }

    // Advanced filters
    if (filter != null)
    {
        if (!string.IsNullOrWhiteSpace(filter.FirstName))
            q = q.Where(l => l.FirstName != null && l.FirstName.ToLower().Contains(filter.FirstName.ToLower()));
        if (!string.IsNullOrWhiteSpace(filter.LastName))
            q = q.Where(l => l.LastName != null && l.LastName.ToLower().Contains(filter.LastName.ToLower()));
        if (!string.IsNullOrWhiteSpace(filter.Title))
            q = q.Where(l => l.Title != null && l.Title.ToLower().Contains(filter.Title.ToLower()));
        if (!string.IsNullOrWhiteSpace(filter.Company))
            q = q.Where(l => l.Company != null && l.Company.CompanyName != null
                && l.Company.CompanyName.ToLower().Contains(filter.Company.ToLower()));
        if (filter.PublishedFrom.HasValue)
            q = q.Where(l => l.UpdatedAt >= filter.PublishedFrom.Value);
        if (filter.PublishedTo.HasValue)
            q = q.Where(l => l.UpdatedAt <= filter.PublishedTo.Value);
    }

    var totalCount = await q.CountAsync();

    var pageSize = Math.Min(query.PageSize, 50);
    var page = Math.Max(query.Page, 1);

    var leads = await q
        .OrderByDescending(l => l.UpdatedAt)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    // Determine which leads the caller's agency has already acquired
    var leadIds = leads.Select(l => l.LeadId).ToList();
    var acquiredIds = await _context.LeadAcquisitions
        .Where(a => leadIds.Contains(a.LeadId ?? 0)
            && (user.AgencyId.HasValue ? a.AgencyId == user.AgencyId : a.OwnerId == userId)
            && a.IsDeleted != true)
        .Select(a => a.LeadId)
        .ToHashSetAsync();

    var items = leads.Select(l => new MarketplaceListingDto
    {
        LeadId      = l.LeadId,
        MaskedName  = $"{(l.FirstName?.Length > 0 ? l.FirstName[0] + "." : "?")} {l.LastName}".Trim(),
        Title       = l.Title,
        CompanyName = l.Company?.CompanyName,
        PublishedAt = l.UpdatedAt,
        CostInCredits = costPerLead,
        IsAcquired  = acquiredIds.Contains(l.LeadId)
    }).ToList();

    return ApiResponse<MarketplaceListingsPagedDto>.Ok(new MarketplaceListingsPagedDto
    {
        Items      = items,
        TotalCount = totalCount,
        Page       = page,
        PageSize   = pageSize
    });
}
```

- [ ] **Step 3: Build**

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Application/Services/MarketplaceService.cs
git commit -m "feat: implement GetListingsAsync — paginated masked marketplace pool"
```

---

## Task 4: Implement InventoryService.GetLogsAsync

**Files:**
- Modify: `EliteLeads.Application/Services/InventoryService.cs`

- [ ] **Step 1: Replace stub with full implementation**

Replace the entire content of `EliteLeads.Application/Services/InventoryService.cs`:

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly EliteLeadsDbContext _context;

    public InventoryService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return ApiResponse<InventoryLogsPagedDto>.Fail("User not found.");

        var agencyId = user.AgencyId;
        var normalizedType = type?.Trim().ToLower();

        pageSize = Math.Min(pageSize, 50);
        page = Math.Max(page, 1);
        var s = search?.Trim().ToLower();

        // ── 1. Acquired entries ──────────────────────────────────────────────
        var acquiredEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "acquired")
        {
            var acqQuery = _context.LeadAcquisitions
                .Include(a => a.Owner)
                .Include(a => a.Company)
                .Where(a => a.IsDeleted != true && a.AcquiredAt != null
                    && (agencyId.HasValue ? a.AgencyId == agencyId : a.OwnerId == userId))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                acqQuery = acqQuery.Where(a =>
                    (a.FirstName != null && a.FirstName.ToLower().Contains(s)) ||
                    (a.LastName  != null && a.LastName.ToLower().Contains(s)));

            acquiredEntries = await acqQuery
                .Select(a => new InventoryLogEntryDto
                {
                    EntryId          = "acq-" + a.AcquisitionId,
                    Type             = "Acquired",
                    LeadName         = (a.FirstName != null && a.FirstName.Length > 0
                                           ? a.FirstName.Substring(0, 1) + ". " : "? ")
                                       + a.LastName,
                    Title            = null,
                    CompanyName      = a.Company != null ? a.Company.CompanyName : null,
                    FileName         = null,
                    TotalRecords     = null,
                    SuccessfulRecords= null,
                    FailedRecords    = null,
                    PerformedByName  = a.Owner.UserName ?? "Unknown",
                    OccurredAt       = a.AcquiredAt!.Value,
                    CreditsSpent     = null   // resolved client-side from config; or set a fixed value here
                })
                .ToListAsync();
        }

        // ── 2. Imported entries ──────────────────────────────────────────────
        var importedEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "imported")
        {
            var impQuery = _context.ImportLogs
                .Include(i => i.User)
                .Where(i => i.UserId == userId
                    || (agencyId.HasValue && _context.Users
                        .Where(u => u.AgencyId == agencyId)
                        .Select(u => u.Id)
                        .Contains(i.UserId)))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                impQuery = impQuery.Where(i => i.FileName != null && i.FileName.ToLower().Contains(s));

            importedEntries = await impQuery
                .Select(i => new InventoryLogEntryDto
                {
                    EntryId           = "imp-" + i.ImportId,
                    Type              = "Imported",
                    LeadName          = null,
                    Title             = null,
                    CompanyName       = null,
                    FileName          = i.FileName,
                    TotalRecords      = i.TotalRecords,
                    SuccessfulRecords = i.SuccessfulRecords,
                    FailedRecords     = i.FailedRecords,
                    PerformedByName   = i.User.UserName ?? "Unknown",
                    OccurredAt        = i.ImportTime ?? DateTime.UtcNow,
                    CreditsSpent      = null
                })
                .ToListAsync();
        }

        // ── 3. Manually added entries ─────────────────────────────────────────
        var addedEntries = new List<InventoryLogEntryDto>();
        if (normalizedType == null || normalizedType == "added")
        {
            // Leads that belong to this agency, are not public, and have no acquisition record
            var acquiredLeadIds = await _context.LeadAcquisitions
                .Where(a => agencyId.HasValue ? a.AgencyId == agencyId : a.OwnerId == userId)
                .Select(a => a.LeadId)
                .ToListAsync();

            var addQuery = _context.Leads
                .Include(l => l.Company)
                .Include(l => l.CreatedByNavigation)
                .Where(l => l.IsDeleted != true
                    && (l.IsPublic == null || l.IsPublic == false)
                    && (agencyId.HasValue ? l.AgencyId == agencyId : l.OwnerId == userId)
                    && !acquiredLeadIds.Contains(l.LeadId))
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(s))
                addQuery = addQuery.Where(l =>
                    (l.FirstName != null && l.FirstName.ToLower().Contains(s)) ||
                    (l.LastName  != null && l.LastName.ToLower().Contains(s)));

            addedEntries = await addQuery
                .Select(l => new InventoryLogEntryDto
                {
                    EntryId          = "add-" + l.LeadId,
                    Type             = "Added",
                    LeadName         = (l.FirstName != null && l.FirstName.Length > 0
                                           ? l.FirstName.Substring(0, 1) + ". " : "? ")
                                       + l.LastName,
                    Title            = l.Title,
                    CompanyName      = l.Company != null ? l.Company.CompanyName : null,
                    FileName         = null,
                    TotalRecords     = null,
                    SuccessfulRecords= null,
                    FailedRecords    = null,
                    PerformedByName  = l.CreatedByNavigation != null
                                           ? l.CreatedByNavigation.UserName ?? "Unknown"
                                           : "Unknown",
                    OccurredAt       = l.CreatedAt ?? DateTime.UtcNow,
                    CreditsSpent     = null
                })
                .ToListAsync();
        }

        // ── Merge, sort, paginate ────────────────────────────────────────────
        var all = acquiredEntries
            .Concat(importedEntries)
            .Concat(addedEntries)
            .OrderByDescending(e => e.OccurredAt)
            .ToList();

        var totalCount = all.Count;
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return ApiResponse<InventoryLogsPagedDto>.Ok(new InventoryLogsPagedDto
        {
            Items      = items,
            TotalCount = totalCount,
            Page       = page,
            PageSize   = pageSize
        });
    }
}
```

- [ ] **Step 2: Build**

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/Services/InventoryService.cs
git commit -m "feat: implement InventoryService — unified Acquired/Imported/Added log"
```

---

## Task 5: Backend Controllers

**Files:**
- Modify: `EliteLeads.API/Controllers/MarketplaceController.cs`
- Create: `EliteLeads.API/Controllers/InventoryController.cs`

- [ ] **Step 1: Add GET /api/marketplace/listings to MarketplaceController**

Open `EliteLeads.API/Controllers/MarketplaceController.cs`. Add this action before `GetCredits`:

```csharp
/// <summary>
/// Returns paginated masked public leads available to acquire.
/// Accepts optional free-text search and a JSON filter object via query string.
/// </summary>
[HttpGet("listings")]
public async Task<IActionResult> GetListings(
    [FromQuery] string? search,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    [FromQuery] string? filters = null)
{
    var query = new MarketplaceListingsQueryDto
    {
        Search      = search,
        Page        = page,
        PageSize    = pageSize,
        FiltersJson = filters
    };
    var result = await _marketplace.GetListingsAsync(query, GetCurrentUserId());
    return result.Success ? Ok(result) : BadRequest(result);
}
```

Also add the using at the top of the file if not already present:
```csharp
using EliteLeads.Application.DTOs;
```

- [ ] **Step 2: Create InventoryController.cs**

Create `EliteLeads.API/Controllers/InventoryController.cs`:

```csharp
using System.Security.Claims;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventory;

    public InventoryController(IInventoryService inventory)
    {
        _inventory = inventory;
    }

    /// <summary>
    /// Returns the unified lead intake log (Acquired + Imported + Added) for the caller's agency.
    /// </summary>
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs(
        [FromQuery] string? type,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _inventory.GetLogsAsync(type, search, page, pageSize, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
```

- [ ] **Step 3: Build and verify both endpoints exist**

```bash
dotnet build EliteLeads.API/EliteLeads.API.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 4: Run API and verify Swagger shows new endpoints**

```bash
dotnet run --project EliteLeads.API
```

Open http://localhost:5170/swagger and confirm:
- `GET /api/marketplace/listings` is listed
- `GET /api/inventory/logs` is listed

Stop the API (Ctrl+C).

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.API/Controllers/MarketplaceController.cs \
        EliteLeads.API/Controllers/InventoryController.cs
git commit -m "feat: add GET /api/marketplace/listings and GET /api/inventory/logs endpoints"
```

---

## Task 6: Angular Models and Services

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/marketplace.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/models/inventory.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/marketplace.service.ts`
- Create: `frontend/eliteleads-ui/src/app/core/services/inventory.service.ts`

- [ ] **Step 1: Create marketplace.model.ts**

Create `frontend/eliteleads-ui/src/app/core/models/marketplace.model.ts`:

```typescript
export interface MarketplaceListing {
  leadId: number;
  maskedName: string;
  title: string | null;
  companyName: string | null;
  publishedAt: string | null;
  costInCredits: number;
  isAcquired: boolean;
}

export interface MarketplaceListingsPage {
  items: MarketplaceListing[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface MarketplaceFilter {
  firstName?: string | null;
  lastName?: string | null;
  title?: string | null;
  company?: string | null;
  publishedFrom?: string | null;
  publishedTo?: string | null;
}

export interface CreditBalance {
  balance: number;
  recentTransactions: CreditTransaction[];
}

export interface CreditTransaction {
  transactionId: number;
  type: string;
  credits: number;
  reason: string;
  relatedLeadId: number | null;
  createdAt: string;
}
```

- [ ] **Step 2: Create inventory.model.ts**

Create `frontend/eliteleads-ui/src/app/core/models/inventory.model.ts`:

```typescript
export type InventoryLogType = 'Acquired' | 'Imported' | 'Added';

export interface InventoryLogEntry {
  entryId: string;
  type: InventoryLogType;
  leadName: string | null;
  title: string | null;
  companyName: string | null;
  fileName: string | null;
  totalRecords: number | null;
  successfulRecords: number | null;
  failedRecords: number | null;
  performedByName: string;
  occurredAt: string;
  creditsSpent: number | null;
}

export interface InventoryLogsPage {
  items: InventoryLogEntry[];
  totalCount: number;
  page: number;
  pageSize: number;
}
```

- [ ] **Step 3: Create marketplace.service.ts**

Create `frontend/eliteleads-ui/src/app/core/services/marketplace.service.ts`:

```typescript
import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  MarketplaceListing,
  MarketplaceListingsPage,
  MarketplaceFilter,
  CreditBalance
} from '../models/marketplace.model';

@Injectable({ providedIn: 'root' })
export class MarketplaceService {
  private readonly apiUrl = `${environment.apiUrl}/marketplace`;

  constructor(private http: HttpClient) {}

  getListings(params: {
    search?: string;
    page?: number;
    pageSize?: number;
    filters?: MarketplaceFilter | null;
  }): Observable<ApiResponse<MarketplaceListingsPage>> {
    let httpParams = new HttpParams()
      .set('page', (params.page ?? 1).toString())
      .set('pageSize', (params.pageSize ?? 20).toString());

    if (params.search?.trim()) {
      httpParams = httpParams.set('search', params.search.trim());
    }
    if (params.filters) {
      const nonNull = Object.fromEntries(
        Object.entries(params.filters).filter(([, v]) => v != null && v !== '')
      );
      if (Object.keys(nonNull).length > 0) {
        httpParams = httpParams.set('filters', JSON.stringify(nonNull));
      }
    }

    return this.http.get<ApiResponse<MarketplaceListingsPage>>(
      `${this.apiUrl}/listings`,
      { params: httpParams }
    );
  }

  acquireLead(leadId: number): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(
      `${this.apiUrl}/leads/${leadId}/acquire`,
      {}
    );
  }

  getCreditBalance(): Observable<ApiResponse<CreditBalance>> {
    return this.http.get<ApiResponse<CreditBalance>>(`${this.apiUrl}/credits`);
  }
}
```

- [ ] **Step 4: Create inventory.service.ts**

Create `frontend/eliteleads-ui/src/app/core/services/inventory.service.ts`:

```typescript
import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { InventoryLogsPage } from '../models/inventory.model';

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly apiUrl = `${environment.apiUrl}/inventory`;

  constructor(private http: HttpClient) {}

  getLogs(params: {
    type?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  }): Observable<ApiResponse<InventoryLogsPage>> {
    let httpParams = new HttpParams()
      .set('page', (params.page ?? 1).toString())
      .set('pageSize', (params.pageSize ?? 20).toString());

    if (params.type) httpParams = httpParams.set('type', params.type);
    if (params.search?.trim()) httpParams = httpParams.set('search', params.search.trim());

    return this.http.get<ApiResponse<InventoryLogsPage>>(
      `${this.apiUrl}/logs`,
      { params: httpParams }
    );
  }
}
```

- [ ] **Step 5: TypeScript compile check**

```bash
cd frontend/eliteleads-ui && npx tsc --noEmit
```

Expected: no errors.

- [ ] **Step 6: Commit**

```bash
cd frontend/eliteleads-ui
git add src/app/core/models/marketplace.model.ts \
        src/app/core/models/inventory.model.ts \
        src/app/core/services/marketplace.service.ts \
        src/app/core/services/inventory.service.ts
git commit -m "feat: add marketplace and inventory Angular models and services"
```

---

## Task 7: LiveListingsComponent

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.scss`

- [ ] **Step 1: Create live-listings.component.ts**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.ts`:

```typescript
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { MessageService, ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { DialogModule } from 'primeng/dialog';
import { DatePickerModule } from 'primeng/datepicker';
import { PaginatorModule } from 'primeng/paginator';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { MarketplaceService } from '../../../../core/services/marketplace.service';
import { MarketplaceListing, MarketplaceFilter, CreditBalance } from '../../../../core/models/marketplace.model';

@Component({
  selector: 'app-live-listings',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    ButtonModule, InputTextModule, DialogModule, DatePickerModule,
    PaginatorModule, TagModule, ToastModule, ConfirmDialogModule,
    SkeletonModule, TooltipModule
  ],
  providers: [MessageService, ConfirmationService],
  templateUrl: './live-listings.component.html',
  styleUrl: './live-listings.component.scss'
})
export class LiveListingsComponent implements OnInit, OnDestroy {
  listings: MarketplaceListing[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  searchText = '';
  private search$ = new Subject<string>();

  // Active filter chips
  activeFilters: { key: string; label: string; value: string }[] = [];

  // Advanced filter dialog
  showFilterDialog = false;
  filterForm: MarketplaceFilter = {};
  filterFromDate: Date | null = null;
  filterToDate: Date | null = null;

  // Credit balance
  creditBalance: number | null = null;

  // Acquiring state
  acquiringId: number | null = null;

  private destroy$ = new Subject<void>();

  constructor(
    private marketplaceService: MarketplaceService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService
  ) {}

  ngOnInit(): void {
    this.loadCreditBalance();
    this.loadListings();

    this.search$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntil(this.destroy$))
      .subscribe(() => {
        this.currentPage = 1;
        this.loadListings();
      });
  }

  onSearchChange(): void {
    this.search$.next(this.searchText);
  }

  loadListings(): void {
    this.loading = true;
    const appliedFilter = this.buildFilterObject();

    this.marketplaceService.getListings({
      search: this.searchText || undefined,
      page: this.currentPage,
      pageSize: this.pageSize,
      filters: Object.keys(appliedFilter).length > 0 ? appliedFilter : null
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.listings = res.data.items;
          this.totalRecords = res.data.totalCount;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load listings' });
        this.loading = false;
      }
    });
  }

  loadCreditBalance(): void {
    this.marketplaceService.getCreditBalance()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success && res.data) this.creditBalance = res.data.balance;
        },
        error: () => {}
      });
  }

  onPageChange(event: any): void {
    this.currentPage = Math.floor((event.first ?? 0) / (event.rows ?? this.pageSize)) + 1;
    this.loadListings();
  }

  // ── Filter dialog ──────────────────────────────────────────────────────────

  openFilterDialog(): void {
    this.showFilterDialog = true;
  }

  applyFilters(): void {
    this.filterForm.publishedFrom = this.filterFromDate?.toISOString() ?? null;
    this.filterForm.publishedTo   = this.filterToDate?.toISOString() ?? null;
    this.buildActiveChips();
    this.showFilterDialog = false;
    this.currentPage = 1;
    this.loadListings();
  }

  resetFilters(): void {
    this.filterForm = {};
    this.filterFromDate = null;
    this.filterToDate = null;
    this.activeFilters = [];
    this.currentPage = 1;
    this.loadListings();
  }

  removeFilter(key: string): void {
    (this.filterForm as any)[key] = null;
    if (key === 'publishedFrom') this.filterFromDate = null;
    if (key === 'publishedTo')   this.filterToDate   = null;
    this.buildActiveChips();
    this.currentPage = 1;
    this.loadListings();
  }

  private buildActiveChips(): void {
    const chips: { key: string; label: string; value: string }[] = [];
    if (this.filterForm.firstName)    chips.push({ key: 'firstName',    label: 'First Name', value: this.filterForm.firstName });
    if (this.filterForm.lastName)     chips.push({ key: 'lastName',     label: 'Last Name',  value: this.filterForm.lastName });
    if (this.filterForm.title)        chips.push({ key: 'title',        label: 'Title',      value: this.filterForm.title });
    if (this.filterForm.company)      chips.push({ key: 'company',      label: 'Company',    value: this.filterForm.company });
    if (this.filterForm.publishedFrom) chips.push({ key: 'publishedFrom', label: 'From', value: new Date(this.filterForm.publishedFrom).toLocaleDateString() });
    if (this.filterForm.publishedTo)   chips.push({ key: 'publishedTo',   label: 'To',   value: new Date(this.filterForm.publishedTo).toLocaleDateString() });
    this.activeFilters = chips;
  }

  private buildFilterObject(): MarketplaceFilter {
    const f: MarketplaceFilter = {};
    if (this.filterForm.firstName)     f.firstName    = this.filterForm.firstName;
    if (this.filterForm.lastName)      f.lastName     = this.filterForm.lastName;
    if (this.filterForm.title)         f.title        = this.filterForm.title;
    if (this.filterForm.company)       f.company      = this.filterForm.company;
    if (this.filterForm.publishedFrom) f.publishedFrom = this.filterForm.publishedFrom;
    if (this.filterForm.publishedTo)   f.publishedTo   = this.filterForm.publishedTo;
    return f;
  }

  // ── Acquire ────────────────────────────────────────────────────────────────

  confirmAcquire(listing: MarketplaceListing): void {
    this.confirmationService.confirm({
      message: `This will deduct ${listing.costInCredits} credits. Continue?`,
      header: 'Acquire Lead',
      icon: 'pi pi-shopping-cart',
      accept: () => this.doAcquire(listing)
    });
  }

  private doAcquire(listing: MarketplaceListing): void {
    this.acquiringId = listing.leadId;
    this.marketplaceService.acquireLead(listing.leadId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: res => {
          if (res.success) {
            const item = this.listings.find(l => l.leadId === listing.leadId);
            if (item) item.isAcquired = true;
            if (this.creditBalance !== null) this.creditBalance -= listing.costInCredits;
            this.messageService.add({ severity: 'success', summary: 'Acquired', detail: `${listing.maskedName} added to your pipeline` });
          } else {
            this.messageService.add({ severity: 'error', summary: 'Failed', detail: res.message ?? 'Could not acquire lead' });
          }
          this.acquiringId = null;
        },
        error: err => {
          const msg = err?.error?.message ?? 'Could not acquire lead';
          this.messageService.add({ severity: 'error', summary: 'Failed', detail: msg });
          this.acquiringId = null;
        }
      });
  }

  getAvatarLetter(name: string): string {
    return name?.charAt(0)?.toUpperCase() ?? '?';
  }

  getAvatarColor(name: string): string {
    const colors = ['#cba6f7', '#89b4fa', '#a6e3a1', '#fab387', '#f38ba8', '#94e2d5'];
    const idx = (name?.charCodeAt(0) ?? 0) % colors.length;
    return colors[idx];
  }

  timeAgo(dateStr: string | null): string {
    if (!dateStr) return '';
    const diff = Date.now() - new Date(dateStr).getTime();
    const days = Math.floor(diff / 86400000);
    if (days === 0) return 'today';
    if (days === 1) return '1 day ago';
    if (days < 7) return `${days} days ago`;
    if (days < 30) return `${Math.floor(days / 7)} weeks ago`;
    return `${Math.floor(days / 30)} months ago`;
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 2: Create live-listings.component.html**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.html`:

```html
<p-toast />
<p-confirmDialog />

<div class="live-listings">

  <!-- Toolbar -->
  <div class="listings-toolbar">
    <div class="search-wrap">
      <i class="pi pi-search"></i>
      <input
        pInputText
        type="text"
        placeholder="Search leads…"
        [(ngModel)]="searchText"
        (ngModelChange)="onSearchChange()"
        class="search-input"
      />
    </div>

    <p-button
      label="Advanced Filter"
      icon="pi pi-sliders-h"
      severity="secondary"
      (onClick)="openFilterDialog()"
    />

    <div class="credit-badge" *ngIf="creditBalance !== null">
      <i class="pi pi-wallet"></i>
      Balance: <strong>{{ creditBalance }} credits</strong>
    </div>
  </div>

  <!-- Active filter chips -->
  <div class="filter-chips" *ngIf="activeFilters.length > 0">
    <span
      class="filter-chip"
      *ngFor="let chip of activeFilters"
      [attr.data-key]="chip.key"
    >
      {{ chip.label }}: {{ chip.value }}
      <i class="pi pi-times chip-remove" (click)="removeFilter(chip.key)"></i>
    </span>
    <span class="clear-all" (click)="resetFilters()">Clear all</span>
  </div>

  <!-- Lead list -->
  <div class="listings-list">

    <!-- Skeleton loading -->
    <ng-container *ngIf="loading">
      <div class="lead-row skeleton-row" *ngFor="let i of [1,2,3,4,5]">
        <p-skeleton shape="circle" size="36px" />
        <div class="lead-info">
          <p-skeleton width="140px" height="14px" />
          <p-skeleton width="200px" height="11px" styleClass="mt-1" />
        </div>
        <p-skeleton width="60px" height="11px" />
        <p-skeleton width="110px" height="32px" borderRadius="6px" />
      </div>
    </ng-container>

    <!-- Rows -->
    <ng-container *ngIf="!loading">
      <div
        class="lead-row"
        *ngFor="let listing of listings"
        [class.acquired]="listing.isAcquired"
      >
        <div
          class="avatar"
          [style.background]="getAvatarColor(listing.maskedName)"
        >
          {{ getAvatarLetter(listing.maskedName) }}
        </div>

        <div class="lead-info">
          <div class="lead-name">{{ listing.maskedName }}</div>
          <div class="lead-meta">
            {{ listing.title }}
            <span *ngIf="listing.title && listing.companyName"> · </span>
            {{ listing.companyName }}
          </div>
        </div>

        <div class="published-age">{{ timeAgo(listing.publishedAt) }}</div>

        <p-button
          *ngIf="!listing.isAcquired"
          [label]="'Acquire — ' + listing.costInCredits + ' cr'"
          icon="pi pi-shopping-cart"
          severity="success"
          size="small"
          [loading]="acquiringId === listing.leadId"
          (onClick)="confirmAcquire(listing)"
        />

        <p-button
          *ngIf="listing.isAcquired"
          label="✓ Acquired"
          severity="secondary"
          size="small"
          [disabled]="true"
        />
      </div>

      <!-- Empty state -->
      <div class="empty-state" *ngIf="listings.length === 0">
        <i class="pi pi-inbox"></i>
        <p>No public leads match your filters.</p>
      </div>
    </ng-container>
  </div>

  <!-- Paginator -->
  <p-paginator
    *ngIf="totalRecords > pageSize"
    [rows]="pageSize"
    [totalRecords]="totalRecords"
    (onPageChange)="onPageChange($event)"
  />

</div>

<!-- Advanced Filter Dialog -->
<p-dialog
  header="Advanced Filter"
  [(visible)]="showFilterDialog"
  [modal]="true"
  [style]="{ width: '480px' }"
  [closable]="true"
>
  <div class="filter-dialog-body">
    <div class="filter-row">
      <div class="filter-field">
        <label>First Name</label>
        <input pInputText type="text" [(ngModel)]="filterForm.firstName" placeholder="e.g. John" />
      </div>
      <div class="filter-field">
        <label>Last Name</label>
        <input pInputText type="text" [(ngModel)]="filterForm.lastName" placeholder="e.g. Smith" />
      </div>
    </div>
    <div class="filter-row">
      <div class="filter-field">
        <label>Job Title</label>
        <input pInputText type="text" [(ngModel)]="filterForm.title" placeholder="e.g. VP Sales" />
      </div>
      <div class="filter-field">
        <label>Company</label>
        <input pInputText type="text" [(ngModel)]="filterForm.company" placeholder="e.g. TechCorp" />
      </div>
    </div>
    <div class="filter-field full-width">
      <label>Published Date Range</label>
      <div class="date-range">
        <p-datepicker [(ngModel)]="filterFromDate" placeholder="From" dateFormat="yy-mm-dd" [showIcon]="true" />
        <p-datepicker [(ngModel)]="filterToDate"   placeholder="To"   dateFormat="yy-mm-dd" [showIcon]="true" />
      </div>
    </div>
  </div>

  <ng-template pTemplate="footer">
    <p-button label="Reset" severity="secondary" (onClick)="resetFilters(); showFilterDialog = false" />
    <p-button label="Apply Filters" icon="pi pi-check" (onClick)="applyFilters()" />
  </ng-template>
</p-dialog>
```

- [ ] **Step 3: Create live-listings.component.scss**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/live-listings/live-listings.component.scss`:

```scss
.live-listings {
  display: flex;
  flex-direction: column;
  gap: 0;
}

.listings-toolbar {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 14px 16px;
  background: var(--surface-card);
  border-bottom: 1px solid var(--surface-border);
  flex-wrap: wrap;

  .search-wrap {
    flex: 1;
    min-width: 200px;
    position: relative;
    display: flex;
    align-items: center;

    i {
      position: absolute;
      left: 10px;
      color: var(--text-color-secondary);
    }

    .search-input {
      width: 100%;
      padding-left: 32px;
    }
  }

  .credit-badge {
    display: flex;
    align-items: center;
    gap: 6px;
    font-size: 13px;
    color: var(--text-color-secondary);
    white-space: nowrap;

    strong {
      color: var(--green-400);
    }
  }
}

.filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  padding: 8px 16px;
  border-bottom: 1px solid var(--surface-border);
  background: var(--surface-ground);

  .filter-chip {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    background: var(--surface-card);
    border: 1px solid var(--primary-color);
    border-radius: 12px;
    padding: 3px 10px;
    font-size: 12px;
    color: var(--primary-color);

    .chip-remove {
      cursor: pointer;
      font-size: 10px;
      color: var(--red-400);

      &:hover { opacity: 0.7; }
    }
  }

  .clear-all {
    display: flex;
    align-items: center;
    font-size: 12px;
    color: var(--red-400);
    cursor: pointer;
    padding: 0 4px;

    &:hover { text-decoration: underline; }
  }
}

.listings-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 10px 16px;
}

.lead-row {
  display: flex;
  align-items: center;
  gap: 12px;
  background: var(--surface-card);
  border-radius: 8px;
  padding: 10px 14px;
  transition: opacity 0.2s;

  &.acquired {
    opacity: 0.55;
  }

  &.skeleton-row {
    background: transparent;
  }

  .avatar {
    width: 36px;
    height: 36px;
    border-radius: 50%;
    display: flex;
    align-items: center;
    justify-content: center;
    font-weight: 700;
    font-size: 14px;
    color: #1e1e2e;
    flex-shrink: 0;
  }

  .lead-info {
    flex: 1;
    min-width: 0;

    .lead-name {
      font-size: 14px;
      font-weight: 600;
      color: var(--text-color);
    }

    .lead-meta {
      font-size: 12px;
      color: var(--text-color-secondary);
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }
  }

  .published-age {
    font-size: 12px;
    color: var(--text-color-secondary);
    white-space: nowrap;
  }
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 48px;
  color: var(--text-color-secondary);
  gap: 12px;

  i { font-size: 2.5rem; }
  p { margin: 0; font-size: 14px; }
}

.filter-dialog-body {
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 8px 0;

  .filter-row {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 12px;
  }

  .filter-field {
    display: flex;
    flex-direction: column;
    gap: 6px;

    &.full-width { grid-column: span 2; }

    label {
      font-size: 11px;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      color: var(--text-color-secondary);
    }

    input { width: 100%; }
  }

  .date-range {
    display: flex;
    gap: 10px;

    p-calendar { flex: 1; }
  }
}
```

- [ ] **Step 4: TypeScript compile check**

```bash
cd frontend/eliteleads-ui && npx tsc --noEmit
```

Expected: no errors.

- [ ] **Step 5: Commit**

```bash
cd frontend/eliteleads-ui
git add src/app/features/inventory/components/live-listings/
git commit -m "feat: add LiveListingsComponent — marketplace browse with filter chips and acquire flow"
```

---

## Task 8: InventoryLogsComponent

**Files:**
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.ts`
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.html`
- Create: `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.scss`

- [ ] **Step 1: Create inventory-logs.component.ts**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.ts`:

```typescript
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { ToastModule } from 'primeng/toast';
import { PaginatorModule } from 'primeng/paginator';
import { SkeletonModule } from 'primeng/skeleton';
import { InventoryService } from '../../../../core/services/inventory.service';
import { InventoryLogEntry, InventoryLogType } from '../../../../core/models/inventory.model';

@Component({
  selector: 'app-inventory-logs',
  standalone: true,
  imports: [
    CommonModule, FormsModule, DatePipe,
    ButtonModule, InputTextModule, TagModule,
    ToastModule, PaginatorModule, SkeletonModule
  ],
  providers: [MessageService],
  templateUrl: './inventory-logs.component.html',
  styleUrl: './inventory-logs.component.scss'
})
export class InventoryLogsComponent implements OnInit, OnDestroy {
  logs: InventoryLogEntry[] = [];
  loading = true;
  totalRecords = 0;
  readonly pageSize = 20;
  currentPage = 1;

  searchText = '';
  activeType: string = 'All';
  readonly typeOptions = ['All', 'Acquired', 'Imported', 'Added'];

  private search$ = new Subject<string>();
  private destroy$ = new Subject<void>();

  constructor(
    private inventoryService: InventoryService,
    private messageService: MessageService
  ) {}

  ngOnInit(): void {
    this.loadLogs();

    this.search$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntil(this.destroy$))
      .subscribe(() => {
        this.currentPage = 1;
        this.loadLogs();
      });
  }

  onSearchChange(): void {
    this.search$.next(this.searchText);
  }

  setType(type: string): void {
    this.activeType = type;
    this.currentPage = 1;
    this.loadLogs();
  }

  loadLogs(): void {
    this.loading = true;
    this.inventoryService.getLogs({
      type: this.activeType === 'All' ? undefined : this.activeType,
      search: this.searchText || undefined,
      page: this.currentPage,
      pageSize: this.pageSize
    }).pipe(takeUntil(this.destroy$)).subscribe({
      next: res => {
        if (res.success && res.data) {
          this.logs = res.data.items;
          this.totalRecords = res.data.totalCount;
        }
        this.loading = false;
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to load inventory logs' });
        this.loading = false;
      }
    });
  }

  onPageChange(event: any): void {
    this.currentPage = Math.floor((event.first ?? 0) / (event.rows ?? this.pageSize)) + 1;
    this.loadLogs();
  }

  getTagSeverity(type: InventoryLogType): 'info' | 'warn' | 'success' {
    switch (type) {
      case 'Acquired': return 'info';
      case 'Imported': return 'warn';
      case 'Added':    return 'success';
    }
  }

  getDotColor(type: InventoryLogType): string {
    switch (type) {
      case 'Acquired': return '#89b4fa';
      case 'Imported': return '#fab387';
      case 'Added':    return '#a6e3a1';
    }
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

- [ ] **Step 2: Create inventory-logs.component.html**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.html`:

```html
<p-toast />

<div class="inventory-logs">

  <!-- Toolbar -->
  <div class="logs-toolbar">
    <div class="search-wrap">
      <i class="pi pi-search"></i>
      <input
        pInputText
        type="text"
        placeholder="Search logs…"
        [(ngModel)]="searchText"
        (ngModelChange)="onSearchChange()"
        class="search-input"
      />
    </div>

    <div class="type-chips">
      <span
        class="type-chip"
        *ngFor="let t of typeOptions"
        [class.active]="activeType === t"
        [attr.data-type]="t"
        (click)="setType(t)"
      >
        {{ t }}
      </span>
    </div>
  </div>

  <!-- Log rows -->
  <div class="logs-list">

    <!-- Skeleton -->
    <ng-container *ngIf="loading">
      <div class="log-row skeleton-row" *ngFor="let i of [1,2,3,4,5]">
        <p-skeleton shape="circle" size="10px" />
        <p-skeleton width="72px" height="22px" borderRadius="4px" />
        <div class="log-content">
          <p-skeleton width="200px" height="13px" />
          <p-skeleton width="140px" height="11px" styleClass="mt-1" />
        </div>
        <p-skeleton width="70px" height="11px" />
      </div>
    </ng-container>

    <!-- Rows -->
    <ng-container *ngIf="!loading">
      <div class="log-row" *ngFor="let log of logs">
        <div class="dot" [style.background]="getDotColor(log.type)"></div>

        <p-tag
          [value]="log.type.toUpperCase()"
          [severity]="getTagSeverity(log.type)"
          class="type-badge"
        />

        <div class="log-content">
          <!-- Acquired / Added -->
          <ng-container *ngIf="log.type !== 'Imported'">
            <div class="log-primary">
              {{ log.leadName }}
              <span class="log-secondary" *ngIf="log.title"> — {{ log.title }}</span>
              <span class="log-secondary" *ngIf="log.companyName"> · {{ log.companyName }}</span>
            </div>
            <div class="log-sub">
              {{ log.type === 'Acquired' ? 'Acquired from marketplace' : 'Added manually' }}
              by <span class="actor">{{ log.performedByName }}</span>
            </div>
          </ng-container>

          <!-- Imported -->
          <ng-container *ngIf="log.type === 'Imported'">
            <div class="log-primary">{{ log.fileName ?? 'Unnamed import' }}</div>
            <div class="log-sub">
              <span class="success-count">{{ log.successfulRecords ?? 0 }} added</span>
              <ng-container *ngIf="(log.failedRecords ?? 0) > 0">
                &nbsp;·&nbsp;<span class="fail-count">{{ log.failedRecords }} failed</span>
              </ng-container>
              &nbsp;·&nbsp; by <span class="actor">{{ log.performedByName }}</span>
            </div>
          </ng-container>
        </div>

        <div class="log-meta">
          <div>{{ log.occurredAt | date:'MMM d, y' }}</div>
          <div class="credits-spent" *ngIf="log.creditsSpent">−{{ log.creditsSpent }} cr</div>
        </div>
      </div>

      <!-- Empty state -->
      <div class="empty-state" *ngIf="logs.length === 0">
        <i class="pi pi-list"></i>
        <p>No intake activity yet.</p>
      </div>
    </ng-container>

  </div>

  <!-- Paginator -->
  <p-paginator
    *ngIf="totalRecords > pageSize"
    [rows]="pageSize"
    [totalRecords]="totalRecords"
    (onPageChange)="onPageChange($event)"
  />

</div>
```

- [ ] **Step 3: Create inventory-logs.component.scss**

Create `frontend/eliteleads-ui/src/app/features/inventory/components/inventory-logs/inventory-logs.component.scss`:

```scss
.inventory-logs {
  display: flex;
  flex-direction: column;
}

.logs-toolbar {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  background: var(--surface-card);
  border-bottom: 1px solid var(--surface-border);
  flex-wrap: wrap;

  .search-wrap {
    flex: 1;
    min-width: 180px;
    position: relative;
    display: flex;
    align-items: center;

    i {
      position: absolute;
      left: 10px;
      color: var(--text-color-secondary);
    }

    .search-input {
      width: 100%;
      padding-left: 32px;
    }
  }

  .type-chips {
    display: flex;
    gap: 6px;
    flex-wrap: wrap;

    .type-chip {
      padding: 4px 14px;
      border-radius: 12px;
      font-size: 12px;
      cursor: pointer;
      border: 1px solid var(--surface-border);
      color: var(--text-color-secondary);
      background: var(--surface-ground);
      transition: all 0.15s;

      &:hover { border-color: var(--primary-color); color: var(--primary-color); }

      &.active {
        background: var(--primary-color);
        color: var(--primary-color-text);
        border-color: var(--primary-color);
        font-weight: 600;
      }

      &[data-type="Acquired"].active { background: var(--blue-400); border-color: var(--blue-400); }
      &[data-type="Imported"].active { background: var(--orange-400); border-color: var(--orange-400); }
      &[data-type="Added"].active    { background: var(--green-400); border-color: var(--green-400); color: #1e1e2e; }
    }
  }
}

.logs-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 10px 16px;
}

.log-row {
  display: flex;
  align-items: center;
  gap: 12px;
  background: var(--surface-card);
  border-radius: 8px;
  padding: 10px 14px;

  &.skeleton-row { background: transparent; }

  .dot {
    width: 10px;
    height: 10px;
    border-radius: 50%;
    flex-shrink: 0;
  }

  .type-badge {
    flex-shrink: 0;
    width: 80px;
    text-align: center;
  }

  .log-content {
    flex: 1;
    min-width: 0;

    .log-primary {
      font-size: 13px;
      font-weight: 600;
      color: var(--text-color);

      .log-secondary {
        font-weight: 400;
        color: var(--text-color-secondary);
      }
    }

    .log-sub {
      font-size: 11px;
      color: var(--text-color-secondary);
      margin-top: 2px;

      .actor { color: var(--primary-color); }
      .success-count { color: var(--green-400); }
      .fail-count { color: var(--red-400); }
    }
  }

  .log-meta {
    text-align: right;
    font-size: 11px;
    color: var(--text-color-secondary);
    white-space: nowrap;

    .credits-spent { color: var(--green-400); margin-top: 2px; }
  }
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  padding: 48px;
  color: var(--text-color-secondary);
  gap: 12px;

  i { font-size: 2.5rem; }
  p { margin: 0; font-size: 14px; }
}
```

- [ ] **Step 4: TypeScript compile check**

```bash
cd frontend/eliteleads-ui && npx tsc --noEmit
```

Expected: no errors.

- [ ] **Step 5: Commit**

```bash
cd frontend/eliteleads-ui
git add src/app/features/inventory/components/inventory-logs/
git commit -m "feat: add InventoryLogsComponent — unified Acquired/Imported/Added timeline"
```

---

## Task 9: Wire Routes and Verify

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts`

- [ ] **Step 1: Update inventory.routes.ts**

Replace the entire content of `frontend/eliteleads-ui/src/app/features/inventory/inventory.routes.ts`:

```typescript
import { Routes } from '@angular/router';
import { ComingSoonComponent } from '../../shared/components/coming-soon/coming-soon.component';

export const INVENTORY_ROUTES: Routes = [
  {
    path: 'listings',
    loadComponent: () =>
      import('./components/live-listings/live-listings.component').then(
        m => m.LiveListingsComponent
      ),
    data: { title: 'Live Listings' }
  },
  {
    path: 'map',
    component: ComingSoonComponent,
    data: { title: 'Interactive Map' }
  },
  {
    path: 'logs',
    loadComponent: () =>
      import('./components/inventory-logs/inventory-logs.component').then(
        m => m.InventoryLogsComponent
      ),
    data: { title: 'Inventory Logs' }
  },
  { path: '', redirectTo: 'listings', pathMatch: 'full' }
];
```

- [ ] **Step 2: Build Angular**

```bash
cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.` with 0 errors.

- [ ] **Step 3: Start API and Angular dev server**

Terminal 1:
```bash
dotnet run --project EliteLeads.API
```

Terminal 2:
```bash
cd frontend/eliteleads-ui && ng serve
```

- [ ] **Step 4: Manual smoke test — Live Listings**

1. Open http://localhost:4200, log in as an Admin user
2. Navigate to Inventory → Live Listings
3. Verify: list loads, skeleton shows during load, rows appear with masked names
4. Type in search box — verify list filters after 300ms debounce
5. Click "Advanced Filter" — verify dialog opens with all fields
6. Fill in Title = "VP" and click Apply — verify chip appears above list, list refilters
7. Click × on chip — verify filter removed, list refreshes
8. Click "Acquire — N cr" on a non-acquired lead — verify confirmation dialog appears
9. Confirm — verify row turns greyed/acquired, credit balance decreases, success toast appears
10. Verify attempting to acquire an already-acquired lead shows "✓ Acquired" button (disabled)

- [ ] **Step 5: Manual smoke test — Inventory Logs**

1. Navigate to Inventory → Inventory Logs
2. Verify: all three entry types appear (Acquired, Imported, Added) with correct badges
3. Click "Acquired" type chip — verify only acquired entries show
4. Click "All" — verify all entries return
5. Type in search box — verify list filters

- [ ] **Step 6: Commit**

```bash
cd frontend/eliteleads-ui
git add src/app/features/inventory/inventory.routes.ts
git commit -m "feat: wire inventory routes — Live Listings and Inventory Logs live"
```
