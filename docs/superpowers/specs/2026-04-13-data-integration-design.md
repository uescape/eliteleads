# Phase F — Data Integration Design Spec

**Date:** 2026-04-13
**Status:** Approved

## 1. Overview

Replace the 4 ComingSoon screens under `/data` with fully functional Data Integration screens:

| Route | Screen | Purpose |
|-------|---------|---------|
| `/data/api-config` | API Configuration | Manage inbound API keys + outbound credentials |
| `/data/webhooks` | Webhook Monitor | Configure outbound webhooks + view inbound/outbound event log |
| `/data/import` | Bulk Import Hub | Upload CSV leads, apply column maps, view history, retry failures |
| `/data/source-mapping` | Source Mapping | Save CSV column map profiles + tag API keys/webhooks with lead source labels |

**Access rules:** Agency plan → Admin role only. Pro plan (individual) → the user themselves.

---

## 2. Data Model

One EF migration adding 5 new entities. `ImportLog` already exists — no schema changes.

### 2.1 ApiKey

Inbound keys that external systems use to push leads into EliteLeads.

```csharp
public class ApiKey
{
    public long ApiKeyId { get; set; }
    public long? AgencyId { get; set; }       // null for solo pro users
    public long UserId { get; set; }
    public string KeyName { get; set; }        // user-assigned label
    public string KeyPrefix { get; set; }      // first 8 chars, display-safe
    public string KeyHash { get; set; }        // SHA-256 of full key — full key shown once only
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
}
```

### 2.2 OutboundCredential

Credentials for external services (Twilio, HubSpot, Mailchimp, etc.).

```csharp
public class OutboundCredential
{
    public long CredentialId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string ServiceName { get; set; }    // e.g. "Twilio", "HubSpot"
    public string CredentialJson { get; set; } // AES-256 encrypted JSON blob
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
}
```

`CredentialJson` is encrypted at the application layer before persistence using a key from app settings. Never returned decrypted to the frontend — only a masked display string (e.g. `"••••••••abcd"`) is sent.

### 2.3 WebhookConfig

Outbound webhook endpoints that EliteLeads fires to when events occur.

```csharp
public class WebhookConfig
{
    public long WebhookId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string Url { get; set; }
    public string EventTypes { get; set; }     // JSON array: ["LeadAcquired","StageChanged"]
    public string? Secret { get; set; }        // HMAC-SHA256 signing secret, nullable
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
    public ICollection<WebhookLog> Logs { get; set; }
}
```

Supported event types (constants): `LeadAcquired`, `StageChanged`, `TaskCompleted`, `CampaignStatusChanged`, `LeadImported`.

### 2.4 WebhookLog

Unified log for both inbound received events and outbound delivery attempts.

```csharp
public class WebhookLog
{
    public long LogId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string Direction { get; set; }      // "Inbound" | "Outbound"
    public string EventType { get; set; }
    public string Payload { get; set; }        // JSON payload string
    public int? StatusCode { get; set; }       // HTTP response code (outbound only)
    public bool IsSuccess { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? WebhookConfigId { get; set; } // FK to WebhookConfig (outbound only)

    public WebhookConfig? WebhookConfig { get; set; }
    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
}
```

### 2.5 SourceMapping

Covers both CSV column map profiles and source-tag rules in one table.

```csharp
public class SourceMapping
{
    public long MappingId { get; set; }
    public long? AgencyId { get; set; }
    public long UserId { get; set; }
    public string MappingType { get; set; }    // "CsvProfile" | "ApiKeyTag" | "WebhookTag"
    public string Name { get; set; }
    public long? TargetId { get; set; }        // ApiKeyId or WebhookId (for tag types)
    public string ConfigJson { get; set; }     // See below
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    public Agency? Agency { get; set; }
    public ApplicationUser User { get; set; }
}
```

`ConfigJson` shapes:
- `CsvProfile`: `{ "firstName": "First Name", "lastName": "Last Name", "phone": "Phone Number", "email": "Email" }`
- `ApiKeyTag` / `WebhookTag`: `{ "sourceLabel": "Facebook Ads" }`

### 2.6 ImportLog (existing — no changes)

Fields already in DB: `ImportId`, `UserId`, `CreatedBy`, `ImportTime`, `FileName`, `TotalRecords`, `FailedRecords`. The Bulk Import Hub reads and creates rows in this table.

---

## 3. Backend Architecture

### 3.1 DataIntegrationService

`EliteLeads.Application/Services/DataIntegrationService.cs` implementing `IDataIntegrationService`.

**API Key methods:**
- `GetApiKeysAsync(long userId)` → `List<ApiKeyResponseDto>` — prefix + metadata only, never hash
- `CreateApiKeyAsync(long userId, string keyName)` → `ApiKeyCreatedDto` — includes full key value once
- `RevokeApiKeyAsync(long userId, long keyId)` → soft-delete (IsDeleted = true, IsActive = false)

