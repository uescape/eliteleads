# Phase F — Data Integration (Expanded)

**Date:** 2026-04-18  
**Status:** Design Approved  
**Scope:** Complete data integration feature with 5 screens + generic API connector + rate limiting

---

## 1. Overview

Phase F replaces 4 ComingSoon screens under `/data` with fully functional data integration, plus adds a 5th capability: generic API connector with field mapping, preview, and rate-limited fetching.

| Screen | Purpose | Status |
|--------|---------|--------|
| `/data/api-config` | Manage inbound API keys, outbound credentials, API connectors | New |
| `/data/webhooks` | Configure outbound webhooks, view event log | Existing spec |
| `/data/import` | Bulk import CSV leads with column mapping | Existing spec |
| `/data/source-mapping` | Save CSV column map profiles, tag sources | Existing spec |
| `/data/api-connector` | Configure generic API endpoints, map fields, fetch & preview data | **New** |

**Access Rules:** Agency plan → Admin role only. Pro plan (individual) → the user themselves.

---

## 2. Data Model

One migration adding 5 new entities (`ApiKey`, `OutboundCredential`, `WebhookConfig`, `WebhookLog`, `SourceMapping` already planned in Phase F.1). Phase F.3 adds:
- `ApiConnector` — User-configured API endpoints
- `ApiConnectorMapping` — Field mappings (API response → Lead fields)
- `FetchLog` — Usage tracking for rate limiting
- `FetchRateLimitConfig` — Super admin rate limit configuration per agency
- Modified `SourceMapping` to support `"ApiConnectorMapping"` type

### 2.1 ApiConnector

User-configured external API endpoints. Credentials encrypted at app layer.

```csharp
public class ApiConnector
{
    public long ConnectorId { get; set; }
    public long? AgencyId { get; set; }              // null for solo pro users
    public long UserId { get; set; }
    public string Name { get; set; }                // User-assigned label (e.g., "CRM Sync", "Lead Source API")
    public string Url { get; set; }                 // Full endpoint URL
    public string Method { get; set; }              // "GET", "POST"
    public string AuthType { get; set; }            // "None", "Bearer", "ApiKey", "Basic"
    public string? CredentialJson { get; set; }     // Encrypted: e.g., { "token": "...", "username": "...", "apiKey": "..." }
    public string? HeadersJson { get; set; }        // Custom headers, e.g., { "X-Custom": "value" }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
    public ApiConnectorMapping? Mapping { get; set; }
    public ICollection<FetchLog> FetchLogs { get; set; }
}
```

Credentials are **never** returned decrypted to frontend. Only masked display string (e.g., `"••••••••abcd"`) shown.

### 2.2 ApiConnectorMapping

Maps API response fields to EliteLeads lead fields.

```csharp
public class ApiConnectorMapping
{
    public long MappingId { get; set; }
    public long ConnectorId { get; set; }           // FK to ApiConnector
    public long UserId { get; set; }
    public string MappingJson { get; set; }         // { "api.first_name": "firstName", "api.phone": "phone", ... }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public ApiConnector Connector { get; set; }
    public ApplicationUser User { get; set; }
}
```

**Mapping schema example:**
```json
{
  "api.first_name": "firstName",
  "api.last_name": "lastName",
  "api.phone_number": "phone",
  "api.email_address": "email",
  "api.company_name": "company",
  "api.notes": "notes",
  "api.source": "sourceLabel"
}
```

Target fields: `firstName`, `lastName`, `phone`, `email`, `company`, `notes`, `sourceLabel`, or `null` (skip field).

### 2.3 FetchLog

Tracks API fetch usage for rate limiting and audit.

```csharp
public class FetchLog
{
    public long LogId { get; set; }
    public long? AgencyId { get; set; }
    public long ConnectorId { get; set; }
    public long UserId { get; set; }
    public int RecordsFetched { get; set; }         // Number of rows fetched
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }       // If failed
    public DateTime FetchedAt { get; set; }

    public ApiConnector Connector { get; set; }
    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
}
```

