# Token Consumption Optimization Plan

**Date:** 2026-04-16  
**Status:** Implementation Ready  
**Scope:** Phase F Data Integration + 3rd Party API Feature  
**Goal:** Minimize Claude API token usage while maintaining feature richness and performance

---

## 1. Executive Summary

EliteLeads is building Phase F Data Integration with 3rd party API connectivity (bidirectional lead sync). Claude API will be used for intelligent data transformation, mapping, enrichment, and validation. Without optimization, token consumption could be substantial.

This plan provides:
- **Identified token consumption hot spots** in the data integration pipeline
- **5 optimization techniques** to reduce token usage by 60-80%
- **Architecture changes** to implement prompt caching, batching, and smart filtering
- **Monitoring and governance tools** to prevent regression
- **Implementation roadmap** (Phases 1-3)

---

## 2. Token Consumption Hot Spots (Phase F)

### 2.1 Current Operations (On-Demand User Triggers)

Based on Phase F spec, Claude API will be called for:

| Operation | Trigger | Current Cost | Optimization Target |
|-----------|---------|--------------|-------------------|
| CSV Column Mapping | User uploads CSV | Per-file: ~1-2K tokens | Cached profiles: <500 tokens |
| Lead Enrichment | Manual "Enrich" button | Per-lead: ~500-2K tokens | Batch + context reuse: <300 tokens |
| Webhook Payload Parsing | Manual validation | Per-webhook: ~2-5K tokens | Template-based: <1K tokens |
| API Data Transformation | Manual sync trigger | Per-record: ~1-3K tokens | Batch operations: <500 tokens |
| Duplicate Detection | Post-import validation | Per-batch: ~5-10K tokens | Deterministic hashing: <100 tokens |

**Total estimated usage per 100-lead import without optimization: 50,000-200,000 tokens**

### 2.2 Token Waste Sources

1. **Redundant Context** — Sending full lead schema/field definitions with every request
2. **Single-Record Processing** — Processing leads individually instead of batching
3. **Repeated Instructions** — Sending the same mapping rules/validation logic repeatedly
4. **No Caching** — Recalculating same transformations for similar data
5. **Verbose Prompts** — Including unnecessary examples, warnings, or explanations

---

## 3. Optimization Techniques (5-Tier Strategy)

### 3.1 Prompt Caching (40% reduction)

**Goal:** Cache system prompts, instruction sets, and schema definitions that repeat across API calls.

**Implementation:**
- Define stable "instruction templates" for each operation (mapping, enrichment, validation)
- Store schema definitions once, reference them by ID
- Use Anthropic SDK's prompt caching feature for messages > 1024 tokens

**Example Structure:**
```
Cached (not counted per request):
- Schema definition (fields, types, constraints)
- Data mapping instruction format
- Validation rules library
- Example transformations

Per-request (counted):
- Actual lead data to process
- User-specific mappings
- Current context
```

**Token savings:** ~40% per API call by caching 2-3K token instruction blocks

---

### 3.2 Batch Processing (50% reduction)

**Goal:** Process multiple records in a single API call instead of one-per-request.

**Implementation:**
- Group leads by operation type (enrichment, mapping, validation)
- Send 5-10 records per Claude API call instead of 1
- Use structured output (JSON) for consistent parsing
- Implement batch size limits based on total token budget

**Example:**
```json
{
  "operation": "enrich_leads",
  "records": [
    { "id": 1, "name": "John Doe", "email": "john@example.com" },
    { "id": 2, "name": "Jane Smith", "phone": "555-1234" }
    // ... up to 10 records
  ],
  "context": { "source": "facebook_ads", "campaign_id": 123 }
}
```

**Token savings:** ~50% reduction through consolidation

---

### 3.3 Smart Filtering (30% reduction)

**Goal:** Only call Claude API when necessary; skip deterministic operations.

**Implementation:**
- **Duplicate detection:** Use SHA-256 hash (not Claude) for exact matches
- **Simple mapping:** For straightforward field mappings, use pattern matching
- **Validation:** Pre-validate format/length locally before sending to Claude
- **Conditional enrichment:** Skip records that already have required fields
- **Threshold-based:** Only call Claude if confidence score < threshold

