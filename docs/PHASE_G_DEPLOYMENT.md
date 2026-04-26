# Phase G Deployment Guide
## Advanced Data Integration & API Inbound

**Applies to**: EliteLeads API (net10.0) + Angular frontend  
**Last updated**: 2026-04-23

---

## Prerequisites

| Requirement | Version | Notes |
|-------------|---------|-------|
| .NET SDK | 10.0+ | Required for build |
| SQL Server | 2019+ (or Azure SQL) | Main database |
| Node.js | 20 LTS | Angular frontend build |
| IIS / Kestrel | Any | Hosting |

**Optional but recommended for production**:
- Redis (distributed cache for source detection rules — future Phase H)
- Azure Blob Storage (for large CSV temp files instead of local disk)

---

## Step 1: Database Migration

### Run EF Core Migration

Phase G adds 4 new tables. Apply from the `EliteLeads.API` project directory:

```bash
dotnet ef database update --project ../EliteLeads.Infrastructure --startup-project .
```

Or on the production server:

```bash
dotnet EliteLeads.API.dll --ef-migrate
```

### Verify Migration

Check that these tables were created in SQL Server:

```sql
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_NAME IN (
    'ImportJobs',
    'WebhookEventQueues',
    'ApiKeyAudits',
    'SourceDetectionRules'
);
-- Should return 4 rows
```

### New Indexes Applied

Phase G migration also adds performance indexes:

```sql
-- ImportJobs
IX_ImportJob_User_Agency_Status     -- polling query
IX_ImportJob_Status_CreatedAt       -- listing query

-- WebhookEventQueues
IX_WebhookEventQueue_Status_NextRetryAt  -- background job polling
IX_WebhookEventQueue_Config              -- per-webhook status

-- ApiKeyAudits
IX_ApiKeyAudit_KeyId_Timestamp      -- high-frequency audit queries
IX_ApiKeyAudit_Timestamp            -- time-range queries

-- SourceDetectionRules
IX_SourceDetectionRule_MappingId_Priority  -- evaluation query
IX_SourceDetectionRule_AgencyId_Active     -- agency-scoped lookup

-- Leads (performance)
IX_Lead_AgencyId_Email              -- duplicate detection
IX_Lead_AgencyId_Phone              -- duplicate detection
```

---

## Step 2: Application Configuration

### appsettings.json Changes

Add/update the following sections in `appsettings.json` (or environment-specific override):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=...;Database=EliteLeads;...",
    "HangfireConnection": "Server=...;Database=EliteLeads;..."
  },

  "Hangfire": {
    "DashboardPath": "/hangfire",
    "WorkerCount": 5,
    "PollIntervalSeconds": 30
  },

  "Import": {
    "TempFilePath": "C:\\Temp\\EliteLeads\\Imports",
    "LargeFileThresholdRows": 1000,
    "MaxFileSizeBytes": 104857600
  },

  "Webhook": {
    "MaxRetryAttempts": 5,
    "HttpTimeoutSeconds": 30,
    "MaxResponseBodyChars": 2048
  }
}
```

### Create Temp Directory

The import service writes large CSV files to disk before handing them to Hangfire:

```powershell
New-Item -ItemType Directory -Force -Path "C:\Temp\EliteLeads\Imports"
icacls "C:\Temp\EliteLeads" /grant "IIS_IUSRS:(OI)(CI)F"
```

---

## Step 3: Hangfire Background Worker Setup

Phase G uses Hangfire for background CSV processing and webhook event delivery.

### Verify Hangfire is Registered

Hangfire is registered in `Program.cs`. Ensure the connection string is correct and `AddHangfireServer()` is called.

### Scheduled Jobs (automatically registered at startup)

| Job | Schedule | Purpose |
|-----|----------|---------|
| `ProcessWebhookEvents` | Every 30 seconds | Delivers pending webhook events from queue |
| `CleanupOldImportFiles` | Daily at 3 AM | Removes orphaned temp files older than 24h |

### Hangfire Dashboard Access

The dashboard is available at `/hangfire`. Access is restricted to users with the `SuperAdmin` role (enforced via `HangfireDashboardAuthFilter`).

```
URL: https://{host}/hangfire
Auth: SuperAdmin role required (JWT cookie)
```

---

## Step 4: Frontend Build and Deploy

```bash
cd frontend/eliteleads-ui
npm install
ng build --configuration production
```

Copy `dist/eliteleads-ui/` to the IIS `wwwroot` or static file server.

### New Angular Routes (Phase G)

These routes are included in the Sakai layout navigation:

| Route | Component | Auth Required |
|-------|-----------|---------------|
| `/data/import` | BulkImportComponent | User |
| `/data/source-mapping` | SourceMappingComponent | User |
| `/data/integration` | DataIntegrationComponent | User |

---

## Step 5: API Key Infrastructure

Phase G implements API key authentication for the inbound endpoint. Keys are stored as HMAC-SHA256 hashes — the plaintext is only shown once at creation.

### Verify API Key Hashing Works

```bash
curl -X POST https://{host}/api/data-integration/api-keys \
  -H "Authorization: Bearer {admin-jwt}" \
  -H "Content-Type: application/json" \
  -d '{"keyName": "Test Key"}'
