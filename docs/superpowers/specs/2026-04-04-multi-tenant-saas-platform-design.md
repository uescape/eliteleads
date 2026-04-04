# Multi-Tenant SaaS Platform Design — EliteLeads

**Date:** 2026-04-04
**Status:** Approved
**Scope:** Full-stack — `EliteLeads.Core`, `EliteLeads.Application`, `EliteLeads.API`, `frontend/eliteleads-ui`

---

## Goal

Transform EliteLeads from a single-tenant app into a multi-tenant SaaS platform with subscription-based feature gating, agency team management, a public lead marketplace with credit incentives, a complete lead workflow (tasks, pipeline, campaigns, activity log), configurable data masking, and a Super Admin for cross-platform oversight.

---

## Subscription Tiers

Three tiers. All limits and feature flags are stored in the `SubscriptionPlans` table — fully configurable by Super Admin without code changes.

| Feature | Free | Pro | Team |
|---------|------|-----|------|
| Max leads (acquired) | 50 (lifetime) | 500 (monthly) | Unlimited |
| Max users | 1 | 1 | Configurable |
| Pipeline & tasks | ✗ | ✓ | ✓ |
| Activity log | ✗ | ✓ | ✓ |
| Data export | ✗ | ✓ | ✓ |
| Campaigns | ✗ | ✗ | ✓ |
| RBAC / team management | ✗ | ✗ | ✓ |
| Custom pipeline stages | ✗ | ✗ | ✓ |
| Data masking bypass | ✗ | ✗ | Configurable by Super Admin |
| Marketplace access | Read-only | ✓ | ✓ |

Defaults are seeded but all values are editable via Super Admin.

---

## User & Agency Model

### Registration
Single registration path for all users. Subscription plan determines capabilities. No separate agency registration flow.

### Plan Resolution (per request)
```
if User.AgencyId != null → use Agency.SubscriptionPlan
else                      → use User.SubscriptionPlan
```

### User States

| Type | AgencyId | SubscriptionPlanId | Gets |
|------|----------|--------------------|------|
| Free solo | null | Free | Limited leads, read-only marketplace |
| Pro solo | null | Pro | Higher quota, export, pipeline, tasks |
| Agency member | set | null (inherited) | Full Team features via agency plan |
| Agency admin | set | null (inherited) | Full Team + agency management |
| Super Admin | null | null (bypassed) | Everything, no restrictions |

### Lead Migration
When a solo user (Free or Pro) creates or joins an agency, their existing leads migrate into the agency pool. `Lead.AgencyId` is updated to the agency's ID. `Lead.IsPublic` is preserved.

---

## Entity Design

### New Entities

#### `Agencies`
```
AgencyId          bigint PK identity
AgencyName        nvarchar(200) not null
OwnerUserId       bigint FK → AspNetUsers
SubscriptionPlanId bigint FK → SubscriptionPlans
SubscriptionStatus nvarchar(50)   -- Active / Expired / Trial
SubscriptionStart  datetime
SubscriptionEnd    datetime
MaxUsers          int
IsActive          bit default 1
CreatedAt         datetime
UpdatedAt         datetime
```

#### `SubscriptionPlans`
```
PlanId              bigint PK identity
PlanName            nvarchar(50)   -- Free / Pro / Team
PriceMonthly        decimal(10,2)
MaxLeads            int            -- -1 = unlimited
MaxUsers            int            -- -1 = unlimited
QuotaResetType      nvarchar(20)   -- Lifetime / Monthly
CanUsePipeline      bit
CanUseActivityLog   bit
CanExportData       bit
CanManageCampaigns  bit
CanUseRbac          bit
CanBypassMasking    bit
CanAccessMarketplace bit
IsActive            bit
UpdatedBy           bigint FK → AspNetUsers
UpdatedAt           datetime
```

#### `AcquiredLeads`
```
AcquiredLeadId    bigint PK identity
LeadId            bigint FK → Leads
AcquiredByUserId  bigint FK → AspNetUsers
AgencyId          bigint nullable FK → Agencies
CampaignId        bigint nullable FK → Campaigns
PipelineStageId   bigint nullable FK → PipelineStages
AcquiredAt        datetime
IsDeleted         bit default 0
```
All workflow (tasks, activity, pipeline stage) hangs off `AcquiredLeads`, not `Leads`. The source `Leads` table stays clean for search performance.

#### `PipelineStages`
```
StageId       bigint PK identity
AgencyId      bigint nullable FK → Agencies   -- null = system default
StageName     nvarchar(100)
DisplayOrder  int
Color         nvarchar(20)   -- hex color
IsWon         bit default 0
IsLost        bit default 0
IsDeleted     bit default 0
```
Seeded defaults: New → Contacted → Qualified → Proposal → Negotiation → Won / Lost. Agency (Team plan) can create custom stages.

