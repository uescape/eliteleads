# Phase D — Marketplace Browsing Design

**Date:** 2026-04-12  
**Status:** Approved  
**Scope:** Two Angular screens under `/inventory`: Live Listings (marketplace browse + acquire) and Inventory Logs (unified lead intake history). Interactive Map remains ComingSoon.

---

## 1. Context

The backend marketplace engine already exists:
- `MarketplaceController` — `POST /publish`, `POST /acquire`, `GET /credits`
- `MarketplaceService` — full publish/acquire/credit business logic
- `Lead.IsPublic` flag marks leads in the public pool
- `LeadAcquisition` — snapshot entity created on acquire
- `ImportLog` — records CSV import batches
- `DataMaskingService` — masks email/phone for non-owners

Two backend endpoints are missing and must be added:
1. `GET /api/marketplace/listings` — paginated browseable pool
2. `GET /api/inventory/logs` — unified intake log

---

## 2. Backend

### 2.1 `GET /api/marketplace/listings`

Added to `MarketplaceController`. Returns paginated, masked public lead pool for the calling user's agency.

**Query parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `search` | string | Free-text match against masked name, title, or company |
| `page` | int | 1-based page number (default: 1) |
| `pageSize` | int | Records per page (default: 20, max: 50) |
| `filters` | string (JSON) | Advanced filter object (see below) |

**Filter JSON schema:**
```json
{
  "firstName": "string | null",
  "lastName": "string | null",
  "title": "string | null",
  "company": "string | null",
  "publishedFrom": "ISO date string | null",
  "publishedTo": "ISO date string | null"
}
```

All filter fields are optional and nullable. String fields use `LIKE '%value%'` matching. Date fields filter on `Lead.UpdatedAt` (when `IsPublic` was set).

**Response DTO (`MarketplaceListingDto`):**
```json
{
  "leadId": 123,
  "maskedName": "J. Smith",
  "title": "VP Sales",
  "companyName": "TechCorp",
  "publishedAt": "2026-04-10T14:32:00Z",
  "costInCredits": 5,
  "isAcquired": false
}
```

`maskedName` = first character of `FirstName` + ". " + `LastName`.  
`isAcquired` = true if a `LeadAcquisition` record exists for `LeadId` owned by the caller's agency.  
`costInCredits` = `MarketplaceConfig.CostToAcquireLead` (singleton, included from config).

**Paged response wrapper:**
```json
{
  "success": true,
  "data": {
    "items": [ ...MarketplaceListingDto ],
    "totalCount": 87,
    "page": 1,
    "pageSize": 20
  }
}
```

**Authorization:** `[Authorize]` — any authenticated non-SuperAdmin user. Plan enforcement: `PlanFeature.Marketplace`.

### 2.2 `GET /api/inventory/logs`

New `InventoryController` at `/api/inventory`. Returns a unified intake timeline for the calling user's agency, aggregating three sources.

**Query parameters:**

| Param | Type | Description |
|-------|------|-------------|
| `type` | string | Filter: `acquired` / `imported` / `added` (omit for all) |
| `search` | string | Free-text match against lead name or filename |
| `page` | int | 1-based (default: 1) |
| `pageSize` | int | Default: 20, max: 50 |

**Sources and mapping:**

| Source | Entity | Type label | Key fields |
|--------|--------|------------|------------|
| Marketplace | `LeadAcquisition` where `AcquiredAt IS NOT NULL` | `Acquired` | MaskedName, Title, CompanyName (via Company), AcquiredAt, OwnerId, AgencyId, credit cost |
| CSV import | `ImportLog` | `Imported` | FileName, TotalRecords, SuccessfulRecords, FailedRecords, ImportTime, UserId |
| Manual add | `Lead` where `AgencyId = callerAgencyId` AND (`IsPublic IS NULL OR IsPublic = false`) AND no `LeadAcquisition` exists for that `LeadId` scoped to the same agency | `Added` | MaskedName, Title, CompanyName, CreatedAt, CreatedBy |

**Response DTO (`InventoryLogEntryDto`):**
```json
{
  "entryId": "acq-456",
  "type": "Acquired | Imported | Added",
  "leadName": "J. Smith",
  "title": "VP Sales",
  "companyName": "TechCorp",
  "fileName": null,
  "totalRecords": null,
  "successfulRecords": null,
  "failedRecords": null,
  "performedByName": "Mike (Sales Rep)",
  "occurredAt": "2026-04-10T09:15:00Z",
  "creditsSpent": 5
}
```

Fields not applicable to a given type are `null`. `entryId` is a prefixed string to avoid collisions across sources (`acq-`, `imp-`, `add-`).

`performedByName` = `UserName` of the owner/importer. For Acquired entries, `creditsSpent` = `MarketplaceConfig.CostToAcquireLead`; null otherwise.

**Paged response wrapper:** same structure as listings.

**Authorization:** `[Authorize]` — Admin only (same as other Inventory/Data routes).