```

Expected: response includes `fullKey` (save it — not shown again).

### Test Inbound Lead Creation

```bash
curl -X POST https://{host}/api/inbound/leads \
  -H "X-API-Key: {fullKey}" \
  -H "Content-Type: application/json" \
  -d '{"firstName": "Test", "email": "test@example.com"}'
```

Expected: 201 Created with lead object.

---

## Step 6: Webhook Delivery Verification

### Test Webhook Endpoint

```bash
curl -X POST https://{host}/api/data-integration/webhooks/{id}/test \
  -H "Authorization: Bearer {jwt}"
```

Expected: `"delivered": true` with HTTP status code from recipient.

### Monitor Webhook Queue

```sql
-- Pending events
SELECT Status, COUNT(*) as Count, MIN(NextRetryAt) as EarliestRetry
FROM WebhookEventQueues
GROUP BY Status;

-- Failed events (investigate)
SELECT * FROM WebhookEventQueues
WHERE Status = 'Failed'
ORDER BY CreatedAt DESC;
```

---

## Performance Tuning Checklist

- [ ] All 10 new indexes applied (verify via `sys.indexes`)
- [ ] Hangfire worker count tuned to server CPU count (`WorkerCount = Environment.ProcessorCount`)
- [ ] Large CSV temp path is on fast local SSD, not network share
- [ ] Webhook HTTP timeout set to 30s (configurable in `appsettings.json`)
- [ ] `ApiKeyAudits` table has a retention policy (delete records > 90 days)

### Suggested Index Maintenance

```sql
-- Monthly: rebuild or reorganize fragmented indexes
ALTER INDEX IX_Lead_AgencyId_Email ON dbo.Leads REBUILD;
ALTER INDEX IX_ApiKeyAudit_KeyId_Timestamp ON dbo.ApiKeyAudits REBUILD;
```

---

## Monitoring Setup

### Key Metrics to Monitor

| Metric | Query | Alert Threshold |
|--------|-------|----------------|
| Pending webhook events | `SELECT COUNT(*) FROM WebhookEventQueues WHERE Status='Pending'` | > 1000 |
| Failed webhook events | `SELECT COUNT(*) FROM WebhookEventQueues WHERE Status='Failed'` | > 10 |
| Running import jobs stuck | `SELECT COUNT(*) FROM ImportJobs WHERE Status='Running' AND DATEDIFF(minute, StartedAt, GETUTCDATE()) > 30` | > 0 |
| API key 401 rate | `SELECT COUNT(*) FROM ApiKeyAudits WHERE StatusCode=401 AND RequestTimestamp > DATEADD(hour,-1,GETUTCDATE())` | > 50/hour |

### Application Logs

Phase G services log to the standard ASP.NET Core logging pipeline. Key log events:

```
[INFO]  WebhookEventService: Queued {Count} webhook events: EventType={EventType}
[INFO]  WebhookEventService: Webhook delivered: QueueId={QueueId}, Attempt={Attempt}
[WARN]  WebhookEventService: Webhook delivery failed (attempt {Attempt}/{Max}), retrying in {Delay}
[ERROR] WebhookEventService: Webhook event permanently failed after {Max} attempts
[INFO]  ImportJobService: Created ImportJob {JobId} for file '{FileName}' ({Rows} rows)
[INFO]  ImportJobService: ImportJob {JobId} completed: {Succeeded} succeeded, {Failed} failed
[ERROR] ImportJobService: ImportJob {JobId} failed
```

---

## Rollback Procedure

If Phase G must be rolled back:

### 1. Revert Application Code
```bash
git checkout main
dotnet build
# Deploy previous build
```

### 2. Rollback Database Migration
```bash
# Roll back to the last Phase F migration
dotnet ef database update {LastPhaseFMigrationName} \
  --project ../EliteLeads.Infrastructure \
  --startup-project .
```

### 3. Remove Tables (if full rollback)
```sql
DROP TABLE IF EXISTS WebhookEventQueues;
DROP TABLE IF EXISTS ApiKeyAudits;
DROP TABLE IF EXISTS SourceDetectionRules;
DROP TABLE IF EXISTS ImportJobs;
```

**Note**: Rolling back drops all import job history and queued webhook events. Confirm with stakeholders before executing.

---

## Deployment Verification Checklist

- [ ] EF migration applied — 4 new tables present
- [ ] All 10 new indexes verified in `sys.indexes`
- [ ] API starts without errors (`dotnet run` or IIS)
- [ ] `POST /api/inbound/leads` returns 401 without API key
- [ ] `POST /api/inbound/leads` with valid key returns 201
- [ ] `POST /api/import/preview` with small CSV returns preview data
- [ ] `POST /api/import/upload` with large file returns 202 + job ID
- [ ] `GET /api/import/jobs/{id}` returns job status
- [ ] Hangfire dashboard accessible at `/hangfire` for SuperAdmin
- [ ] Webhook test delivery returns success
- [ ] Source mapping rule creation works end-to-end
- [ ] Frontend routes load without 404 errors
- [ ] Angular `AsyncImportProgressComponent` polls and updates correctly