### 2.4 FetchRateLimitConfig

Super admin configurable rate limits per agency.

```csharp
public class FetchRateLimitConfig
{
    public long ConfigId { get; set; }
    public long? AgencyId { get; set; }             // null = default for all agencies
    public int FetchesPerDay { get; set; }          // 0 = unlimited
    public int FetchesPerWeek { get; set; }
    public int FetchesPerMonth { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Agency? Agency { get; set; }
}
```

**Defaults (if no config exists for agency):**
- FetchesPerDay = 10
- FetchesPerWeek = 50
- FetchesPerMonth = 200

### 2.5 Modified SourceMapping

Add `MappingType = "ApiConnectorMapping"` support:

```csharp
public string MappingType { get; set; }    // "CsvProfile" | "ApiKeyTag" | "WebhookTag" | "ApiConnectorMapping"
public long? TargetId { get; set; }        // ConnectorId for ApiConnectorMapping type
```

---

## 3. Backend Architecture

### 3.1 DataIntegrationService

Existing services (`ApiKeyService`, `OutboundCredentialService`, `WebhookService`, `WebhookLogService`, `SourceMappingService`) are wrapped by a unified `DataIntegrationService`. Expands with API Connector methods:

**Connector Methods:**
- `GetApiConnectorsAsync(long userId)` → `List<ApiConnectorDto>` (credentials masked)
- `CreateApiConnectorAsync(long userId, UpsertApiConnectorDto dto)` → creates connector, encrypts credentials
- `UpdateApiConnectorAsync(long userId, long connectorId, UpsertApiConnectorDto dto)` → updates
- `DeleteApiConnectorAsync(long userId, long connectorId)` → soft-delete
- `TestApiConnectorAsync(long userId, UpsertApiConnectorDto dto)` → makes test HTTP call, returns sample response (first 10 rows of parsed JSON)
- `GetApiMappingAsync(long userId, long connectorId)` → `ApiConnectorMappingDto`
- `SaveApiMappingAsync(long userId, long connectorId, UpsertApiConnectorMappingDto dto)` → saves field mapping
- `FetchFromConnectorAsync(long userId, long connectorId)` → executes API call, applies mapping, returns preview data (up to 50 rows)
- `SaveFetchedDataAsync(long userId, long connectorId, List<TransformedLeadDto> previewData)` → validates rate limit, saves leads to `Leads` table, creates `FetchLog` entry, returns `FetchResultDto`

All methods resolve `agencyId` server-side via `ResolveAgencyIdAsync(userId)` (same pattern as InsightsService).

### 3.2 ApiRateLimitService

Manages rate limiting based on `FetchRateLimitConfig`.

**Methods:**
- `CanFetchAsync(long? agencyId, long connectorId)` → checks if fetch allowed (returns bool, reason message)
- `IncrementFetchCountAsync(long? agencyId, long connectorId, int recordCount)` → logs usage to `FetchLog`
- `GetRemainingQuotaAsync(long? agencyId, long connectorId)` → returns remaining fetches (daily, weekly, monthly)
- `GetFetchHistoryAsync(long? agencyId, int page, int pageSize)` → paged `FetchLogDto` list

**Rate Limit Logic:**
- Per calendar day/week/month (reset at midnight UTC, Monday 00:00, 1st of month 00:00)
- Multiple limits (day + week + month) — fetch is allowed if ALL limits have quota
- If any limit exceeded, fetch rejected with message: "You've reached your weekly limit (5 of 5 used). Resets on Monday."

### 3.3 DataIntegrationController

`EliteLeads.API/Controllers/DataIntegrationController.cs` at `/api/data-integration`.

