# Phase G API Specification
## EliteLeads Data Integration Endpoints

**Base URL**: `https://{host}/api`  
**API Version**: Phase G (2026-04-23)  
**Authentication**: JWT Bearer (most endpoints) or API Key (inbound endpoints)

---

## Authentication

### JWT Bearer (standard endpoints)
```
Authorization: Bearer {jwt-token}
```
Obtain via `POST /api/auth/login`.

### API Key (inbound endpoints)
```
X-API-Key: sk-{key-value}
```
API keys are created via `POST /api/data-integration/api-keys` by authenticated users. Each key is scoped to the creating user's agency.

---

## Standard Response Envelope

All endpoints return the same envelope:

```json
{
  "success": true,
  "data": { },
  "message": ""
}
```

On error:
```json
{
  "success": false,
  "data": null,
  "message": "Human-readable error description"
}
```

---

## Inbound Leads API

### POST /api/inbound/leads

Accepts a lead from an external system (CRM, marketing platform, etc.).

**Auth**: API Key (`X-API-Key` header)  
**Rate limit**: Subject to plan quota  
**Audit**: Every request is logged to `ApiKeyAudits`

#### Request

```http
POST /api/inbound/leads
X-API-Key: sk-abc123def456
Content-Type: application/json

{
  "firstName": "Jane",
  "lastName": "Smith",
  "email": "jane@acmecorp.com",
  "phone": "+1-555-0100",
  "companyId": null,
  "sourceId": 12,
  "notes": "Interested in enterprise plan. Budget: $50k.",
  "externalLeadId": "SF-00001234"
}
```

**Field rules**:
- `email` or `phone` — at least one required (422 if both absent)
- `firstName`, `lastName` — optional but recommended
- `externalLeadId` — optional string for idempotency tracking
- `companyId`, `sourceId` — optional FK references to existing records

#### Response 201 Created

```json
{
  "success": true,
  "data": {
    "leadId": 1042,
    "firstName": "Jane",
    "lastName": "Smith",
    "email": "jane@acmecorp.com",
    "phone": "+1-555-0100",
    "createdAt": "2026-04-23T14:22:11Z",
    "message": "Lead created successfully."
  },
  "message": ""
}
```

#### Error Responses

| Status | Reason |
|--------|--------|
| `400 Bad Request` | Model validation failure (DataAnnotations) |
| `401 Unauthorized` | Missing, invalid, or revoked API key |
| `422 Unprocessable Entity` | Business rule: email and phone both empty |

---

### GET /api/inbound/leads/{id}

Retrieves a lead created through the inbound API. Scoped to the API key's agency.

**Auth**: API Key  

#### Response 200

```json
{
  "success": true,
  "data": {
    "leadId": 1042,
    "firstName": "Jane",
    "lastName": "Smith",
    "email": "jane@acmecorp.com",
    "phone": "+1-555-0100",
    "sourceId": 12,
    "statusId": 1,
    "agencyId": 5,
    "createdAt": "2026-04-23T14:22:11Z"
  },
  "message": ""
}
```

| Status | Reason |
|--------|--------|
| `404 Not Found` | Lead does not exist or belongs to another agency |

---

## CSV Import API

### POST /api/import/preview

Parses the first 10 rows of an uploaded CSV without creating leads. Validates column headers, checks for duplicates, and estimates import duration.

**Auth**: JWT  
**Content-Type**: `multipart/form-data`  
**Size limit**: 10 MB  

#### Request

```http
POST /api/import/preview
Authorization: Bearer {token}
Content-Type: multipart/form-data

[file body]
```

The `file` field must be a valid CSV with a header row. Accepted column names:
`FirstName`, `LastName`, `Email`, `Phone`, `Notes`

#### Response 200

```json
{
  "success": true,
  "data": {
    "headers": ["FirstName", "LastName", "Email", "Phone"],
    "sampleRows": [
      {
        "rowNumber": 1,
        "data": { "FirstName": "Alice", "Email": "alice@test.com" },
        "isValid": true,
        "validationErrors": []
      }
    ],
    "validRowCount": 8,
    "invalidRowCount": 2,
    "duplicateCount": 1,
    "totalRowCount": 10,
    "estimatedDurationSeconds": 45
  },
  "message": "Preview complete. 8 valid rows, 2 invalid, 1 duplicate."
}
```

