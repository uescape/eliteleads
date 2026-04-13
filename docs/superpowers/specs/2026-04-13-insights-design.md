# Phase E — Insights Design

**Date:** 2026-04-13
**Status:** Approved
**Scope:** Three Angular screens under `/insights`: Agency Performance, Lead Velocity, Conversion Reports. All replace existing ComingSoon routes.

---

## 1. Context

The existing backend has rich data for reporting:
- `LeadAcquisition` — marketplace-acquired leads with `AcquiredAt`, `AgencyId`, `CreatedBy`, `PipelineStageId` (current stage via latest `LeadHistory`)
- `LeadHistory` — stage transition log: `LeadId`/`AcquisitionId`, `PipelineStageId`, `ChangeTime`, `ChangedBy`
- `LeadTask` — tasks per lead: `AssignedToUserId`, `CompletedAt`, `AgencyId`, `CampaignId`
- `Campaign` / `CampaignLead` — campaigns with lead associations
- `LeadCreditTransaction` — credit debit/credit events: `AgencyId`, `UserId`, `Credits`, `Type`, `CreatedAt`
- `ImportLog` — CSV import batches: `ImportTime`, `UserId`, `TotalRecords`, `SuccessfulRecords`
- `PipelineStage` — stages with `StageName`, `Color`, `IsWon`, `IsLost`, `AgencyId`
- `Lead` — manually added leads: `CreatedAt`, `AgencyId`, `IsPublic`, no `LeadAcquisition`

Two existing services provide related but separate data:
- `DashboardService` — global totals (no agency scope, no date filtering)
- `AgencyDashboardService` — agency snapshot (no trend data, no date filtering)

Phase E adds time-windowed, trend-oriented analytics with date range filtering.

---

## 2. Backend

### 2.1 New `InsightsController`

Location: `EliteLeads.API/Controllers/InsightsController.cs`
Route: `/api/insights`
Authorization: `[Authorize(Roles = "Admin")]`

Three endpoints:

```
GET /api/insights/agency-performance?from={ISO}&to={ISO}
GET /api/insights/lead-velocity?from={ISO}&to={ISO}
GET /api/insights/conversion-reports?from={ISO}&to={ISO}
```

`from` and `to` are ISO 8601 date strings (e.g., `2026-04-01`). Both required. Controller parses them as `DateTime` with `DateTimeKind.Utc`. If either is missing or unparseable, return 400.

### 2.2 Date Grouping Resolution

The service auto-selects trend resolution from the date range span:

| Range span | Resolution | Group key |
|-----------|-----------|-----------|
| ≤ 14 days | Daily | `date.Date` |
| ≤ 90 days | Weekly | Monday of the ISO week (`date.AddDays(-(int)date.DayOfWeek + 1)`) |
| > 90 days | Monthly | `new DateTime(date.Year, date.Month, 1)` |

All trend arrays use the same resolution so chart x-axes are consistent across a screen.

### 2.3 `IInsightsService` Interface

Location: `EliteLeads.Application/Interfaces/IInsightsService.cs`

```csharp
public interface IInsightsService
{
    Task<ApiResponse<AgencyPerformanceDto>> GetAgencyPerformanceAsync(DateTime from, DateTime to, long userId);
    Task<ApiResponse<LeadVelocityDto>> GetLeadVelocityAsync(DateTime from, DateTime to, long userId);
    Task<ApiResponse<ConversionReportsDto>> GetConversionReportsAsync(DateTime from, DateTime to, long userId);
}
```

### 2.4 `InsightsService`

Location: `EliteLeads.Application/Services/InsightsService.cs`

All queries are scoped to `AgencyId` of the calling user (resolved via `Users` table from `userId`). Uses `AsNoTracking()` throughout.

**Entity notes (verified against migration/snapshot):**
- `LeadAcquisition.PipelineStageId` — direct FK to current stage (updated by `MoveToStageAsync`). Use this for current-stage queries.
- `LeadActivity` — stage change log: `ActivityType = "StageChanged"`, `AcquiredLeadId`, `UserId`, `CreatedAt`, `OldValue` (old stage name), `NewValue` (new stage name). No `AgencyId` column — scope via join to `LeadAcquisition.AgencyId`.
- `LeadAcquisition.OwnerId` — the assigned owner (not `CreatedBy`). `CreatedBy` is who acquired it from marketplace.
- `LeadHistory` — audit log (JSON `OldValues`/`NewValues`). Not used by InsightsService; use `LeadActivity` for stage changes.

