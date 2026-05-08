# Lead Data Enrichment — Design Spec

**Date:** 2026-05-08
**Scope:** Enrich `Lead` and `LeadAcquisition` entities with comprehensive B2B contact, qualification, and deal fields. Add a flexible tagging system. Propagate changes across all layers: domain → infrastructure → application → API → Angular.

---

## Background

The current `Lead` entity stores only 7 contact fields (`FirstName`, `LastName`, `Email`, `Phone`, `Title`, `CompanyId`, `Notes`) plus workflow metadata. This is significantly thinner than industry-standard B2B CRMs (HubSpot, Salesforce, Pipedrive) and causes three practical problems:

1. **Incomplete imports** — CSV/Excel imports can supply company name, industry, LinkedIn, address, etc. but there is nowhere to store them on the lead.
2. **No qualification data** — no rating, score, or budget means sales reps have no structured way to prioritise.
3. **No deal tracking** — `LeadAcquisition` (the working-a-lead entity) has no estimated value, close date, probability, or outcome fields.

**Approach chosen:** Add all new fields directly as nullable columns (Option A — wide table). This matches how every major B2B CRM works, keeps all fields queryable/filterable, and requires no extra joins.

---

## Section 1 — Lead entity additions

### 1.1 Contact: additional channels

| Column | SQL type | Max length | Notes |
|--------|----------|-----------|-------|
| `MobilePhone` | nvarchar | 50 | Mobile / cell number |
| `LinkedInUrl` | nvarchar | 500 | Full profile URL |
| `TwitterHandle` | nvarchar | 100 | @ handle without @ |
| `Website` | nvarchar | 500 | Personal / portfolio site |

### 1.2 Contact: location

| Column | SQL type | Max length | Notes |
|--------|----------|-----------|-------|
| `AddressLine1` | nvarchar | 255 | Contact's own address (not Company's) |
| `City` | nvarchar | 100 | |
| `State` | nvarchar | 100 | State / Province / Region |
| `PostalCode` | nvarchar | 20 | |
| `Country` | nvarchar | 100 | |
| `Timezone` | nvarchar | 100 | IANA tz name e.g. "America/New_York" |

### 1.3 Professional

| Column | SQL type | Max length | Notes |
|--------|----------|-----------|-------|
| `Department` | nvarchar | 100 | e.g. Marketing, Engineering, Finance |
| `CompanyName` | nvarchar | 255 | Denormalised — for leads not yet matched to a Company record |
| `Industry` | nvarchar | 100 | Denormalised — quick qualification without Company join |

### 1.4 Qualification

| Column | SQL type | Constraint | Notes |
|--------|----------|-----------|-------|
| `LeadRating` | nvarchar(10) | CHECK IN ('Cold','Warm','Hot') | Manual rating |
| `LeadScore` | int | 0–100 | Manually set or future auto-compute |
| `Budget` | decimal(18,2) | nullable | Estimated available budget |
| `Currency` | nvarchar(10) | default 'USD' | ISO 4217 code |

### 1.5 Contact preferences

| Column | SQL type | Default | Notes |
|--------|----------|---------|-------|
| `DoNotCall` | bit | 0 | Opt-out: never call |
| `DoNotEmail` | bit | 0 | Opt-out: never email |

### 1.6 Attribution

| Column | SQL type | Max length | Notes |
|--------|----------|-----------|-------|
| `UTMSource` | nvarchar | 100 | e.g. google |
| `UTMMedium` | nvarchar | 100 | e.g. cpc, email |
| `UTMCampaign` | nvarchar | 100 | Campaign name slug |
| `ReferredBy` | nvarchar | 200 | Referral person / source name |
| `LastContactedAt` | datetime2 | nullable | Global last contact date — useful for marketplace freshness; distinct from `LeadAcquisition.LastContactedAt` which is agency-scoped |

**Total new columns on `Leads` table: 20.** All nullable unless noted. No existing columns changed.