#### `Tasks`
```
TaskId            bigint PK identity
AcquiredLeadId    bigint FK → AcquiredLeads
AgencyId          bigint nullable FK → Agencies
CampaignId        bigint nullable FK → Campaigns
AssignedToUserId  bigint FK → AspNetUsers
Title             nvarchar(300)
Description       nvarchar(max) nullable
DueDate           datetime nullable
Priority          nvarchar(20)   -- Low / Medium / High / Critical
Status            nvarchar(20)   -- Pending / InProgress / Done
CompletedAt       datetime nullable
CreatedBy         bigint FK → AspNetUsers
CreatedAt         datetime
UpdatedAt         datetime
IsDeleted         bit default 0
```

#### `LeadActivities`
```
ActivityId        bigint PK identity
AcquiredLeadId    bigint FK → AcquiredLeads
UserId            bigint FK → AspNetUsers
ActivityType      nvarchar(50)
  -- StatusChanged / NoteAdded / TaskCreated / TaskCompleted
  -- StageChanged / Called / Emailed / CampaignAssigned / Acquired
OldValue          nvarchar(500) nullable
NewValue          nvarchar(500) nullable
Notes             nvarchar(max) nullable
CreatedAt         datetime
```
Immutable — no updates or deletes.

#### `Campaigns`
```
CampaignId    bigint PK identity
AgencyId      bigint FK → Agencies
Name          nvarchar(200)
Description   nvarchar(max) nullable
StartDate     datetime nullable
EndDate       datetime nullable
Status        nvarchar(20)   -- Draft / Active / Paused / Completed
CreatedBy     bigint FK → AspNetUsers
CreatedAt     datetime
UpdatedAt     datetime
IsDeleted     bit default 0
```

#### `CampaignLeads`
```
CampaignId      bigint FK → Campaigns
AcquiredLeadId  bigint FK → AcquiredLeads
AddedAt         datetime
AddedBy         bigint FK → AspNetUsers
PK (CampaignId, AcquiredLeadId)
```

#### `LeadCreditTransactions`
```
TransactionId   bigint PK identity
AgencyId        bigint nullable FK → Agencies
UserId          bigint nullable FK → AspNetUsers
Type            nvarchar(20)   -- Earned / Spent / Adjusted
Credits         bigint         -- positive = earn, negative = spend
Reason          nvarchar(50)
  -- PublishedLead / AcquiredLead / AdminAdjustment / QuotaBoost
RelatedLeadId   bigint nullable FK → Leads
CreatedBy       bigint nullable FK → AspNetUsers
CreatedAt       datetime
```
Credit balance = `SUM(Credits)` per AgencyId/UserId — no mutable balance field.

#### `MarketplaceConfig`
```
ConfigId                  bigint PK identity
CreditsEarnedPerPublish   int default 3
QuotaBoostPerPublish      int default 2
CostToAcquireLead         int default 5
MinContributionRatio      decimal(5,2) default 0.0
IsMarketplaceEnabled      bit default 1
UpdatedBy                 bigint FK → AspNetUsers
UpdatedAt                 datetime
```

#### `FieldMaskingConfig`
```
ConfigId        bigint PK identity
EntityName      nvarchar(100)   -- e.g. "Lead"
FieldName       nvarchar(100)   -- e.g. "Email"
MaskingFormat   nvarchar(20)    -- Partial / Full / Custom
MaskPattern     nvarchar(200) nullable  -- e.g. "***@***.com"
AppliesToPlans  nvarchar(200)   -- comma-separated PlanNames e.g. "Free,Pro"
IsActive        bit default 1
UpdatedBy       bigint FK → AspNetUsers
UpdatedAt       datetime
```

### Modified Existing Entities

#### `ApplicationUser` — add columns
```
AgencyId              bigint nullable FK → Agencies
SubscriptionPlanId    bigint nullable FK → SubscriptionPlans
SubscriptionStatus    nvarchar(50) nullable
SubscriptionStart     datetime nullable
SubscriptionEnd       datetime nullable
LeadQuotaUsed         int default 0
```

#### `Lead` — add columns
```
AgencyId    bigint nullable FK → Agencies
```
`IsPublic` and `OwnerId` already exist.

**Ownership rules:**
- `IsPublic = true` → public pool, searchable by all
- `IsPublic = false, AgencyId set` → agency private pool
- `IsPublic = false, AgencyId null` → private to OwnerId only

---

## Service Architecture

### `PlanResolverService`
Resolves the active `SubscriptionPlan` for any user. Called once per request, result cached on the request context.

### `PlanEnforcementService`
Single entry point for all feature/quota checks:
- `CheckLeadQuota(userId)` → throws `QuotaExceededException` with upgrade prompt payload
- `CheckFeature(userId, feature)` → throws `FeatureNotAvailableException`
- `IncrementQuota(userId)`
- `ResetMonthlyQuotas()` — called by monthly cron

### `DataMaskingService`
Applied at the DTO mapping layer (not DB layer):
- Loads `FieldMaskingConfig` rows (cached 5 min)
- Resolves user's plan
- For each field in DTO: if plan is in `AppliesToPlans` → apply mask pattern