**`GetAgencyPerformanceAsync`:**
1. Resolve `agencyId` from `userId`
2. Determine resolution from `(to - from).TotalDays`
3. **Members leaderboard** — fetch all agency users; for each:
   - `AcquiredLeads`: `LeadAcquisitions.Count(a => a.AgencyId == agencyId && a.OwnerId == memberId && a.AcquiredAt >= from && a.AcquiredAt <= to && a.IsDeleted != true)`
   - `WonLeads`: `LeadAcquisitions.Count(a => a.AgencyId == agencyId && a.OwnerId == memberId && a.IsDeleted != true && a.PipelineStage != null && a.PipelineStage.IsWon && a.UpdatedAt >= from && a.UpdatedAt <= to)`
   - `ActiveCampaigns`: `Campaigns.Count(c => c.AgencyId == agencyId && c.CreatedBy == memberId && c.Status == "Active" && c.IsDeleted != true)`
   - `TasksCompleted`: `LeadTasks.Count(t => t.AgencyId == agencyId && t.AssignedToUserId == memberId && t.CompletedAt >= from && t.CompletedAt <= to && !t.IsDeleted)`
4. **Credit trend** — `LeadCreditTransactions` where `AgencyId == agencyId && CreatedAt >= from && CreatedAt <= to`, group by resolution date, sum `Credits` where `Credits < 0` (debits) → negate to positive
5. **Credits by member** — same transactions grouped by `UserId`, join user name, sum debits
6. **Intake trend** — three sources grouped by resolution date:
   - Acquired: `LeadAcquisitions.AcquiredAt` within range, `AgencyId` match
   - Imported: `ImportLogs.ImportTime` within range, `UserId` in agency users id list
   - Added: `Leads` where `AgencyId == agencyId && CreatedAt >= from && CreatedAt <= to && (IsPublic == null || IsPublic == false)` and no `LeadAcquisition` for that `LeadId` scoped to the agency
   - Merge the three into a unified date-keyed dictionary, filling missing dates with 0

**`GetLeadVelocityAsync`:**
1. Resolve `agencyId`
2. **Funnel (current snapshot)** — load active `PipelineStages` (agency-scoped, `!IsDeleted`, ordered by `DisplayOrder`). For each stage: `LeadAcquisitions.Count(a => a.AgencyId == agencyId && a.PipelineStageId == stage.StageId && a.IsDeleted != true)`. Return `(StageName, Color, LeadCount)`.
3. **Time in stage** — fetch `LeadActivities` where `ActivityType == "StageChanged"` joined to `LeadAcquisitions` (for agency scope via `AcquiredLeadId`), `CreatedAt` within range, ordered by `(AcquiredLeadId, CreatedAt)`. For each consecutive pair with the same `AcquiredLeadId`, attribute `(next.CreatedAt - current.CreatedAt).TotalDays` to `current.OldValue` (the stage they were leaving). Average per stage name. Load in-memory.
4. **Throughput** — grouped by resolution:
   - Entering: `LeadAcquisitions.AcquiredAt` within range, agency-scoped
   - Exiting: `LeadAcquisitions` where `PipelineStage.IsWon || PipelineStage.IsLost` and `UpdatedAt` within range, agency-scoped (approximate — `UpdatedAt` reflects last stage move)

**`GetConversionReportsAsync`:**
1. Resolve `agencyId`
2. **Win/Loss trend** — `LeadAcquisitions` (agency-scoped) where `PipelineStage.IsWon || PipelineStage.IsLost` and `UpdatedAt` within range. Group by resolution date → count `IsWon` vs `IsLost`. (Uses `UpdatedAt` as proxy for when they reached the final stage.)
3. **Win rate by source** — `LeadAcquisitions` (agency) joined to `Lead.Source.DisplayText` via `LeadAcquisition.LeadId`. Group by source: total count within `AcquiredAt` range + count where `PipelineStage.IsWon`. Compute `WinRate = won / total * 100`.
4. **Win rate by member** — same but group by `LeadAcquisition.OwnerId` → user's full name.
5. **Campaign conversions** — `Campaigns` (agency, `!IsDeleted`). For each: total `CampaignLeads` count + count where the associated `LeadAcquisition.PipelineStage.IsWon`. `ConversionRate = won / total * 100` (0 if no leads).
6. **Marketplace ROI** — `LeadCreditTransactions` (agency, within range): `TotalCreditsSpent` = sum of abs(Credits) where Credits < 0. `LeadsAcquired` = `LeadAcquisitions` count within `AcquiredAt` range. `LeadsWon` = acquisitions where `PipelineStage.IsWon` and `AcquiredAt` within range. `CostPerWin` = TotalCreditsSpent / LeadsWon (null if 0 won). Trend: group credits (debits) and wins by resolution date.

### 2.5 DTOs

Location: `EliteLeads.Application/DTOs/InsightsDto.cs`

