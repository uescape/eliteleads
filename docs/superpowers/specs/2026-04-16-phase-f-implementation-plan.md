# Phase F Data Integration — Implementation Plan

**Date:** 2026-04-16  
**Status:** Ready for Implementation  
**Scope:** 4 UI screens + 5 backend entities + CSV import functionality  
**Estimate:** 2-3 weeks

---

## 1. Overview

Replace 4 ComingSoon screens under `/data` with fully functional Data Integration:

| Route | Component | Purpose |
|-------|-----------|---------|
| `/data/api-config` | ApiConfigComponent | Manage inbound API keys + outbound credentials |
| `/data/webhooks` | WebhookMonitorComponent | Configure webhooks + view event logs |
| `/data/import` | BulkImportComponent | CSV upload, column mapping, history |
| `/data/source-mapping` | SourceMappingComponent | Save CSV profiles + tag sources |

---

## 2. Backend Implementation (Phases 1-2)

### Phase F.1: Entities & Migrations (Week 1)

**5 new entities in EliteLeads.Core/Entities:**

1. **ApiKey.cs** (65 lines)
   - Inbound API keys for external systems
   - Fields: ApiKeyId, AgencyId, UserId, KeyName, KeyPrefix, KeyHash, IsActive, CreatedAt, LastUsedAt, IsDeleted
   - Navigation: Agency, ApplicationUser

2. **OutboundCredential.cs** (50 lines)
   - Encrypted credentials for external services (Twilio, HubSpot, Mailchimp)
   - Fields: CredentialId, AgencyId, UserId, ServiceName, CredentialJson (AES-256 encrypted), IsActive, CreatedAt, UpdatedAt, IsDeleted
   - Navigation: Agency, ApplicationUser
   - Special handling: Never return decrypted JSON to frontend — only masked display string

3. **WebhookConfig.cs** (60 lines)
   - Outbound webhooks that EliteLeads fires on events
   - Fields: WebhookId, AgencyId, UserId, Url, EventTypes (JSON array), Secret (HMAC signing), IsActive, CreatedAt, UpdatedAt, IsDeleted
   - Navigation: Agency, ApplicationUser, WebhookLog collection
   - Event types (constants): LeadAcquired, StageChanged, TaskCompleted, CampaignStatusChanged, LeadImported

4. **WebhookLog.cs** (55 lines)
   - Unified log for inbound/outbound webhook activity
   - Fields: LogId, AgencyId, UserId, Direction (Inbound/Outbound), EventType, Payload (JSON), StatusCode, IsSuccess, CreatedAt, WebhookConfigId
   - Navigation: WebhookConfig, Agency, ApplicationUser

5. **SourceMapping.cs** (50 lines)
   - CSV column mapping profiles + API key/webhook tagging
   - Fields: MappingId, AgencyId, UserId, MappingType (CsvProfile/ApiKeyTag/WebhookTag), Name, TargetId, ConfigJson, CreatedAt, UpdatedAt, IsDeleted
   - ConfigJson shapes:
     - `CsvProfile`: `{ "firstName": "First Name", "lastName": "Last Name", ... }`
     - `ApiKeyTag`: `{ "sourceLabel": "Facebook Ads" }`
     - `WebhookTag`: `{ "sourceLabel": "Webhook - HubSpot" }`

**EF Core Migration:**
- Add DbSets for all 5 entities
- Configure relationships (FK to Agency, ApplicationUser)
- Add indexes for fast lookups:
  - (AgencyId, UserId) for multi-tenancy
  - (CreatedAt) for audit queries
  - (ServiceName) for credential lookups
  - (EventType) for webhook filtering

---

### Phase F.2: Services & DTOs (Week 1)

**Services (Application Layer):**

1. **IApiKeyService / ApiKeyService**
   - GenerateNewKeyAsync() — create new API key, return full key once
   - GetKeysAsync(agencyId, userId) — list all active keys
   - RevokeKeyAsync(keyId) — soft delete
   - ValidateKeyAsync(keyValue) — check hash against incoming requests
   - RecordKeyUsageAsync(keyId) — update LastUsedAt

2. **IOutboundCredentialService / OutboundCredentialService**
   - SaveCredentialAsync(serviceName, credentialJson) — encrypt & store
   - GetCredentialAsync(credentialId) — return masked display only
   - DeleteCredentialAsync(credentialId) — soft delete
   - DecryptCredentialAsync(credentialId) — internal only, decrypt for actual API calls
   - ListServicesAsync() — return list of configured external services

