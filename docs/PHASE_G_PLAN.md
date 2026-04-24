# Phase G: Advanced Data Integration & API Inbound

**Status**: Planned  
**Priority**: High  
**Estimated Duration**: 2-3 weeks  
**Dependency**: Phase F (CSV Import) - COMPLETE ✅

---

## Overview

Phase G builds on Phase F (Data Integration - CSV Import) by implementing:

1. **API Inbound Integration** - Accept leads via API keys (POST /api/leads endpoint)
2. **Webhook Firing** - Send lead events to configured webhooks
3. **Enhanced CSV Import** - Add preview, async processing, duplicate detection
4. **Source Mapping** - Auto-assign leads from different sources
5. **Integration Testing & Performance Optimization**

### Goals

- ✅ Enable external systems to push leads into EliteLeads via API keys
- ✅ Send real-time notifications of lead events to webhooks
- ✅ Improve CSV import with preview and duplicate detection
- ✅ Automatically tag and route leads by source
- ✅ Achieve 99.9% import reliability
- ✅ Support high-volume imports (10k+ leads)

---

## Phase G Components

### Component 1: API Inbound Integration

**Scope**: Accept leads from external systems using API keys

#### 1.1 Create LeadsApiController

**Endpoint**: `POST /api/leads`

```csharp
[HttpPost]
[AllowAnonymous]  // API key auth via header
public async Task<IActionResult> CreateLeadFromApi([FromBody] CreateLeadApiDto dto)
{
    // Extract API key from header
    var apiKey = Request.Headers["X-API-Key"].ToString();
    
    // Validate API key and get user/agency
    var key = await _apiKeyService.ValidateKeyAsync(apiKey);
    if (key == null) return Unauthorized("Invalid API key");
    
    // Create lead via service
    var lead = await _leadService.CreateLeadFromApiAsync(
        agencyId: key.AgencyId,
        userId: key.UserId,
        dto: dto
    );
    
    // Fire webhook event
    await _webhookService.FireWebhookAsync(
        key.AgencyId,
        eventType: "LeadAcquired",
        payload: lead
    );
    
    return Created($"/api/leads/{lead.LeadId}", lead);
}
```

#### 1.2 CreateLeadApiDto

```csharp
public class CreateLeadApiDto
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string Company { get; set; }
    public string Notes { get; set; }
    public string SourceLabel { get; set; }  // e.g., "Facebook Ads", "Google Ads"
    public Dictionary<string, string> CustomFields { get; set; }
}
```

#### 1.3 API Key Validation Service

**Enhancement to IApiKeyService**:

```csharp
// Validate API key
Task<ApiKey> ValidateKeyAsync(string keyHash);

// Track usage
Task RecordKeyUsageAsync(long apiKeyId, DateTime usedAt);

// Rotate key
Task<(ApiKey OldKey, string NewKeyValue)> RotateKeyAsync(long apiKeyId, long userId);

// Check rate limits
Task<bool> CheckRateLimitAsync(long apiKeyId, int requestsPerMinute);
```

#### 1.4 API Documentation

**Swagger/OpenAPI spec for POST /api/leads**

```yaml
/api/leads:
  post:
    summary: Create lead from external system
    description: Accept a lead from an external source using API key
    security:
      - ApiKeyAuth: []
    requestBody:
      required: true
      content:
        application/json:
          schema:
            $ref: '#/components/schemas/CreateLeadApiDto'
    responses:
      '201':
        description: Lead created successfully
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/LeadResponseDto'
      '400':
        description: Validation error
      '401':
        description: Invalid API key
      '429':
        description: Rate limit exceeded
```

---

### Component 2: Webhook Event Firing

**Scope**: Send real-time events to configured webhooks

#### 2.1 Webhook Event Types

```csharp
public static class WebhookEventTypes
{
    public const string LeadAcquired = "LeadAcquired";
    public const string LeadImported = "LeadImported";
    public const string StageChanged = "StageChanged";
    public const string TaskCompleted = "TaskCompleted";
    public const string CampaignStatusChanged = "CampaignStatusChanged";
    public const string NoteAdded = "NoteAdded";
}
```

#### 2.2 Webhook Firing Service