```csharp
// Agency Performance
public class AgencyPerformanceDto
{
    public List<MemberPerformanceDetailDto> Members { get; set; } = [];
    public List<TrendPointDto> CreditTrend { get; set; } = [];
    public List<MemberCreditDto> CreditsByMember { get; set; } = [];
    public List<IntakeTrendPointDto> IntakeTrend { get; set; } = [];
}

public class MemberPerformanceDetailDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int AcquiredLeads { get; set; }
    public int WonLeads { get; set; }
    public int ActiveCampaigns { get; set; }
    public int TasksCompleted { get; set; }
}

public class TrendPointDto
{
    public DateTime Date { get; set; }
    public long Value { get; set; }
}

public class MemberCreditDto
{
    public string MemberName { get; set; } = string.Empty;
    public long CreditsSpent { get; set; }
}

public class IntakeTrendPointDto
{
    public DateTime Date { get; set; }
    public int Acquired { get; set; }
    public int Imported { get; set; }
    public int Added { get; set; }
}

// Lead Velocity
public class LeadVelocityDto
{
    public List<StageFunnelDto> Funnel { get; set; } = [];
    public List<TimeInStageDto> TimeInStage { get; set; } = [];
    public List<ThroughputPointDto> Throughput { get; set; } = [];
}

public class StageFunnelDto
{
    public string StageName { get; set; } = string.Empty;
    public string? Color { get; set; }
    public int LeadCount { get; set; }
}

public class TimeInStageDto
{
    public string StageName { get; set; } = string.Empty;
    public double AverageDays { get; set; }
}

public class ThroughputPointDto
{
    public DateTime Date { get; set; }
    public int Entering { get; set; }
    public int Exiting { get; set; }
}

// Conversion Reports
public class ConversionReportsDto
{
    public WinLossDto WinLoss { get; set; } = new();
    public List<CampaignConversionDto> Campaigns { get; set; } = [];
    public MarketplaceRoiDto MarketplaceRoi { get; set; } = new();
}

public class WinLossDto
{
    public List<WinLossTrendPointDto> Trend { get; set; } = [];
    public List<SourceConversionDto> BySource { get; set; } = [];
    public List<MemberConversionDto> ByMember { get; set; } = [];
}

public class WinLossTrendPointDto
{
    public DateTime Date { get; set; }
    public int Won { get; set; }
    public int Lost { get; set; }
}

public class SourceConversionDto
{
    public string SourceName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Won { get; set; }
    public double WinRate { get; set; }
}

public class MemberConversionDto
{
    public string MemberName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Won { get; set; }
    public double WinRate { get; set; }
}

public class CampaignConversionDto
{
    public string CampaignName { get; set; } = string.Empty;
    public int TotalLeads { get; set; }
    public int WonLeads { get; set; }
    public double ConversionRate { get; set; }
}

public class MarketplaceRoiDto
{
    public long TotalCreditsSpent { get; set; }
    public int LeadsAcquired { get; set; }
    public int LeadsWon { get; set; }
    public double? CostPerWin { get; set; }
    public List<RoiTrendPointDto> Trend { get; set; } = [];
}

public class RoiTrendPointDto
{
    public DateTime Date { get; set; }
    public long CreditsSpent { get; set; }
    public int Wins { get; set; }
}
```

### 2.6 DI Registration

Add to `Program.cs` after existing service registrations:
```csharp
builder.Services.AddScoped<IInsightsService, InsightsService>();
```

---

## 3. Angular

### 3.1 Models — `core/models/insights.model.ts`

```typescript
export interface TrendPoint { date: string; value: number; }
export interface IntakeTrendPoint { date: string; acquired: number; imported: number; added: number; }
export interface MemberPerformanceDetail { userId: number; fullName: string; acquiredLeads: number; wonLeads: number; activeCampaigns: number; tasksCompleted: number; }
export interface MemberCredit { memberName: string; creditsSpent: number; }

export interface AgencyPerformance {
  members: MemberPerformanceDetail[];
  creditTrend: TrendPoint[];
  creditsByMember: MemberCredit[];
  intakeTrend: IntakeTrendPoint[];
}

export interface StageFunnel { stageName: string; color: string | null; leadCount: number; }
export interface TimeInStage { stageName: string; averageDays: number; }
export interface ThroughputPoint { date: string; entering: number; exiting: number; }

export interface LeadVelocity {
  funnel: StageFunnel[];
  timeInStage: TimeInStage[];
  throughput: ThroughputPoint[];
}

export interface WinLossTrendPoint { date: string; won: number; lost: number; }
export interface SourceConversion { sourceName: string; total: number; won: number; winRate: number; }
export interface MemberConversion { memberName: string; total: number; won: number; winRate: number; }
export interface CampaignConversion { campaignName: string; totalLeads: number; wonLeads: number; conversionRate: number; }
export interface RoiTrendPoint { date: string; creditsSpent: number; wins: number; }

export interface MarketplaceRoi {
  totalCreditsSpent: number;
  leadsAcquired: number;
  leadsWon: number;
  costPerWin: number | null;
  trend: RoiTrendPoint[];
}

export interface WinLoss {
  trend: WinLossTrendPoint[];
  bySource: SourceConversion[];
  byMember: MemberConversion[];
}

export interface ConversionReports {
  winLoss: WinLoss;
  campaigns: CampaignConversion[];
  marketplaceRoi: MarketplaceRoi;
}

export type DatePreset = 'week' | 'month' | 'quarter' | 'year' | 'custom';
```