**New indexes:**
- `IX_Leads_LeadRating` on `(AgencyId, LeadRating)`
- `IX_Leads_Country` on `(AgencyId, Country)`
- `IX_Leads_Industry` on `(AgencyId, Industry)`

---

## Section 2 — LeadAcquisition entity additions

### 2.1 Deal / Opportunity

| Column | SQL type | Notes |
|--------|----------|-------|
| `EstimatedValue` | decimal(18,2) | Expected deal size |
| `Currency` | nvarchar(10) | Default USD |
| `ExpectedCloseDate` | datetime2 | Projected close date |
| `Probability` | int (0–100) | Win probability percentage |

### 2.2 Outcome

| Column | SQL type | Notes |
|--------|----------|-------|
| `WonAt` | datetime2 | Set automatically when stage marked Won |
| `LostAt` | datetime2 | Set automatically when stage marked Lost |
| `LostReason` | nvarchar(500) | Free-text reason for loss |

### 2.3 Follow-up tracking

| Column | SQL type | Notes |
|--------|----------|-------|
| `LastContactedAt` | datetime2 | Last outreach (call, email, meeting) |
| `NextFollowUpAt` | datetime2 | Scheduled next touch point |

**Total new columns on `LeadAcquisition` table: 9.** All nullable.

**New indexes:**
- `IX_LeadAcquisition_ExpectedCloseDate` on `(AgencyId, ExpectedCloseDate)`
- `IX_LeadAcquisition_NextFollowUpAt` on `(AgencyId, NextFollowUpAt)`

---

## Section 3 — Tags

Tags are scoped per agency and attached to `LeadAcquisition` (not raw `Lead`) because different agencies working the same lead have different labels.

### 3.1 New table: `LeadTags`

| Column | Type | Notes |
|--------|------|-------|
| `TagId` | bigint PK identity | |
| `AgencyId` | bigint FK → Agencies | Scoped per agency |
| `Name` | nvarchar(50) NOT NULL | Unique per agency |
| `Color` | nvarchar(20) | Hex color e.g. `#3b82f6` |
| `CreatedBy` | bigint FK → Users | |
| `CreatedAt` | datetime2 | Default getdate() |

Unique constraint on `(AgencyId, Name)`.

### 3.2 New table: `LeadAcquisitionTags` (junction)

| Column | Type |
|--------|------|
| `AcquisitionId` | bigint FK → LeadAcquisition |
| `TagId` | bigint FK → LeadTags |

Composite PK on `(AcquisitionId, TagId)`.

---

## Section 4 — Application layer changes

### 4.1 DTOs

**`LeadResponseDto`** — add all 20 new Lead fields.

**`CreateLeadDto`** — add all 20 new fields with appropriate `[MaxLength]` annotations. `DoNotCall` and `DoNotEmail` default to `false`.

**`UpdateLeadDto`** — add all 20 new fields as nullable.

**`LeadSearchDto`** — add filter fields:
- `LeadRating` (string)
- `Country` (string)
- `Industry` (string)
- `MinScore` / `MaxScore` (int)
- `DoNotCall` (bool?)
- `DoNotEmail` (bool?)

**`AcquiredLeadResponseDto`** — add all 9 new LeadAcquisition fields.

**`UpdateAcquiredLeadDto`** (new or extend existing) — add `EstimatedValue`, `Currency`, `ExpectedCloseDate`, `Probability`, `LostReason`, `LastContactedAt`, `NextFollowUpAt`.

**Tag DTOs:**
- `LeadTagDto` — `TagId`, `AgencyId`, `Name`, `Color`
- `CreateLeadTagDto` — `Name`, `Color`
- `AssignTagsDto` — `TagIds: long[]`

### 4.2 Services

**`LeadService`:**
- `CreateAsync` / `UpdateAsync` — map new fields
- `SearchAsync` — apply new filter fields to query
- Export — include new columns in CSV/Excel export template