---

### POST /api/import/upload

Imports a full CSV file. Files with fewer than 1000 rows are processed synchronously. Larger files are accepted for background processing.

**Auth**: JWT  
**Content-Type**: `multipart/form-data`  
**Size limit**: 100 MB  

#### Synchronous Response (< 1000 rows) — 200 OK

```json
{
  "success": true,
  "data": {
    "succeeded": 245,
    "failed": 5,
    "skipped": 0,
    "totalRows": 250,
    "durationMs": 890,
    "errors": [
      { "row": 12, "reason": "Email already exists" }
    ]
  },
  "message": "Import complete: 245 succeeded, 5 failed."
}
```

#### Asynchronous Response (>= 1000 rows) — 202 Accepted

```json
{
  "success": true,
  "data": {
    "importJobId": 42,
    "fileName": "q4-leads.csv",
    "totalRows": 12500,
    "message": "File accepted for background processing. Poll the status URL for progress.",
    "pollUrl": "/api/import/jobs/42"
  },
  "message": ""
}
```

---

### GET /api/import/jobs/{id}

Polls the status of an async import job.

**Auth**: JWT  

#### Response 200

```json
{
  "success": true,
  "data": {
    "importJobId": 42,
    "fileName": "q4-leads.csv",
    "status": "Running",
    "totalRows": 12500,
    "processedRows": 8500,
    "successCount": 8450,
    "failureCount": 50,
    "duplicateCount": 12,
    "percentComplete": 68,
    "elapsedSeconds": 34.2,
    "etaSeconds": 16.1,
    "errorMessage": null,
    "createdAt": "2026-04-23T14:00:00Z",
    "startedAt": "2026-04-23T14:00:03Z",
    "completedAt": null
  },
  "message": ""
}
```

**Status values**:
| Status | Description |
|--------|-------------|
| `Queued` | Accepted, waiting for background worker |
| `Running` | Currently being processed |
| `Completed` | Finished successfully |
| `Failed` | Failed with error message |
| `Cancelled` | Cancelled by user |

---

### DELETE /api/import/jobs/{id}

Cancels a queued or running import job.

**Auth**: JWT  

#### Response 200

```json
{
  "success": true,
  "data": true,
  "message": "Import job cancelled."
}
```

#### Error Responses

| Status | Reason |
|--------|--------|
| `400 Bad Request` | Job is already Completed, Failed, or Cancelled |
| `404 Not Found` | Job does not exist or belongs to another user |

---

### GET /api/import/history

Returns paginated CSV import history for the authenticated user.

**Auth**: JWT  
**Query params**: `page` (default: 1), `pageSize` (default: 20)

#### Response 200

```json
{
  "success": true,
  "data": {
    "items": [
      {
        "importId": 5,
        "fileName": "leads-jan.csv",
        "status": "Completed",
        "totalRows": 500,
        "successCount": 498,
        "failureCount": 2,
        "createdAt": "2026-04-20T09:00:00Z"
      }
    ],
    "totalCount": 12,
    "page": 1,
    "pageSize": 20
  },
  "message": ""
}
```

---

## Data Integration Management API

### API Keys

#### POST /api/data-integration/api-keys

```json
// Request
{ "keyName": "Salesforce Integration" }

// Response 200
{
  "success": true,
  "data": {
    "apiKeyId": 3,
    "fullKey": "sk-abc123def456...",
    "keyPrefix": "sk-abc123"
  },
  "message": ""
}
```

The `fullKey` is returned only once and is not stored in plaintext. The caller must save it immediately.

#### GET /api/data-integration/api-keys

Returns all active API keys (prefix only, never the full key).

#### DELETE /api/data-integration/api-keys/{id}

Revokes an API key immediately. All subsequent requests with this key return 401.

---

### Webhooks

#### POST /api/data-integration/webhooks