**Outbound Credential methods:**
- `GetOutboundCredentialsAsync(long userId)` → `List<OutboundCredentialDto>` — masked values only
- `UpsertOutboundCredentialAsync(long userId, UpsertOutboundCredentialDto dto)` → create or update
- `DeleteOutboundCredentialAsync(long userId, long credentialId)` → soft-delete

**Webhook Config methods:**
- `GetWebhookConfigsAsync(long userId)` → `List<WebhookConfigDto>`
- `UpsertWebhookConfigAsync(long userId, UpsertWebhookConfigDto dto)` → create or update
- `DeleteWebhookConfigAsync(long userId, long webhookId)` → soft-delete
- `TestWebhookAsync(long userId, long webhookId)` → fire a test ping to the endpoint URL, write a WebhookLog entry

**Webhook Log methods:**
- `GetWebhookLogsAsync(long userId, string? direction, int page, int pageSize)` → paged `WebhookLogDto` list

**Source Mapping methods:**
- `GetSourceMappingsAsync(long userId, string? mappingType)` → filtered list
- `UpsertSourceMappingAsync(long userId, UpsertSourceMappingDto dto)` → create or update
- `DeleteSourceMappingAsync(long userId, long mappingId)` → soft-delete

All methods resolve `agencyId` server-side via `ResolveAgencyIdAsync(userId)` (same pattern as InsightsService). Agency users must be active (`IsActive == true`).

### 3.2 ImportService

`EliteLeads.Application/Services/ImportService.cs` implementing `IImportService`.

- `GetImportHistoryAsync(long userId, int page, int pageSize)` → paged `ImportLogDto` from `ImportLogs`
- `ImportCsvAsync(long userId, IFormFile file, long? columnMapId)` → parse CSV (using `CsvHelper`), apply SourceMapping profile if provided, write leads to `Leads` table, create `ImportLog` entry. Returns `ImportResultDto` (total, succeeded, failed rows).
- `RetryImportAsync(long userId, long importId)` → re-run a previously failed import. Reads the original `ImportLog.FileName` and re-processes. Returns `ImportResultDto`.

CSV field targets for mapping: `firstName`, `lastName`, `phone`, `email`, `company`, `notes`, `sourceLabel`.

### 3.3 DataIntegrationController

`EliteLeads.API/Controllers/DataIntegrationController.cs` at `/api/data-integration`.

```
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
```

`[Authorize]` at class level. Controller is thin — delegates entirely to `DataIntegrationService`.

### 3.4 ImportController

`EliteLeads.API/Controllers/ImportController.cs` at `/api/import`. Handles multipart file upload.

```
GET  /api/import/history
POST /api/import/upload       (IFormFile, columnMapId?)
POST /api/import/{id}/retry
```

`[Authorize]` at class level. Delegates to `ImportService`.

### 3.5 DI Registration

In `Program.cs`:
```csharp
builder.Services.AddScoped<IDataIntegrationService, DataIntegrationService>();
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
core/
  models/
    data-integration.model.ts
  services/
    data-integration.service.ts
    import.service.ts
```

### 4.2 Angular Models (`data-integration.model.ts`)

```typescript
export interface ApiKeyResponseDto { apiKeyId: number; keyName: string; keyPrefix: string; isActive: boolean; createdAt: string; lastUsedAt: string | null; }
export interface ApiKeyCreatedDto extends ApiKeyResponseDto { fullKey: string; } // shown once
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
```

### 4.3 Angular Services

**`DataIntegrationService`** — wraps all `/api/data-integration/*` endpoints.

**`ImportService`** — wraps `/api/import/history`, `/api/import/upload` (multipart), `/api/import/{id}/retry`.

No HTTP calls inside components.

### 4.4 ApiConfigComponent

Two-panel layout:

**Inbound API Keys panel:**
- `p-table` with columns: Name, Prefix, Created, Last Used, Status badge (Active/Revoked), Actions
- Toolbar: "Generate Key" button → opens `p-dialog`. User enters key name → backend generates key → dialog shows full key in a `p-inputtext` (readonly) with copy button. Warning: "This key will not be shown again." Dismiss closes dialog.
- Row action: Revoke (confirm dialog before revoking)

**Outbound Credentials panel:**
- `p-table` with columns: Service Name, Value (masked as `••••••••abcd`), Status, Actions
- Toolbar: "Add Credential" button → `p-dialog` with fields: Service Name (text), Credential Value (password input), Active toggle
- Row actions: Edit (re-opens dialog pre-filled), Delete (confirm dialog)

Both panels show `p-skeleton` while loading, empty-state message when empty.

### 4.5 WebhookMonitorComponent

