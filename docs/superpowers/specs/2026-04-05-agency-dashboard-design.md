# Agency Dashboard — Sub-project 4 Design

**Date:** 2026-04-05
**Status:** Approved
**Scope:** Full-stack — `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`

---

## Goal

Add a dedicated `/agency-dashboard` page that gives agency members a real-time view of their agency's pipeline health: summary stats, per-campaign progress, and (for the agency owner) a member performance table.

---

## Access Control

- **Route guard:** `/agency-dashboard` is accessible only to authenticated users whose `AgencyId` is set (i.e., they belong to an agency).
- **Member performance table:** Populated only when the authenticated user is the agency owner (`user.Id == agency.OwnerUserId`). Non-owner members receive an empty `Members` list — the table is hidden in the UI.
- **Non-agency users** hitting `GET /api/agency-dashboard` receive a 400 response.

---

## Backend

### New Files

#### `EliteLeads.Application/DTOs/AgencyDashboardDto.cs`

```csharp
namespace EliteLeads.Application.DTOs;

public class AgencyDashboardDto
{
    public string AgencyName { get; set; } = string.Empty;
    public int TotalMembers { get; set; }
    public int TotalAcquiredLeads { get; set; }
    public int WonLeads { get; set; }
    public int ActiveCampaigns { get; set; }
    public long CreditBalance { get; set; }
    public List<CampaignProgressDto> Campaigns { get; set; } = new();
    public List<MemberPerformanceDto> Members { get; set; } = new();
}

public class MemberPerformanceDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int AcquiredLeads { get; set; }
    public int WonLeads { get; set; }
}
```

`CampaignProgressDto` is reused from `EliteLeads.Application/DTOs/CampaignDto.cs` — no new DTO needed.

#### `EliteLeads.Application/Interfaces/IAgencyDashboardService.cs`

```csharp
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IAgencyDashboardService
{
    Task<ApiResponse<AgencyDashboardDto>> GetDashboardAsync(long userId);
}
```

#### `EliteLeads.Application/Services/AgencyDashboardService.cs`

One method. Queries:

1. **Agency lookup:** `FindAsync(user.AgencyId)` — returns Fail if not found or inactive.
2. **Summary stats** (separate async calls, all agency-scoped):
   - `TotalMembers`: `Users.Count(u => u.AgencyId == agencyId)`
   - `TotalAcquiredLeads`: `LeadAcquisitions.Count(a => a.AgencyId == agencyId && a.IsDeleted != true)`
   - `WonLeads`: `LeadAcquisitions.Count(a => a.AgencyId == agencyId && a.IsDeleted != true && a.PipelineStage != null && a.PipelineStage.IsWon)`  — requires `Include(PipelineStage)` or a join
   - `ActiveCampaigns`: `Campaigns.Count(c => c.AgencyId == agencyId && !c.IsDeleted)`
   - `CreditBalance`: `LeadCreditTransactions.Where(t => t.AgencyId == agencyId).SumAsync(t => (long?)t.Credits) ?? 0L`
3. **Campaign progress:** Load all non-deleted campaigns for the agency, then for each compute the same stats as `CampaignService.GetProgressAsync` (acquisition IDs → won/lost from pipeline stage, task counts). To avoid N+1, load all campaign leads and acquisitions in two bulk queries, then compute in-memory per campaign.
4. **Member performance** (owner only): Group `LeadAcquisitions` by `OwnerId` where `AgencyId == agencyId && IsDeleted != true`, join users for names, count won leads per member via `PipelineStage.IsWon`.

#### `EliteLeads.API/Controllers/AgencyDashboardController.cs`

```
[ApiController]
[Route("api/agency-dashboard")]
[Authorize]
GET /api/agency-dashboard  →  GetDashboardAsync(GetCurrentUserId())
                              result.Success ? Ok(result) : BadRequest(result)
```

### Modified Files

- `EliteLeads.API/Program.cs` — add `builder.Services.AddScoped<IAgencyDashboardService, AgencyDashboardService>();`

---

## Frontend (Angular)

### New Files

All under `frontend/eliteleads-ui/src/app/features/agencies/`:

| File | Responsibility |
|------|----------------|
| `models/agency-dashboard.model.ts` | TypeScript interfaces matching backend DTOs |
| `services/agency-dashboard.service.ts` | `GET /api/agency-dashboard` → `Observable<AgencyDashboardDto>` |
| `components/agency-dashboard/agency-dashboard.component.ts` | Smart component — loads data on init, exposes `isOwner` flag |
| `components/agency-dashboard/agency-dashboard.component.html` | Layout B template (see UI Layout below) |
| `components/agency-dashboard/agency-dashboard.component.scss` | Component-scoped styles |

### Modified Files

| File | Change |
|------|--------|
| `features/agencies/agencies.routes.ts` | Add route: `{ path: '', component: AgencyDashboardComponent }` |
| `app/app.routes.ts` | Add: `{ path: 'agency-dashboard', loadChildren: () => import('./features/agencies/agencies.routes') }` with auth guard |
| `layout/layout.component.html` | Add sidebar item "Agency Dashboard" visible only when `currentUser.agencyId` is set |

### UI Layout (Layout B)

```
┌────────────────────────────────────────────────────────────────┐
│  Agency Dashboard — [Agency Name]                              │
├──────────┬──────────────┬───────────┬────────────┬────────────┤
│ Members  │ Acq. Leads   │ Won Leads │ Campaigns  │  Credits   │
│   24     │    182       │    47     │     6      │   1,240    │
├──────────┴──────────────┴───────────┴────────────┴────────────┤
│  CAMPAIGN PROGRESS (left, 60%)  │  MEMBER PERFORMANCE (right) │
│  ┌──────────────────────────┐   │  (hidden for non-owners)    │
│  │ Campaign name            │   │  ┌────────┬───────┬──────┐  │
│  │ 40 leads · 12 won · 8 lost│  │  │ Name   │  Acq  │  Won │  │
│  │ ████░░░░░░░░ 30%         │   │  ├────────┼───────┼──────┤  │
│  └──────────────────────────┘   │  │ Sarah  │  32   │  11  │  │
│  ...more campaigns               │  │ Mark   │  28   │   9  │  │
│                                  │  └────────┴───────┴──────┘  │
└──────────────────────────────────┴─────────────────────────────┘
```

**PrimeNG components used:**
- Summary stats: `p-card` with number + label
- Campaign progress: `p-card` + `p-progressBar` (win rate = WonLeads / TotalLeads × 100)
- Member table: `p-table` with `[value]="dashboard.members"`
- Loading state: `p-skeleton` while API call is in flight
- Error state: `p-message` if API returns failure

### TypeScript Models

```typescript
export interface AgencyDashboardDto {
  agencyName: string;
  totalMembers: number;
  totalAcquiredLeads: number;
  wonLeads: number;
  activeCampaigns: number;
  creditBalance: number;
  campaigns: CampaignProgressDto[];
  members: MemberPerformanceDto[];
}

export interface CampaignProgressDto {
  campaignId: number;
  campaignName: string;
  totalLeads: number;
  wonLeads: number;
  lostLeads: number;
  activeTasks: number;
  completedTasks: number;
}

export interface MemberPerformanceDto {
  userId: number;
  fullName: string;
  acquiredLeads: number;
  wonLeads: number;
}
```

### `isOwner` detection

`AgencyDashboardDto.members` is an empty array for non-owners. The component checks `dashboard.members.length > 0` to decide whether to show the member table. No separate role-check call needed.

---

## Error States

| Condition | Backend | Frontend |
|-----------|---------|----------|
| User has no agency | `ApiResponse.Fail("Agency account required.")` → 400 | Redirect to `/dashboard` |
| Agency not found / inactive | `ApiResponse.Fail("Agency not found.")` → 400 | Show `p-message` error |
| API error | 400/500 | Show `p-message` with retry button |

---

## Out of Scope

- Drill-down from a campaign card to the campaign detail page (Sub-project 5 territory)
- Filtering/sorting the member table
- Date range filtering on stats
- Real-time updates (polling or WebSocket)