```json
// Request
{
  "url": "https://hooks.example.com/eliteleads",
  "eventTypes": ["LeadAcquired", "LeadStatusChanged"],
  "secret": "optional-hmac-secret"
}

// Response 201
{
  "success": true,
  "data": {
    "webhookId": 7,
    "url": "https://hooks.example.com/eliteleads",
    "eventTypes": ["LeadAcquired", "LeadStatusChanged"],
    "isActive": true,
    "createdAt": "2026-04-23T10:00:00Z"
  },
  "message": "Webhook created."
}
```

#### POST /api/data-integration/webhooks/{id}/test

Sends a test `LeadAcquired` event to the configured URL. Does not create a queue item — delivers inline and returns the result.

```json
// Response 200
{
  "success": true,
  "data": {
    "delivered": true,
    "statusCode": 200,
    "responseBody": "{\"received\":true}",
    "message": "Delivered successfully (200 OK)"
  },
  "message": ""
}
```

---

### Webhook Payload Format

Every webhook delivery sends:

```http
POST {webhook-url}
Content-Type: application/json
X-Webhook-Signature: sha256=<hmac-sha256-hex>
X-Event-Type: LeadAcquired
User-Agent: EliteLeads-Webhook/1.0

{
  "eventId": "550e8400-e29b-41d4-a716-446655440000",
  "eventType": "LeadAcquired",
  "timestamp": "2026-04-23T14:22:11.000Z",
  "lead": {
    "leadId": 1042,
    "firstName": "Jane",
    "lastName": "Smith",
    "email": "jane@acmecorp.com",
    "phone": "+1-555-0100",
    "company": "Acme Corp",
    "source": "API",
    "status": "New",
    "ownerId": 5,
    "agencyId": 2,
    "createdAt": "2026-04-23T14:22:11.000Z"
  }
}
```

### Signature Verification

```python
# Python
import hmac, hashlib
secret = b"your-webhook-secret"
expected = "sha256=" + hmac.new(secret, raw_body, hashlib.sha256).hexdigest()
assert hmac.compare_digest(expected, request.headers["X-Webhook-Signature"])
```

```javascript
// Node.js
const crypto = require('crypto');
const sig = crypto.createHmac('sha256', secret).update(rawBody).digest('hex');
const expected = `sha256=${sig}`;
const isValid = crypto.timingSafeEqual(Buffer.from(expected), Buffer.from(received));
```

Webhooks without a configured secret use `X-Webhook-Signature: sha256=unsigned`. Recipients should accept or reject unsigned webhooks based on their security requirements.

---

### Source Mappings

#### GET /api/data-integration/source-mappings

Lists all source mapping profiles for the authenticated user/agency.

#### POST /api/data-integration/source-mappings

Creates a new source mapping profile.

```json
// Request
{
  "name": "Salesforce Inbound",
  "mappingType": "API",
  "targetId": 12
}
```

#### GET /api/data-integration/source-mappings/{id}/rules

Returns detection rules for a mapping, ordered by priority.

#### POST /api/data-integration/source-mappings/{id}/rules

Creates a detection rule.

```json
// Request
{
  "ruleType": "FieldMatch",
  "fieldName": "Email",
  "operator": "Contains",
  "value": "@salesforce.com",
  "priority": 10,
  "isActive": true
}
```

**Rule operators**:
| Operator | Effect | Confidence |
|----------|--------|-----------|
| `Equals` | Exact match (case-insensitive) | 1.0 (exact) |
| `RegexMatch` | PCRE regex | 1.0 (exact) |
| `Contains` | Substring match | 0.9 (partial) |
| `StartsWith` | Prefix match | 0.85 (partial) |

---

## Error Code Reference

| Code | Meaning |
|------|---------|
| 400 | Bad Request — validation failure |
| 401 | Unauthorized — missing/invalid JWT or API key |
| 403 | Forbidden — insufficient role or agency scope |
| 404 | Not Found — resource does not exist for this user |
| 409 | Conflict — duplicate record (e.g. duplicate API key name) |
| 422 | Unprocessable — business rule violation |
| 429 | Too Many Requests — rate limit exceeded |
| 500 | Internal Server Error — unexpected failure |