### 3.2 Service — `core/services/insights.service.ts`

```typescript
getAgencyPerformance(from: string, to: string): Observable<ApiResponse<AgencyPerformance>>
getLeadVelocity(from: string, to: string): Observable<ApiResponse<LeadVelocity>>
getConversionReports(from: string, to: string): Observable<ApiResponse<ConversionReports>>
```

All call `GET /api/insights/<endpoint>?from=<from>&to=<to>`.

### 3.3 Components

Each component follows the same structure:

**Date range toolbar (inline in each component):**
- Four preset pills: This Week / This Month / This Quarter / This Year — clicking one sets `from`/`to` as ISO strings and triggers load
- "Custom" toggle shows two `p-datepicker` fields + "Apply" button inline
- Active preset pill is styled with primary colour
- On init: default to "This Month"

**`features/insights/components/agency-performance/`**

Layout (top to bottom):
1. Date range toolbar
2. KPI row: 4 stat cards — Total Members, Total Acquired, Total Won, Total Credits Spent (summed from data)
3. Stacked bar chart — Intake Trend: x = dates, datasets = Acquired (blue `#89b4fa`), Imported (orange `#fab387`), Added (green `#a6e3a1`)
4. Two-column row:
   - Left: Line chart — Credit Spend Trend (x = dates, y = credits)
   - Right: Doughnut chart — Credits by Member
5. `p-table` — Member Leaderboard: columns Name, Acquired, Won, Active Campaigns, Tasks Completed; sortable; no pagination (max ~20 rows)

Skeleton loading: `p-skeleton` placeholders for charts (fixed-height divs) and table rows while loading.

**`features/insights/components/lead-velocity/`**

Layout (top to bottom):
1. Date range toolbar
2. Horizontal bar chart — Stage Funnel: y-axis = stage names, bar colour from `stage.color` (fallback `#89b4fa`), bars show lead count
3. Two-column row:
   - Left: Bar chart — Avg Days in Stage (vertical bars per stage)
   - Right: Line chart — Throughput: two datasets Entering (blue) and Exiting (red `#f38ba8`)

**`features/insights/components/conversion-reports/`**

Layout (top to bottom):
1. Date range toolbar
2. Line chart — Win/Loss Trend: datasets Won (green `#a6e3a1`) and Lost (red `#f38ba8`)
3. Two-column row:
   - Left: Bar chart — Win Rate by Source (%)
   - Right: Bar chart — Win Rate by Member (%)
4. `p-table` — Campaign Conversions: columns Name, Total Leads, Won Leads, Rate %; no pagination
5. KPI row: 4 stat cards — Credits Spent, Leads Acquired, Leads Won, Cost Per Win (null shows "—")

### 3.4 Routing

Update `features/insights/insights.routes.ts`:

```typescript
{ path: 'dashboard', loadComponent: ... }  // unchanged
{ path: 'agency-performance', loadComponent: () => import('./components/agency-performance/agency-performance.component').then(m => m.AgencyPerformanceComponent) }
{ path: 'lead-velocity', loadComponent: () => import('./components/lead-velocity/lead-velocity.component').then(m => m.LeadVelocityComponent) }
{ path: 'conversion-reports', loadComponent: () => import('./components/conversion-reports/conversion-reports.component').then(m => m.ConversionReportsComponent) }
```

---

## 4. Error Handling

- Missing/invalid `from`/`to` → 400 with `"Invalid date range"` message
- Empty data (no leads, no transactions) → service returns valid DTO with empty arrays and zero KPIs; frontend shows "No data for this period" empty state panel under each chart section
- HTTP errors → global Angular error interceptor (already in place)

---

## 5. Out of Scope

- Real-time / auto-refresh
- CSV/PDF export of report data
- Drill-down from chart → lead list
- SuperAdmin cross-agency analytics
- Insights screens for non-Admin roles