```
# Existing endpoints (from Phase F.1-F.2)
GET    /api/data-integration/api-keys
POST   /api/data-integration/api-keys
DELETE /api/data-integration/api-keys/{id}

GET    /api/data-integration/credentials
POST   /api/data-integration/credentials
DELETE /api/data-integration/credentials/{id}

GET    /api/data-integration/webhooks
POST   /api/data-integration/webhooks
DELETE /api/data-integration/webhooks/{id}
POST   /api/data-integration/webhooks/{id}/test

GET    /api/data-integration/webhook-logs

GET    /api/data-integration/source-mappings
POST   /api/data-integration/source-mappings
DELETE /api/data-integration/source-mappings/{id}

# New API Connector endpoints
GET    /api/data-integration/api-connectors
POST   /api/data-integration/api-connectors
PUT    /api/data-integration/api-connectors/{id}
DELETE /api/data-integration/api-connectors/{id}
POST   /api/data-integration/api-connectors/test         # test without saving
GET    /api/data-integration/api-connectors/{id}/mapping
POST   /api/data-integration/api-connectors/{id}/mapping
POST   /api/data-integration/api-connectors/{id}/fetch   # fetch and preview
POST   /api/data-integration/api-connectors/{id}/save-fetch  # save preview data
GET    /api/data-integration/fetch-logs                  # paged fetch history
```

`[Authorize]` at class level. Delegates to `DataIntegrationService` and `ApiRateLimitService`.

### 3.4 ImportController

`EliteLeads.API/Controllers/ImportController.cs` at `/api/import` (existing Phase F.1 spec).

```
GET  /api/import/history
POST /api/import/upload       (IFormFile, columnMapId?)
POST /api/import/{id}/retry
```

### 3.5 DI Registration

In `Program.cs`:
```csharp
builder.Services.AddScoped<IDataIntegrationService, DataIntegrationService>();
builder.Services.AddScoped<IApiRateLimitService, ApiRateLimitService>();
builder.Services.AddScoped<IImportService, ImportService>();
```

---

## 4. Angular Frontend

### 4.1 File Structure

```
features/data/
  components/
    api-config/
      api-config.component.ts
      api-config.component.html
      api-config.component.scss
    webhook-monitor/
      webhook-monitor.component.ts
      webhook-monitor.component.html
      webhook-monitor.component.scss
    bulk-import/
      bulk-import.component.ts
      bulk-import.component.html
      bulk-import.component.scss
    source-mapping/
      source-mapping.component.ts
      source-mapping.component.html
      source-mapping.component.scss
    api-connector/
      api-connector.component.ts
      api-connector.component.html
      api-connector.component.scss

core/
  models/
    data-integration.model.ts
  services/
    data-integration.service.ts
    import.service.ts
```

### 4.2 Angular Models (`data-integration.model.ts`)