### 2.3 New DTO file additions

Add to `EliteLeads.Application/DTOs/MarketplaceDto.cs`:
- `MarketplaceListingDto`
- `MarketplaceListingsPagedDto`
- `MarketplaceListingsQueryDto` (parsed filter object)

New file `EliteLeads.Application/DTOs/InventoryDto.cs`:
- `InventoryLogEntryDto`
- `InventoryLogsPagedDto`

New service interface `IInventoryService` in `EliteLeads.Application/Interfaces/`.  
New service `InventoryService` in `EliteLeads.Application/Services/`.

---

## 3. Angular

### 3.1 Models — `core/models/marketplace.model.ts`

```typescript
export interface MarketplaceListing {
  leadId: number;
  maskedName: string;
  title: string;
  companyName: string;
  publishedAt: string;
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
```

New file `core/models/inventory.model.ts`:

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

### 3.2 Services

**`core/services/marketplace.service.ts`** (new file):
- `getListings(params: { search?, page, pageSize, filters? }): Observable<ApiResponse<MarketplaceListingsPage>>`
- `acquireLead(leadId: number): Observable<ApiResponse<any>>`
- `getCreditBalance(): Observable<ApiResponse<CreditBalance>>`

**`core/services/inventory.service.ts`** (new file):
- `getLogs(params: { type?, search?, page, pageSize }): Observable<ApiResponse<InventoryLogsPage>>`

### 3.3 Components

#### `features/inventory/components/live-listings/`

Three files: `live-listings.component.ts`, `.html`, `.scss`.

**Layout:**
- Toolbar: PrimeNG `InputText` search box (debounced 300ms) + "Advanced Filter" `Button` + credit balance `Tag`
- Active filter chips row: PrimeNG `Chip` per applied filter with remove button; "Clear all" link when any active
- Lead list: PrimeNG `DataView` or plain `*ngFor` with custom row template
- Each row: avatar circle (first letter, colour from name hash), masked name + title + company, published age (`timeAgo` pipe), "Acquire" `Button` disabled + styled when `isAcquired`
- Footer: PrimeNG `Paginator`

**Advanced Filter Dialog:**
- PrimeNG `Dialog` triggered by "Advanced Filter" button
- Fields: First Name (`InputText`), Last Name (`InputText`), Title (`InputText`), Company (`InputText`), Published From (`Calendar`), Published To (`Calendar`)
- "Apply" button → serialise non-null fields to `MarketplaceFilter` object → emit chips + trigger list reload
- "Reset" button → clears all fields and active filters

**Acquire flow:**
- Click "Acquire — N cr" → confirmation `ConfirmDialog` ("This will deduct N credits. Continue?")
- On confirm → call `marketplace.acquireLead(id)` → on success: mark row `isAcquired = true`, show success `Toast`, refresh credit balance
- On error: show error `Toast` with API message (insufficient credits, quota exceeded, etc.)

#### `features/inventory/components/inventory-logs/`

Three files: `inventory-logs.component.ts`, `.html`, `.scss`.

**Layout:**
- Toolbar: PrimeNG `InputText` search box (debounced 300ms) + type filter chips (All / Acquired / Imported / Added) as `ToggleButton` or styled buttons
- Log list: `*ngFor` rows; each row has:
  - Coloured dot indicator (blue = Acquired, orange = Imported, green = Added)
  - Type badge (`Tag` with severity mapped to type)
  - Main content: lead name + title/company OR filename + counts, per type
  - "By" line with performer name
  - Date + credit cost (right-aligned)
- Footer: PrimeNG `Paginator`

**Type colours:**
| Type | Dot | Badge severity |
|------|-----|----------------|
| Acquired | `#89b4fa` | `info` |
| Imported | `#fab387` | `warning` |
| Added | `#a6e3a1` | `success` |

### 3.4 Routing

Update `features/inventory/inventory.routes.ts`:
- `/inventory/listings` → `LiveListingsComponent`
- `/inventory/map` → `ComingSoonComponent` (unchanged)
- `/inventory/logs` → `InventoryLogsComponent`

No route guard changes needed — Inventory is already gated to `Admin` role in `app.routes.ts`.

---

## 4. Error Handling

- All HTTP errors surface via the global Angular error interceptor (already in place)
- Acquire errors (402 quota, 400 insufficient credits, 400 already acquired) shown as `Toast` with the API `message` field
- Empty listings state: "No public leads match your filters" empty state panel
- Empty logs state: "No intake activity yet" empty state panel

---

## 5. Seed Data

No seed data changes required. `MarketplaceConfig` is already seeded. Existing leads with `IsPublic = true` will appear in listings automatically.

---

## 6. Out of Scope

- Interactive Map (`/inventory/map`) — stays ComingSoon
- Publishing leads from this UI (publish is triggered from the Lead Detail screen, already built in Phase A)
- Credits purchase / top-up flow
- Bulk acquire