**`LeadWorkflowService`:**
- `MoveStageAsync` — auto-set `WonAt` when moved to Won stage, `LostAt` when moved to Lost stage
- `UpdateAcquiredLeadAsync` (new or extend) — persist deal fields

**New `LeadTagService`:**
- `GetTagsAsync(agencyId)` — list all agency tags
- `CreateTagAsync(agencyId, dto)` — create tag
- `DeleteTagAsync(agencyId, tagId)` — delete (and remove all assignments)
- `AssignTagsAsync(acquisitionId, tagIds)` — set tags on a LeadAcquisition

### 4.3 Import

Update `LeadImportDto` and Excel import template to include all new Lead fields. New template columns (in addition to existing):

`MobilePhone | Department | CompanyName | Industry | City | State | PostalCode | Country | LinkedInUrl | LeadRating | LeadScore | Budget | DoNotCall | DoNotEmail | UTMSource | UTMMedium | UTMCampaign | ReferredBy`

---

## Section 5 — API endpoints

All existing `LeadsController` endpoints pick up new fields automatically via DTO changes.

**New tag endpoints** under `LeadsController` or a dedicated `LeadTagsController`:

```
GET    /api/lead-tags               — list agency tags
POST   /api/lead-tags               — create tag
DELETE /api/lead-tags/{id}          — delete tag
POST   /api/acquired-leads/{id}/tags — assign tags to acquired lead
GET    /api/acquired-leads/{id}/tags — get tags on acquired lead
```

---

## Section 6 — Angular changes

### 6.1 Lead Detail form (features/lead-center/components/lead-detail)

Reorganise the Overview tab into four collapsible sections using `p-panel` or `p-fieldset`:

1. **Contact Info** — existing fields (name, email, phone) + new (mobile, LinkedIn, Twitter, website)
2. **Location** — address, city, state, postal, country, timezone
3. **Company & Professional** — company name, industry, department, rating, score
4. **Qualification & Attribution** — budget, currency, do-not-contact flags, UTM fields, referred by

### 6.2 Lead List filters (features/leads/components/lead-filters)

Add to Advanced Filters dialog:
- Lead Rating (multiselect: Cold / Warm / Hot)
- Country (text input)
- Industry (text input or select)
- Score range (two number inputs: Min / Max)

### 6.3 Lead List table

Add optional columns to the table (visible via column chooser if one exists, otherwise add to default view):
- `LeadRating` as a colored badge
- `LeadScore` as a numeric badge

### 6.4 Create Lead dialog

Add fields to the New Lead dialog:
- `MobilePhone`, `Department`, `CompanyName`, `Industry`, `City`, `Country`, `LinkedInUrl`, `LeadRating`

### 6.5 Angular models

Extend `LeadResponseDto` TypeScript interface in `core/models/lead.model.ts` (or equivalent) with all new fields.

### 6.6 Lead Acquisition (Pipeline / Lead Detail acquired tab)

Add **Deal Info** section to the lead detail when viewing an acquired lead:
- Estimated Value + Currency
- Expected Close Date
- Probability (slider or number input)
- Next Follow-up Date
- Lost Reason (shown only when stage is Lost)

Add **Tags** chip row — inline tag assignment with `p-autoComplete` or `p-multiSelect` from agency tag list.

---

## Section 7 — Migration strategy

Single EF Core migration: `AddLeadDataEnrichment`

Steps:
1. Add 20 columns to `Leads`
2. Add 9 columns to `LeadAcquisition`
3. Create `LeadTags` table
4. Create `LeadAcquisitionTags` junction table
5. Add indexes

All new columns are nullable (or have safe defaults for `DoNotCall`/`DoNotEmail`/`Currency`) so the migration is fully backwards-compatible with existing data.

---

## Out of scope

- Auto-scoring logic (LeadScore is manually set; auto-compute is a future feature)
- Email/phone deduplication on new fields (existing deduplication by `(AgencyId, Email)` and `(AgencyId, Phone)` is sufficient)
- Company-level address sync (Company entity already has full address; Lead address is the contact's own address)