```typescript
// Existing from Phase F.1
export interface ApiKeyResponseDto { apiKeyId: number; keyName: string; keyPrefix: string; isActive: boolean; createdAt: string; lastUsedAt: string | null; }
export interface ApiKeyCreatedDto extends ApiKeyResponseDto { fullKey: string; }
export interface OutboundCredentialDto { credentialId: number; serviceName: string; maskedValue: string; isActive: boolean; createdAt: string; }
export interface UpsertCredentialDto { credentialId?: number; serviceName: string; credentialValue: string; isActive: boolean; }
export interface WebhookConfigDto { webhookId: number; url: string; eventTypes: string[]; hasSecret: boolean; isActive: boolean; createdAt: string; }
export interface UpsertWebhookDto { webhookId?: number; url: string; eventTypes: string[]; secret?: string; isActive: boolean; }
export interface WebhookLogDto { logId: number; direction: string; eventType: string; statusCode: number | null; isSuccess: boolean; createdAt: string; payload: string; }
export interface PagedResult<T> { items: T[]; totalCount: number; page: number; pageSize: number; }
export interface SourceMappingDto { mappingId: number; mappingType: string; name: string; targetId: number | null; configJson: string; createdAt: string; }
export interface UpsertSourceMappingDto { mappingId?: number; mappingType: string; name: string; targetId?: number; configJson: string; }
export interface ImportLogDto { importId: number; fileName: string; importTime: string; totalRecords: number | null; failedRecords: number | null; }
export interface ImportResultDto { totalRows: number; succeeded: number; failed: number; importId: number; }

// New for API Connector
export interface ApiConnectorDto { connectorId: number; name: string; url: string; method: string; authType: string; maskedCredential: string; isActive: boolean; createdAt: string; }
export interface UpsertApiConnectorDto { connectorId?: number; name: string; url: string; method: string; authType: string; credentialValue?: string; headersJson?: string; isActive: boolean; }
export interface ApiConnectorTestResponseDto { success: boolean; sampleData?: any; errorMessage?: string; }
export interface ApiConnectorMappingDto { mappingId: number; mappingJson: Record<string, string>; createdAt: string; }
export interface UpsertApiConnectorMappingDto { mappingJson: Record<string, string>; }
export interface FetchPreviewDto { rows: TransformedLeadDto[]; totalCount: number; }
export interface TransformedLeadDto { firstName?: string; lastName?: string; phone?: string; email?: string; company?: string; notes?: string; sourceLabel?: string; }
export interface FetchResultDto { totalRows: number; succeeded: number; failed: number; }
export interface FetchQuotaDto { dailyUsed: number; dailyLimit: number; weeklyUsed: number; weeklyLimit: number; monthlyUsed: number; monthlyLimit: number; canFetch: boolean; nextResetDay: string; }
export interface FetchLogDto { logId: number; connectorName: string; recordsFetched: number; success: boolean; errorMessage?: string; fetchedAt: string; }
```

### 4.3 Angular Services

**`DataIntegrationService`** — wraps all `/api/data-integration/*` endpoints.

**`ImportService`** — wraps `/api/import/*` endpoints.

No HTTP calls inside components.

### 4.4 ApiConfigComponent (Modified)

Three-panel layout (tabbed):

**Tab 1: Inbound API Keys**
- `p-table` with columns: Name, Prefix, Created, Last Used, Status, Actions
- Toolbar: "Generate Key" button → dialog shows full key (once only) with copy button
- Row action: Revoke (confirm)

**Tab 2: Outbound Credentials**
- `p-table` with columns: Service Name, Value (masked), Status, Actions
- Toolbar: "Add Credential" button → dialog: Service Name, Credential Value, Active toggle
- Row actions: Edit, Delete

**Tab 3: API Connectors** (New)
- `p-table` with columns: Name, URL, Method, Auth Type, Status, Actions
- Toolbar: "Add Connector" button → `ApiConnectorComponent` in dialog
- Row actions: Edit (opens ApiConnectorComponent), Delete, Test (shows sample response in toast/modal)

All panels show `p-skeleton` while loading, empty-state message when empty.

### 4.5 ApiConnectorComponent (New)

Embedded in dialog or standalone. Flow:

**Step 1: Configure**
- Text input: Connector Name
- Text input: URL
- Dropdown: Method (GET, POST)
- Dropdown: Auth Type (None, Bearer, ApiKey, Basic)
- Text input: Credential Value (password input, shown once, marked "Save securely")
- Text input: Custom Headers (JSON editor, optional)
- "Test Connection" button

**Step 2: Test Response**
- Shows sample JSON response (formatted, syntax-highlighted)
- "Proceed to Mapping" button

**Step 3: Field Mapping**
- Left column: detected JSON keys from sample response
- Right column: dropdown per key → maps to EliteLeads field (firstName, lastName, phone, email, company, notes, sourceLabel, or "Skip")
- "Save Mapping" button → saves both connector and mapping

**Success:** "Connector saved. You can now fetch data from this source."

### 4.6 BulkImportComponent (Modified)