**Configured Endpoints panel:**
- `p-table`: URL, Events (comma-separated tags), Secret indicator (lock icon if set), Active toggle (calls update on change), Actions
- Toolbar: "Add Webhook" → `p-dialog`: URL field, multi-select for event types (`LeadAcquired`, `StageChanged`, `TaskCompleted`, `CampaignStatusChanged`, `LeadImported`), optional Secret field, Active toggle
- Row actions: Edit, Delete, Test (fires test ping, shows toast: "Ping sent — check log below")

**Event Log panel:**
- `p-tabview` with tabs: Outbound | Inbound | All
- Paginated `p-table`: Timestamp, Event Type, Status badge (green ✓ / red ✗), HTTP Status code (outbound), Actions
- Expandable row shows formatted JSON payload
- Skeleton while loading, empty state when no logs

### 4.6 BulkImportComponent

Three sections:

**Upload Area:**
- `p-fileUpload` in advanced mode, CSV only (`.csv`), 10MB limit, drag-drop enabled
- Dropdown: "Apply column map profile" (populated from SourceMapping CsvProfile entries)
- On file select: show column mapper below (before upload)
- Upload button: `POST /api/import/upload` with `multipart/form-data`

**Column Mapper** (shown after file selected):
- Left column: detected CSV headers (from first row of file, parsed client-side)
- Right column: dropdown per header → maps to EliteLeads field (`firstName`, `lastName`, `phone`, `email`, `company`, `notes`, `sourceLabel`, or "Skip")
- Checkbox: "Save as column map profile" → text input for profile name appears
- If a saved profile is selected from dropdown above, auto-populates mappings

**Import History:**
- Paginated `p-table`: Filename, Date, Total, Failed, Status badge (Success / Partial / Failed)
- Status logic: Failed = failedRecords == totalRecords, Partial = failedRecords > 0, Success = failedRecords == 0
- Row actions: Retry (for Partial/Failed imports only)
- Skeleton while loading, empty state when no history

### 4.7 SourceMappingComponent

`p-tabview` with two tabs:

**CSV Column Profiles tab:**
- `p-table`: Profile Name, Fields Mapped (count), Created, Actions
- "Add Profile" → `p-dialog`: Profile name field + dynamic rows (add/remove) each with: CSV Column (text input) → EliteLeads Field (dropdown)
- Row actions: Edit (re-opens dialog pre-filled), Delete

**Source Tags tab:**
- `p-table`: Source Type (API Key / Webhook), Source Name (key prefix or webhook URL), Source Label, Actions
- "Add Tag" → `p-dialog`: Source Type dropdown (API Key / Webhook), Source dropdown (populated based on type), Source Label text input
- Row actions: Edit, Delete

### 4.8 Routes Update

`features/data/data.routes.ts` — replace all 4 ComingSoon entries with lazy-loaded components:

```typescript
import { Routes } from '@angular/router';

export const DATA_ROUTES: Routes = [
  {
    path: 'api-config',
    loadComponent: () => import('./components/api-config/api-config.component').then(m => m.ApiConfigComponent)
  },
  {
    path: 'webhooks',
    loadComponent: () => import('./components/webhook-monitor/webhook-monitor.component').then(m => m.WebhookMonitorComponent)
  },
  {
    path: 'import',
    loadComponent: () => import('./components/bulk-import/bulk-import.component').then(m => m.BulkImportComponent)
  },
  {
    path: 'source-mapping',
    loadComponent: () => import('./components/source-mapping/source-mapping.component').then(m => m.SourceMappingComponent)
  },
  { path: '', redirectTo: 'api-config', pathMatch: 'full' }
];
```

---

## 5. Security Notes

- **API key full value** is shown exactly once (on creation dialog). Only the SHA-256 hash is persisted. `KeyPrefix` (first 8 chars) is stored plaintext for display.
- **Outbound credentials** are AES-256 encrypted at application layer before DB write. Encryption key comes from `appsettings.json` / environment variable `DataIntegration:EncryptionKey`. Frontend never receives the decrypted value.
- **AgencyId** is always resolved server-side from the authenticated user's JWT — never accepted as a query parameter.
- **Cross-tenant isolation** — all queries filter by resolved `agencyId` (or `userId` for solo users).

---

## 6. Encryption Helper

A simple `AesEncryptionHelper` static class in `EliteLeads.Common`:
- `Encrypt(string plaintext, string key)` → base64 ciphertext
- `Decrypt(string ciphertext, string key)` → plaintext

Used only by `DataIntegrationService` for `OutboundCredential.CredentialJson`.

---

## 7. Empty States & Loading

Every panel/table must have:
- `p-skeleton` rows (3 rows) while `loading = true`
- Empty state `<p>` with descriptive message when data is empty and `loading = false`
- Toast notifications for success/error on all mutations (using `MessageService`)