**Example Decision Tree:**
```
Does lead have email AND phone AND name?
  → Skip enrichment (not needed)
Does incoming CSV have exact EliteLeads column names?
  → Skip mapping (use 1-1 mapping, no Claude needed)
Is lead already in system (by email hash)?
  → Skip duplicate detection (deterministic check)
Otherwise:
  → Call Claude API
```

**Token savings:** ~30% by eliminating unnecessary calls

---

### 3.4 Reusable Extraction Templates (25% reduction)

**Goal:** Build templated prompts that can be parameterized without full rewrites.

**Implementation:**
- Create prompt templates with variable placeholders: `{schema}`, `{source_format}`, `{operation}`
- Store templates in database (`PromptTemplate` table)
- Pre-compile static portions into cached chunks
- Only swap dynamic values at request time

**Example Template:**
```
You are a lead data enrichment assistant.

{schema_definition}  // Cached
{validation_rules}   // Cached

Transform this lead data:
{lead_json}         // Per-request (unique)

Return enriched data following {output_format}  // Cached
```

**Token savings:** ~25% by avoiding prompt rewrites

---

### 3.5 Smart Retry + Circuit Breaker (20% reduction)

**Goal:** Avoid wasted retries and failed API calls; gracefully degrade.

**Implementation:**
- Implement exponential backoff with max 2 retries
- Circuit breaker: Fail-fast if token budget exceeded this month
- Graceful degradation: Return best-effort result if enrichment fails
- Cache failed requests to avoid repeating them
- Log all API calls with token count for monitoring

**Token savings:** ~20% by avoiding repeat/redundant calls

---

## 4. Architecture Components

### 4.1 New Services to Create

#### DataIntegrationService (Main Orchestrator)
- Routes operations to appropriate Claude API wrappers
- Implements batch processing logic
- Enforces token budget and rate limiting
- Returns both immediate results and queued async operations

#### ClaudeApiClientService (Wrapper)
- Encapsulates Anthropic SDK initialization
- Implements prompt caching
- Manages token counting and budgeting
- Handles retries and circuit breaking
- Logs all API usage

#### PromptTemplateService (Template Management)
- CRUD for reusable prompt templates
- Caching of frequently used templates
- Template versioning for A/B testing optimizations

#### TokenBudgetService (Monitoring)
- Tracks token usage per agency/user
- Enforces monthly budget limits
- Alerts when approaching limits
- Provides usage analytics

#### SmartFilteringService (Pre-Claude Logic)
- Deterministic duplicate detection (hash-based)
- Format validation and local enrichment
- Decides whether to call Claude or skip
- Caches results of previous calls

### 4.2 Database Schema Additions

```sql
-- Prompt templates (cache instruction sets)
CREATE TABLE PromptTemplate (
    TemplateId BIGINT PRIMARY KEY,
    AgencyId BIGINT,
    Name NVARCHAR(255),
    OperationType NVARCHAR(50),  -- "enrich", "map", "validate"
    TemplateJson NVARCHAR(MAX),  -- Parameterized template
    IsActive BIT,
    CreatedAt DATETIME,
    UpdatedAt DATETIME
);

-- Token usage tracking
CREATE TABLE TokenUsageLog (
    LogId BIGINT PRIMARY KEY,
    AgencyId BIGINT,
    UserId BIGINT,
    OperationType NVARCHAR(50),
    InputTokens INT,
    OutputTokens INT,
    CachedTokens INT,
    TotalCost DECIMAL(10, 4),
    Success BIT,
    CreatedAt DATETIME
);

-- Monthly token budget
CREATE TABLE TokenBudget (
    BudgetId BIGINT PRIMARY KEY,
    AgencyId BIGINT,
    UserId BIGINT,
    YearMonth INT,  -- 202604
    AllocatedTokens INT,
    UsedTokens INT,
    RemainingTokens INT,
    AlertThreshold INT,  -- 80% usage
    IsAlerted BIT,
    CreatedAt DATETIME
);

-- Cached API results (avoid re-processing)
CREATE TABLE ApiResultCache (
    CacheId BIGINT PRIMARY KEY,
    AgencyId BIGINT,
    InputHash NVARCHAR(64),  -- SHA-256 of input
    OperationType NVARCHAR(50),
    ResultJson NVARCHAR(MAX),
    CachedAt DATETIME,
    ExpiresAt DATETIME,
    HitCount INT
);
```