**New Section: "Fetch from API"**
- Dropdown: select configured connector
- Button: "Preview Fetch" → calls `/api/data-integration/api-connectors/{id}/fetch`
- Shows quota: "2 of 5 fetches remaining this week"
- If quota exhausted, button disabled with message: "Weekly limit reached. Resets Monday."
- On preview, shows table of fetched data (first 50 rows)
- Button: "Save These Leads" → calls `/api/data-integration/api-connectors/{id}/save-fetch`
- Shows success: "123 leads imported"

Existing CSV upload section remains unchanged.

---

## 5. Data Flow

### 5.1 API Connector Setup
1. User navigates to `/data/api-config`, API Connectors tab
2. Clicks "Add Connector"
3. Enters URL, method, auth details, headers
4. Clicks "Test Connection"
5. Backend executes HTTP call, returns sample response
6. User maps response fields to lead fields
7. Clicks "Save Connector"
8. Backend creates `ApiConnector` + `ApiConnectorMapping`

### 5.2 Fetch & Preview
1. User navigates to `/data/import`
2. Clicks "Fetch from API"
3. Selects connector from dropdown
4. Clicks "Preview Fetch"
5. Backend checks rate limit (`ApiRateLimitService.CanFetchAsync`)
6. If allowed, executes HTTP call, applies mapping, returns preview
7. Frontend shows table of fetched data (firstName, email, etc.)
8. Shows remaining quota: "2 of 5 fetches remaining this week"

### 5.3 Save Fetched Data
1. User reviews preview
2. Clicks "Save These Leads"
3. Backend:
   - Validates rate limit again
   - Saves each lead to `Leads` table (with sourceLabel from mapping)
   - Creates `FetchLog` entry with recordsFetched = 123, success = true
   - Increments fetch count
4. Returns `FetchResultDto` (totalRows, succeeded, failed)
5. Frontend shows success toast: "123 leads imported"

### 5.4 Rate Limiting
- Super admin configures `FetchRateLimitConfig` per agency (fetches per day/week/month)
- On each fetch attempt, `ApiRateLimitService.CanFetchAsync` checks all limits
- If any limit exceeded, returns `{ canFetch: false, reason: "..." }`
- Frontend disables "Fetch" button and shows message with next reset time
- `FetchLog` entries track usage for audit

---

## 6. Error Handling

### Backend
- API call fails → return 400 with error message: `{ "success": false, "message": "Failed to connect to API endpoint: Connection timeout" }`
- Rate limit exceeded → return 429 (Too Many Requests) with message: `{ "success": false, "message": "Weekly fetch limit reached (50 of 50 used). Resets Monday." }`
- Mapping validation fails → return 400 with field-level errors

### Frontend
- Network errors → show toast: "Failed to fetch from API. Please check your endpoint and credentials."
- Rate limit → show toast with reset time
- Preview data → show table with empty state if 0 rows

---

## 7. Testing Strategy

- **Unit tests:** DataIntegrationService (mock HTTP), ApiRateLimitService (mock database)
- **Integration tests:** Full fetch flow with test API endpoint
- **E2E tests:** Configure connector → fetch → save in UI

---

## 8. Super Admin Configuration UI

**New Page: `/admin/rate-limits`**
- Table: Agency, Daily Limit, Weekly Limit, Monthly Limit, Actions
- Row actions: Edit (dialog), Reset (clears fetch history for that agency)
- Default values shown (Daily: 10, Weekly: 50, Monthly: 200)
- Save button → updates `FetchRateLimitConfig`

---

## 9. Encryption & Security

- API credentials encrypted with AES-256 using app settings key (same pattern as `OutboundCredential`)
- Never log decrypted credentials
- Frontend never receives decrypted values
- Frontend shows masked value only (e.g., `••••••••abcd`)
- Test endpoint accepts plaintext credential (frontend validates before sending)

---

## 10. Assumptions

- JSON responses (XML support deferred to future)
- HTTP call timeout: 30 seconds
- Sample response limited to first 10 rows or 100KB
- Mapping assumes flat JSON structure (nested objects unsupported for now, can be added later)