**Enhancement to IWebhookService**:

```csharp
// Fire event to all matching webhooks
Task<List<WebhookLog>> FireWebhookAsync(
    long? agencyId,
    string eventType,
    object payload
);

// Fire with retry logic
Task<bool> FireWithRetryAsync(
    long webhookId,
    string eventType,
    object payload,
    int maxRetries = 3
);

// Get webhook execution history
Task<List<WebhookLog>> GetWebhookLogsAsync(
    long webhookId,
    int days = 30,
    string status = null  // Success/Failed
);
```

#### 2.3 Webhook Payload Structure

```json
{
  "event": "LeadAcquired",
  "timestamp": "2026-04-23T10:30:00Z",
  "leadId": 12345,
  "lead": {
    "firstName": "John",
    "lastName": "Doe",
    "email": "john@example.com",
    "phone": "555-1234",
    "company": "Acme Corp",
    "source": "Facebook Ads"
  },
  "agency": {
    "agencyId": 1,
    "agencyName": "Elite Agency"
  },
  "metadata": {
    "retryCount": 0,
    "signature": "sha256=..."  // HMAC-SHA256
  }
}
```

#### 2.4 Retry Logic

**Strategy**: Exponential backoff with max 5 retries
- Retry 1: 1 minute
- Retry 2: 5 minutes
- Retry 3: 30 minutes
- Retry 4: 2 hours
- Retry 5: 24 hours

**Conditions**:
- Retry on network timeout
- Retry on 5xx response codes
- Don't retry on 4xx (validation error)
- Don't retry on 401/403 (auth error)

---

### Component 3: Enhanced CSV Import

**Scope**: Add preview, async processing, duplicate detection

#### 3.1 Import Preview Endpoint

**Endpoint**: `POST /api/import/preview`

```csharp
[HttpPost("preview")]
public async Task<IActionResult> PreviewImport(IFormFile file)
{
    // Parse CSV
    var rows = await _importService.ParseCsvAsync(file);
    
    // Return first 10 rows with validation results
    return Ok(new
    {
        success = true,
        data = new
        {
            totalRows = rows.Count,
            previewRows = rows.Take(10).Select(r => new
            {
                row = r,
                isValid = ValidateRow(r),
                errors = GetRowErrors(r)
            }),
            estimatedDuration = EstimateImportTime(rows.Count),
            columnHeaders = GetHeaders(file)
        }
    });
}
```

#### 3.2 Duplicate Detection

**Add to ImportService**:

```csharp
// Check for duplicates
Task<List<(int RowNumber, string Reason)>> DetectDuplicatesAsync(
    List<Dictionary<string, string>> records,
    long agencyId,
    DuplicateCheckOptions options
);

// Options
public class DuplicateCheckOptions
{
    public bool CheckEmail { get; set; } = true;
    public bool CheckPhone { get; set; } = false;
    public bool CheckExistingLeads { get; set; } = true;
    public bool CheckImportedRows { get; set; } = true;  // Within same import
}
```

#### 3.3 Async Import (Background Job)

**Add to ImportService**:

```csharp
// Start async import
Task<ImportJobDto> StartAsyncImportAsync(
    long? agencyId,
    long userId,
    IFormFile file,
    long? columnMapId,
    ImportOptions options
);

// Get async import status
Task<ImportJobStatusDto> GetAsyncImportStatusAsync(long jobId);

// Poll import progress
Task<ImportProgressDto> GetImportProgressAsync(long jobId);
```

**ImportJobStatusDto**:

```csharp
public class ImportJobStatusDto
{
    public long JobId { get; set; }
    public string Status { get; set; }  // Queued/Processing/Completed/Failed
    public int TotalRows { get; set; }
    public int ProcessedRows { get; set; }
    public int SuccessfulRows { get; set; }
    public int FailedRows { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<string> Errors { get; set; }
    public double PercentComplete { get; set; }
    public string EstimatedTimeRemaining { get; set; }
}
```

---

### Component 4: Source Mapping Enhancements

**Scope**: Auto-tag and route leads by source

#### 4.1 Source Auto-Tagging

When a lead is imported or created via API, automatically:
1. Check SourceMapping table for matching source
2. Apply source label to lead
3. Tag API key or webhook with source