3. **IWebhookService / WebhookService**
   - CreateWebhookAsync(url, eventTypes) — register webhook
   - UpdateWebhookAsync(webhookId, url, eventTypes)
   - DeleteWebhookAsync(webhookId) — soft delete
   - GetActiveWebhooksAsync(eventType) — find webhooks for given event
   - FireWebhookAsync(webhookId, eventType, payload) — send HTTP POST with HMAC signature

4. **IWebhookLogService / WebhookLogService**
   - LogInboundWebhookAsync(eventType, payload) — log received webhook
   - LogOutboundWebhookAsync(webhookId, statusCode, success) — log delivery attempt
   - GetLogsAsync(agencyId, userId, days) — get recent activity
   - GetFailedDeliveriesAsync() — find webhooks needing retry

5. **ISourceMappingService / SourceMappingService**
   - SaveCsvProfileAsync(name, columnMap) — save column mapping template
   - GetCsvProfilesAsync(agencyId, userId) — list saved profiles
   - TagApiKeyAsync(keyId, sourceLabel) — associate label with API key
   - TagWebhookAsync(webhookId, sourceLabel) — associate label with webhook
   - GetMappingByTargetAsync(targetId) — find tags for specific key/webhook

**DTOs (Application/DTOs):**
- ApiKeyDto, CreateApiKeyDto, UpdateApiKeyDto
- OutboundCredentialDto (masked), CreateCredentialDto
- WebhookConfigDto, CreateWebhookDto, UpdateWebhookDto
- WebhookLogDto, WebhookLogFilterDto
- SourceMappingDto, CreateCsvProfileDto
- CsvColumnMappingDto (for column mapping)

---

### Phase F.3: API Endpoints (Week 1-2)

**DataIntegrationController** — 4 main endpoints:

```
POST   /api/data-integration/api-keys           → Create API key
GET    /api/data-integration/api-keys           → List API keys
DELETE /api/data-integration/api-keys/{id}     → Revoke API key

POST   /api/data-integration/credentials        → Add external service credential
GET    /api/data-integration/credentials        → List credentials (masked)
DELETE /api/data-integration/credentials/{id}  → Delete credential

POST   /api/data-integration/webhooks           → Create webhook
GET    /api/data-integration/webhooks           → List webhooks
PUT    /api/data-integration/webhooks/{id}     → Update webhook
DELETE /api/data-integration/webhooks/{id}     → Delete webhook
GET    /api/data-integration/webhooks/logs     → Get webhook activity log

POST   /api/data-integration/csv-mappings       → Save CSV column profile
GET    /api/data-integration/csv-mappings       → List saved profiles
POST   /api/data-integration/csv-import         → Upload & import CSV leads
GET    /api/data-integration/import-history     → View import history
```

**Access Control:**
- Agency plan: Admin role only
- Pro plan (individual): User themselves
- Use existing auth/permission guards

---

## 3. Frontend Implementation (Phase 3)

### Phase F.3: Angular UI (Week 2-3)

**4 Components under `features/data-integration/`:**

1. **ApiConfigComponent** (`/data/api-config`)
   - List active API keys with KeyPrefix (first 8 chars)
   - "Generate New Key" button → modal → show full key once → copy to clipboard
   - Revoke button for each key + confirmation
   - Last used date/time for each key
   - List external service credentials (masked display)
   - "Add Credential" button → modal with form (ServiceName, credential fields)
   - Delete credential button

2. **WebhookMonitorComponent** (`/data/webhooks`)
   - List configured webhooks (URL, event types, status)
   - "Create Webhook" button → modal (URL, select event types, optional secret)
   - Edit/Delete buttons for each webhook
   - Webhook activity log (inbound/outbound, status, timestamp)
   - Filter by event type, date range, success/failure
   - "Retry Failed" button for failed deliveries

3. **BulkImportComponent** (`/data/import`)
   - Drag-and-drop CSV upload
   - Column header detection → show mapping preview
   - Select pre-saved column profile OR create new mapping
   - Show first 5 rows for preview
   - "Import" button → trigger backend import
   - Import history table (date, file name, rows imported, status)
   - "View Details" link to see per-row results
   - "Retry" button for failed imports

4. **SourceMappingComponent** (`/data/source-mapping`)
   - Save CSV column mapping profiles (name + column map JSON)
   - List saved profiles with ability to edit/delete
   - Tag API keys with source labels (e.g., "Facebook Ads")
   - Tag webhooks with source labels (e.g., "HubSpot")
   - Filter by source label