### 4.3 Configuration

```json
{
  "ClaudeApi": {
    "ApiKey": "${ANTHROPIC_API_KEY}",
    "Model": "claude-3-5-sonnet-20241022",
    "MaxTokensPerRequest": 4000,
    "PromptCachingEnabled": true,
    "MinCacheSize": 1024,
    "BatchSize": 10,
    "MaxRetriesPerRequest": 2
  },
  "TokenBudget": {
    "EnabledByDefault": true,
    "DefaultMonthlyTokens": 100000,
    "AlertAtPercentage": 80,
    "HardLimitEnforcementEnabled": false
  },
  "SmartFiltering": {
    "LocalDuplicateDetectionEnabled": true,
    "CacheResultsEnabled": true,
    "CacheExpirationMinutes": 1440
  }
}
```

---

## 5. Implementation Roadmap

### Phase 1: Foundation (Week 1)
**Goal:** Basic Claude API integration + token tracking

**Tasks:**
1. Add Anthropic SDK NuGet package
2. Create `ClaudeApiClientService` with basic error handling
3. Create `TokenBudgetService` for tracking usage
4. Add `TokenUsageLog` table and migrations
5. Create one test operation (CSV mapping) with Claude API
6. End-to-end test: Manual CSV upload → Claude mapping → Results

**Deliverable:** Working MVP with token counting

---

### Phase 2: Optimization (Week 2)
**Goal:** Implement 3 core optimization techniques

**Tasks:**
1. Implement prompt caching in `ClaudeApiClientService`
2. Create `PromptTemplateService` + database table
3. Implement batch processing for lead enrichment (5-10 records per call)
4. Create `SmartFilteringService` for deterministic operations
5. Add `ApiResultCache` table + caching layer
6. Performance testing: measure token reduction from batching + caching
7. Circuit breaker implementation for budget enforcement

**Deliverable:** 60% token reduction on enrichment operations

---

### Phase 3: Intelligence (Week 3)
**Goal:** Advanced optimization + monitoring

**Tasks:**
1. Implement template A/B testing framework
2. Create token usage analytics dashboard
3. Add monthly budget enforcement with alerts
4. Implement graceful degradation (partial results if token budget exceeded)
5. Create admin tool for prompt template management
6. Set up automated alerts for anomalies
7. Document all templates and best practices

**Deliverable:** Fully optimized system with governance and monitoring

---

## 6. Monitoring & Governance

### 6.1 Key Metrics to Track

- **Tokens per operation:** enrichment, mapping, validation, transformation
- **Cache hit rate:** percentage of requests served from cache
- **Batch efficiency:** tokens saved through batch processing
- **Cost per lead:** total API cost divided by leads processed
- **Budget utilization:** percentage of monthly tokens used

### 6.2 Alerting Rules

| Metric | Threshold | Action |
|--------|-----------|--------|
| Monthly usage | 80% | Send alert to admin |
| Monthly usage | 100% | Block new operations (graceful degradation) |
| Cache hit rate | <40% | Review prompt caching effectiveness |
| Cost per lead | >$0.10 | Investigate inefficiencies |
| API errors | >5% | Page on-call engineer |

### 6.3 Regular Reviews

- **Weekly:** Token usage trend analysis
- **Monthly:** Cost optimization retrospective
- **Quarterly:** Prompt template effectiveness review

---

## 7. Code Examples (Quick Reference)

### ClaudeApiClientService Pattern