#### 4.2 Smart Source Detection

```csharp
// Auto-detect source from input
Task<string> DetectSourceAsync(
    Dictionary<string, string> record,
    string apiKeyName,
    string webhookName
);

// Map custom field to source
public class SourceDetectionRule
{
    public string FieldName { get; set; }  // e.g., "utm_source"
    public string FieldValue { get; set; } // e.g., "facebook"
    public string SourceLabel { get; set; } // e.g., "Facebook Ads"
}
```

---

### Component 5: Integration & Optimization

#### 5.1 Rate Limiting

**Add middleware** for API key rate limiting:

```csharp
// Per API key:
// - 100 requests/minute for POST /api/leads
// - 1000 requests/minute for GET endpoints
// - Webhook firing: 10k events/hour per agency

app.UseRateLimitMiddleware(options =>
{
    options.Rules = new[]
    {
        new RateLimitRule 
        { 
            Endpoint = "POST /api/leads",
            RequestsPerMinute = 100,
            KeyExtractor = ctx => ctx.Request.Headers["X-API-Key"]
        }
    };
});
```

#### 5.2 Database Optimization

**Indexes to add**:
```sql
-- API Key lookups
CREATE INDEX IX_ApiKey_KeyHash ON ApiKeys(KeyHash);
CREATE INDEX IX_ApiKey_AgencyUser ON ApiKeys(AgencyId, UserId);

-- Webhook lookups
CREATE INDEX IX_WebhookConfig_AgencyEvent ON WebhookConfigs(AgencyId, EventTypes);

-- Import performance
CREATE INDEX IX_ImportLog_AgencyUser ON ImportLog(AgencyId, UserId, ImportTime DESC);

-- Lead creation
CREATE INDEX IX_Leads_AgencyEmail ON Leads(AgencyId, Email);
```

#### 5.3 Caching Strategy

**Redis/In-memory cache**:
- Cache API key validation (5 minutes TTL)
- Cache webhook configurations (1 hour TTL)
- Cache source mappings (1 hour TTL)

---

## Implementation Phases

### Phase G1: API Inbound Integration (Week 1)

**Tasks**:
1. [ ] Create LeadsApiController with POST /api/leads endpoint
2. [ ] Implement API key validation and tracking
3. [ ] Add rate limiting middleware
4. [ ] Create integration tests for API endpoint
5. [ ] Document API with Swagger/OpenAPI
6. [ ] Test with external system simulator

**Deliverables**:
- Working API endpoint accepting leads
- API documentation
- Rate limiting working
- 95%+ test coverage

### Phase G2: Webhook Firing (Week 1-2)

**Tasks**:
1. [ ] Implement webhook firing service with retry logic
2. [ ] Add event payload structure
3. [ ] Implement HMAC-SHA256 signing
4. [ ] Add webhook log storage and retrieval
5. [ ] Create webhook testing UI
6. [ ] Implement exponential backoff retry

**Deliverables**:
- Webhooks firing to configured endpoints
- Retry logic working
- Webhook logs visible in UI
- Test webhook feature working

### Phase G3: Enhanced CSV Import (Week 2)

**Tasks**:
1. [ ] Add CSV preview endpoint
2. [ ] Implement duplicate detection
3. [ ] Add async import with background jobs
4. [ ] Implement progress tracking
5. [ ] Add estimated time calculations
6. [ ] Update frontend UI for preview and progress

**Deliverables**:
- Preview endpoint working
- Duplicate detection enabled
- Async import with progress tracking
- Updated import UI

### Phase G4: Source Mapping & Optimization (Week 2-3)

**Tasks**:
1. [ ] Enhance SourceMapping service for auto-tagging
2. [ ] Add smart source detection
3. [ ] Implement database optimizations (indexes)
4. [ ] Add caching layer
5. [ ] Performance testing and tuning
6. [ ] Load testing with 100k+ leads

**Deliverables**:
- Auto-source-tagging working
- Database queries optimized
- Caching layer implemented
- Performance benchmarks met

---

## Success Criteria