**Services (Angular):**
- DataIntegrationService — all HTTP calls to /api/data-integration endpoints
- Models in `core/models/data-integration.model.ts`

**Routes:**
```typescript
{
  path: 'data',
  children: [
    { path: 'api-config', component: ApiConfigComponent },
    { path: 'webhooks', component: WebhookMonitorComponent },
    { path: 'import', component: BulkImportComponent },
    { path: 'source-mapping', component: SourceMappingComponent }
  ]
}
```

---

## 4. Encryption & Security

**OutboundCredential Encryption:**
- Use AES-256 encryption for CredentialJson
- Key stored in appsettings (or Key Vault in production)
- Encrypt at application layer (in service) before EF Core persistence
- Never return decrypted JSON to frontend
- Always return masked display: `"••••••••abcd"` (last 4 chars only)

**Webhook Signing:**
- HMAC-SHA256 signature on all outbound webhook payloads
- Include `X-Signature` header
- External systems verify signature using shared secret

**API Key Storage:**
- Store SHA-256 hash only (never plaintext)
- Display KeyPrefix (first 8 chars) for identification
- Show full key only once at creation — user must copy immediately

---

## 5. Database Configuration

**appsettings.json additions:**
```json
{
  "Encryption": {
    "CredentialEncryptionKey": "your-256-bit-key-in-base64"
  },
  "DataIntegration": {
    "MaxImportRowsPerBatch": 1000,
    "WebhookTimeoutSeconds": 30,
    "WebhookMaxRetries": 3
  }
}
```

---

## 6. Implementation Phases

### Phase F.1 (Week 1 - Backend Foundation)
- [ ] Create 5 entities
- [ ] EF Core migration
- [ ] DbContext configuration
- [ ] Encryption utility for credentials
- [ ] API key hashing utility

### Phase F.2 (Week 1 - Services)
- [ ] ApiKeyService (generate, validate, list, revoke)
- [ ] OutboundCredentialService (encrypt, store, retrieve masked)
- [ ] WebhookService (CRUD, fire webhooks)
- [ ] WebhookLogService (log activity)
- [ ] SourceMappingService (CSV profiles, tagging)
- [ ] DTOs for all services

### Phase F.3 (Week 2 - API Endpoints)
- [ ] DataIntegrationController with all endpoints
- [ ] Request/response DTOs
- [ ] Error handling & validation
- [ ] Multi-tenancy checks (Agency/User scoping)
- [ ] Role-based access control

### Phase F.4 (Week 2-3 - Frontend)
- [ ] ApiConfigComponent
- [ ] WebhookMonitorComponent
- [ ] BulkImportComponent
- [ ] SourceMappingComponent
- [ ] DataIntegrationService (Angular)
- [ ] Routing & navigation

---

## 7. Testing Strategy

**Backend:**
- Unit tests for each service
- Integration tests for entity relationships
- Migration tests (apply/rollback)
- Encryption/decryption tests
- API endpoint tests (valid/invalid inputs)

**Frontend:**
- Component tests for each screen
- Service tests (HTTP mocking)
- Form validation tests
- Role-based access tests

---

## 8. Success Criteria

- ✅ All 4 ComingSoon screens replaced with functional pages
- ✅ Users can create/revoke API keys
- ✅ Users can store encrypted external service credentials
- ✅ Users can configure and monitor webhooks
- ✅ Users can import CSV leads with column mapping
- ✅ All data scoped to Agency (or user for Pro plan)
- ✅ Build passes with 0 errors
- ✅ No sensitive data exposed in responses
- ✅ Comprehensive error handling

---

## 9. Deployment Notes

1. **Encryption Key Management:**
   - Generate 256-bit key for credential encryption
   - Store in appsettings (dev) or Key Vault (prod)
   - Rotate keys periodically (with data re-encryption)

2. **API Key Generation:**
   - Use strong random generation (RNGCryptoServiceProvider or similar)
   - Show full key only once (no retrieval after creation)
   - Recommend users store in secure location

3. **Webhook Reliability:**
   - Implement retry logic (exponential backoff)
   - Monitor failed deliveries dashboard
   - Consider webhook queuing for high-volume scenarios

4. **CSV Import Limits:**
   - Set max file size (e.g., 10MB)
   - Set max rows per import (e.g., 10K rows)
   - Implement async processing for large imports

---

## 10. Future Enhancements (Out of Scope)

- Webhook delivery retry dashboard
- CSV import preview/validation before commit
- API key rotation policies
- Webhook payload transformation rules
- Rate limiting on API key usage
- IP whitelist for API keys
- Multi-signature support for webhooks