### `MarketplaceService`
- `PublishLead(leadId, userId)` → sets `Lead.IsPublic = true`, creates credit transaction (Earned), applies quota boost
- `AcquireLead(leadId, userId)` → creates `AcquiredLead` row, creates credit transaction (Spent), increments `LeadQuotaUsed`
- `GetCreditBalance(agencyId/userId)` → `SUM(Credits)` query

### `LeadWorkflowService`
- Task CRUD (create, update, complete, delete)
- Pipeline stage transitions → writes `LeadActivity` on every transition
- Activity log append (immutable)
- Validates plan feature access before any write

### `CampaignService`
- Campaign CRUD
- Assign/remove leads to campaign
- Campaign progress stats (leads → contacted → converted)

---

## Lead Search vs Acquisition Flow

```
User searches leads
  → Queries Leads table (IsPublic=true OR AgencyId matches OR OwnerId matches)
  → Masked fields applied by DataMaskingService based on plan
  → User sees lead card with some fields hidden

User clicks "Acquire Lead"
  → PlanEnforcementService.CheckLeadQuota()
  → MarketplaceService.AcquireLead()
    → INSERT AcquiredLeads row
    → Deduct credits (if from public pool)
    → Increment LeadQuotaUsed
    → Write LeadActivity (type: Acquired)
  → Full unmasked data now visible (if plan allows)
  → Lead enters user's/agency's workflow
```

---

## Data Masking Flow

```
API controller returns LeadResponseDto
  → DataMaskingService.ApplyMasks(dto, resolvedPlan)
    → Load FieldMaskingConfig (cached)
    → For each active config row:
        if resolvedPlan.PlanName in AppliesToPlans:
          Apply MaskPattern to dto[FieldName]
  → Masked DTO returned to client
```

Masking never touches the database — only the response DTO. Super Admin and users whose plan is NOT in `AppliesToPlans` always see raw data.

---

## Credit & Incentive Flow

```
Agency publishes lead to public pool
  → Lead.IsPublic = true
  → INSERT LeadCreditTransactions (Type=Earned, Credits=+CreditsEarnedPerPublish)
  → Agency.LeadQuotaUsed -= QuotaBoostPerPublish (quota freed up)
  → INSERT LeadActivity (type: PublishedToPool)

Another agency/user acquires that lead
  → INSERT LeadCreditTransactions (Type=Spent, Credits=-CostToAcquireLead)
  → Quota check → INSERT AcquiredLeads
```

All exchange rates come from `MarketplaceConfig` — editable by Super Admin.

---

## Agency Dashboard

Available on Team plan only. Role-filtered (Agency Admin sees all, Managers see team, Reps see own).

**Metrics:**
- Agency credit balance + recent transactions
- Lead pool size (private / public contributed)
- Quota usage (acquired this month / max)
- Pipeline funnel by stage (counts + %)
- Campaign progress cards (active campaigns)
- Member performance table: leads acquired, tasks completed, won/lost, overdue tasks

**Drill-down per member:**
- Pipeline stage distribution
- Open / overdue tasks
- Activity volume (this week / month)
- Won/lost ratio

---

## Super Admin

Operates outside tenant model. Identified by `SuperAdmin` role — bypasses all plan and masking enforcement.

**Capabilities:**
- Platform overview: agencies, users, MAU, public pool size
- Per-agency: subscription status, quota, credit balance, member list, lead stats
- Manual adjustments: quota override, credit adjustment (`AdminAdjustment` transaction), plan change
- `FieldMaskingConfig` management: add/edit/delete masking rules per field
- `SubscriptionPlans` management: edit all limits and feature flags
- `MarketplaceConfig` management: edit exchange rates, enable/disable marketplace

---

## Implementation Order (5 Sub-Projects)

### Sub-project 1: Foundation
Schema migrations, new entities, modified entities, seed data (plans, default pipeline stages, default masking config, marketplace config).

### Sub-project 2: Subscription & Quota Enforcement
`PlanResolverService`, `PlanEnforcementService`, quota middleware, monthly reset cron, upgrade prompt API response shape.

### Sub-project 3: Lead Workflow
`AcquiredLeads` flow, `LeadWorkflowService` (tasks, activity log, pipeline transitions), `CampaignService`, `MarketplaceService` (publish + acquire + credits).

### Sub-project 4: Agency Dashboard
Agency dashboard API endpoints, Angular agency dashboard component, campaign progress view, member performance table.

### Sub-project 5: Super Admin
Super Admin dashboard API, Angular super admin screens (platform overview, per-agency drill-down, masking config UI, plan config UI, marketplace config UI).

---

## Out of Scope

- Payment processing (Stripe integration — planned for later)
- Email/SMS reminder notifications for tasks
- Mobile app
- Lead scoring / AI ranking
- Per-user menu overrides (role-only, already decided)