| Criterion | Target | Metric |
|-----------|--------|--------|
| API Endpoint Success Rate | 99.9% | Monitoring dashboard |
| Webhook Delivery Rate | 99% | WebhookLog analysis |
| CSV Import Performance | < 10 mins for 100k rows | Benchmark test |
| API Response Time | < 500ms p95 | APM monitoring |
| Duplicate Detection Accuracy | 99.5% | Test data validation |
| Rate Limiting Effectiveness | 100% | DDoS simulation test |
| Webhook Retry Success | 95% | Log analysis |

---

## UI/UX Enhancements

### Enhanced Bulk Import Screen

```
┌─────────────────────────────────────────┐
│ Bulk Import Hub                         │
├─────────────────────────────────────────┤
│                                         │
│ 📁 Upload CSV                          │
│ [Choose file] or Drag & Drop           │
│                                         │
│ ┌─ Preview (NEW) ─────────────────────┐│
│ │ Total Rows: 1000                    ││
│ │ Estimated Time: 2 minutes           ││
│ │ Estimated Cost: 10 credits          ││
│ │                                     ││
│ │ ┌─ First 10 Rows Preview ─────────┐││
│ │ │ John | Doe | john@... | ✓      │││
│ │ │ Jane | Smith | jane@.. | ✓      │││
│ │ │ [No name] | - | test@.. | ✗ err │││
│ │ └─────────────────────────────────┘││
│ │                                     ││
│ │ ⚠️ Duplicates Found: 5             ││
│ │ • john@example.com (row 15)        ││
│ │ • jane@example.com (row 32)        ││
│ │                                     ││
│ │ [Cancel] [Import as-is] [Remove Dups]
│ └─────────────────────────────────────┘│
│                                         │
│ ┌─ Progress (During Import) ─────────┐│
│ │ Status: Processing (245 / 1000)    ││
│ │ ████████░░░░░░░░░░░░ 24%           ││
│ │ Time Elapsed: 30 sec                ││
│ │ Est. Time Remaining: 90 sec         ││
│ │ Speed: ~4 rows/sec                  ││
│ │                                     ││
│ │ ✓ Successful: 240                  ││
│ │ ✗ Failed: 5                         ││
│ │                                     ││
│ │ [Cancel]                            ││
│ └─────────────────────────────────────┘│
│                                         │
│ Recent Imports                         │
│ ┌─────────────────────────────────────┐│
│ │ Date       │ File    │ Rows │ Status│
│ │ Today 2pm  │ Q2.csv  │ 100  │ ✓    │
│ │ Today 1pm  │ Q1.csv  │ 50   │ ⚠ 3✗ │
│ └─────────────────────────────────────┘│
└─────────────────────────────────────────┘
```

### New API Configuration Screen

```
┌──────────────────────────────────────────┐
│ API Configuration                        │
├──────────────────────────────────────────┤
│                                          │
│ 🔑 API Keys                             │
│ ┌──────────────────────────────────────┐│
│ │ Key Name     │ Prefix  │ Last Used    │
│ │ Facebook Ads │ ****a1b2│ Today 3:45pm │
│ │ Google Ads   │ ****c3d4│ Yesterday    │
│ │ Custom App   │ ****e5f6│ Never        │
│ │ [+ New Key]                          │
│ └──────────────────────────────────────┘│
│                                          │
│ 📊 API Usage (This Month)               │
│ ┌──────────────────────────────────────┐│
│ │ Total Calls: 45,230                  │
│ │ Avg Response: 245ms                  │
│ │ Error Rate: 0.2%                     │
│ │ Rate Limits Hit: 0                   │
│ └──────────────────────────────────────┘│
│                                          │
│ 📜 API Documentation                   │
│ [View OpenAPI Spec] [Copy Example Code]│
│                                          │
└──────────────────────────────────────────┘
```

---

## Testing Strategy

### Unit Tests

```csharp
[TestClass]
public class ApiKeyServiceTests
{
    [TestMethod]
    public async Task ValidateKeyAsync_WithValidKey_ReturnsKey()
    {
        // Arrange
        var keyHash = "abc123";
        var mockRepo = new Mock<IRepository<ApiKey>>();
        mockRepo.Setup(r => r.FindAsync(It.IsAny<Expression<Func<ApiKey, bool>>>()))
            .ReturnsAsync(new ApiKey { KeyHash = keyHash, IsActive = true });
        
        // Act
        var service = new ApiKeyService(mockRepo.Object, null);
        var result = await service.ValidateKeyAsync(keyHash);
        
        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(keyHash, result.KeyHash);
    }
}
```