```csharp
public class ClaudeApiClientService
{
    private readonly Anthropic _client;
    private readonly ITokenBudgetService _tokenBudget;
    private readonly IPromptTemplateService _templates;

    public async Task<T> ExecuteWithCachingAsync<T>(
        string operationType,
        string userInput,
        string? templateName = null)
    {
        // Check budget first
        if (!await _tokenBudget.HasRemainingBudgetAsync())
            throw new TokenBudgetExceededException();

        // Get cached template if available
        var template = templateName != null 
            ? await _templates.GetTemplateAsync(templateName)
            : null;

        // Build message with cache_control
        var messages = new[]
        {
            new Message
            {
                Role = "user",
                Content = BuildPromptWithTemplate(template, userInput)
            }
        };

        var response = await _client.Messages.CreateAsync(
            model: "claude-3-5-sonnet-20241022",
            maxTokens: 2000,
            messages: messages,
            extraHeaders: new Dictionary<string, string>
            {
                ["anthropic-beta"] = "prompt-caching-2024-07-16"
            }
        );

        // Log usage
        await _tokenBudget.LogUsageAsync(new()
        {
            OperationType = operationType,
            InputTokens = response.Usage.InputTokens,
            OutputTokens = response.Usage.OutputTokens,
            CachedTokens = response.Usage.CacheCreationInputTokens
        });

        return JsonConvert.DeserializeObject<T>(response.Content[0].Text)!;
    }
}
```

### Batch Processing Pattern

```csharp
public async Task<List<EnrichedLeadDto>> EnrichLeadsInBatchAsync(
    List<LeadDto> leads,
    int batchSize = 10)
{
    var enriched = new List<EnrichedLeadDto>();

    for (int i = 0; i < leads.Count; i += batchSize)
    {
        var batch = leads.Skip(i).Take(batchSize).ToList();
        
        var enrichedBatch = await _claudeService.ExecuteWithCachingAsync<List<EnrichedLeadDto>>(
            operationType: "enrich_batch",
            userInput: JsonConvert.SerializeObject(batch),
            templateName: "lead_enrichment"
        );

        enriched.AddRange(enrichedBatch);
    }

    return enriched;
}
```

### Smart Filtering Pattern

```csharp
public async Task<(bool ShouldEnrichViaAPI, string Reason)> ShouldCallClaudeAsync(LeadDto lead)
{
    // Check if already fully enriched
    if (!string.IsNullOrEmpty(lead.EnrichedProfile))
        return (false, "Already enriched");

    // Check cache for identical input
    var cacheKey = ComputeSha256(lead);
    if (await _cache.ExistsAsync(cacheKey))
        return (false, "Found in cache");

    // Check if all required fields present
    if (HasRequiredFields(lead))
        return (false, "Required fields present");

    // Check token budget
    if (!await _budget.HasBudgetAsync())
        return (false, "Token budget exhausted");

    return (true, "Needs enrichment");
}
```

---

## 8. Success Criteria

- ✅ **60-80% token reduction** on data integration operations
- ✅ **<$0.05 per enriched lead** (vs. $0.20-0.50 without optimization)
- ✅ **>70% cache hit rate** after 2 weeks of usage
- ✅ **Zero performance regression** (API latency <2s per operation)
- ✅ **100% budget compliance** (no unexpected overspends)
- ✅ **Full monitoring dashboard** with alerts

---

## 9. Risk Mitigation

| Risk | Mitigation |
|------|-----------|
| Cache invalidation issues | Version templates; implement cache expiry; manual clear option |
| Prompt caching API changes | Wrap in abstraction; follow Anthropic updates |
| Batch size too large | Start with 5, measure latency, increment carefully |
| Over-aggressive filtering | Start permissive (always call Claude), tighten over time |
| Budget exhaustion | Hard limit enforcement + graceful degradation |

---

## 10. Dependencies & Prerequisites

- Anthropic SDK for .NET (System.ClientModel 1.x)
- Entity Framework migrations
- Redis (optional, for distributed caching)
- Monitoring: Application Insights or similar

---

## 11. Next Steps

1. **Review this plan** — Confirm optimization techniques align with your goals
2. **Approve architecture** — Confirm service structure and DB schema
3. **Begin Phase 1** — Implement basic Claude API + token tracking
4. **Measure baseline** — Establish current token usage before optimizations
5. **Phase 2-3** — Implement optimizations incrementally