### Integration Tests

```csharp
[TestClass]
public class LeadsApiControllerTests
{
    private TestWebApplicationFactory _factory;
    
    [TestInitialize]
    public void Setup()
    {
        _factory = new TestWebApplicationFactory();
    }
    
    [TestMethod]
    public async Task PostLead_WithValidApiKey_CreatesLead()
    {
        // Arrange
        var client = _factory.CreateClient();
        var apiKey = "test-key-12345";
        var dto = new CreateLeadApiDto
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "john@example.com"
        };
        
        // Act
        var response = await client.PostAsJsonAsync("/api/leads", dto, new HttpRequestMessage
        {
            Headers = { { "X-API-Key", apiKey } }
        });
        
        // Assert
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var content = await response.Content.ReadAsAsync<LeadResponseDto>();
        Assert.AreEqual("John", content.FirstName);
    }
}
```

### Performance Tests

```csharp
// Benchmark: Import 100k leads
[Benchmark]
public async Task ImportHundredKLeads()
{
    var csv = GenerateLargeCsv(100000);
    var service = new ImportService(/* deps */);
    await service.ImportCsvAsync(agencyId: 1, userId: 1, file: csv);
}

// Expected: < 10 minutes
// Target: 10k leads/minute = 166 leads/second
```

---

## Git Commit Strategy

```
Phase G commits:
├── feat: implement API inbound integration (POST /api/leads)
├── feat: add webhook event firing with retry logic
├── feat: enhance CSV import with preview and async processing
├── feat: implement duplicate detection for CSV imports
├── feat: add smart source mapping and auto-tagging
├── perf: optimize database queries with indexes
├── test: add integration tests for Phase G features
└── docs: update API documentation and user guides
```

---

## Dependencies & Prerequisites

- ✅ Phase F completed (CSV Import, Webhooks, API Keys, Source Mapping)
- Hangfire (for background jobs) - to be added to NuGet
- Redis (optional, for caching) - can use in-memory cache initially
- Performance monitoring tool (APM)

---

## Rollout Strategy

### Beta Phase (Internal Testing)
1. Deploy to staging environment
2. Internal team testing
3. Load testing
4. Security audit

### Soft Launch (Limited Users)
1. Enable for 10% of agencies
2. Monitor metrics closely
3. Collect feedback
4. Fix issues

### Full Launch
1. Enable for all agencies
2. Monitor 24/7
3. Be ready to rollback

---

## Success Metrics Dashboard

**Monitor**:
- API success rate (target: 99.9%)
- Webhook delivery rate (target: 99%)
- Average response time (target: < 500ms)
- Import processing speed (target: 10k/min)
- System uptime (target: 99.99%)
- Error rate (target: < 0.1%)

---

## Risk Mitigation

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|-----------|
| API key compromise | Medium | High | Rate limiting, key rotation, audit logs |
| Webhook delivery failure | Medium | Medium | Retry logic, fallback notifications |
| Performance degradation | Low | High | Load testing, caching, optimization |
| Duplicate leads | Medium | Medium | Detection, merge strategy |
| Data loss | Low | Critical | Transaction management, backups |

---

## Timeline

**Total Duration**: 2-3 weeks

- **Week 1**: API Inbound + Webhook Firing
- **Week 2**: Enhanced CSV Import + Optimization
- **Week 3**: Testing, Documentation, Deployment

---

## Handoff to Phase G

Phase F is complete and verified. Phase G is ready to begin immediately after:
1. Integration test approval ✅
2. Performance benchmarks ✅
3. Documentation complete ✅

**Next Steps**:
1. Review this Phase G plan
2. Approve implementation approach
3. Begin development
4. Execute 2-week sprint

---

**Generated**: April 23, 2026  
**Depends On**: Phase F (COMPLETE ✅)  
**Priority**: High  
**Status**: Ready to Start
