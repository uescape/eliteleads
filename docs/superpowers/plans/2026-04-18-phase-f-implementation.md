# Phase F Data Integration — Implementation Plan

> **For agentic workers:** Use superpowers:subagent-driven-development to implement task-by-task.

**Goal:** Build 5 integrated data integration screens: API Configuration, Webhook Monitor, Bulk Import, Source Mapping, and generic API Connector with field mapping, preview, and rate-limited fetching.

**Architecture:** Backend services wrap existing Phase F.1-F.2 services + add API connector logic. DataIntegrationService acts as facade. ApiRateLimitService enforces fetch quotas. Frontend components are PrimeNG-based with separate service layer for HTTP calls.

**Tech Stack:** ASP.NET Core Web API, Entity Framework Core, Angular 18+, PrimeNG, TypeScript, RxJS

---

## Task 1: Create DTOs (Backend)

**Files:**
- Create: `EliteLeads.Application/DTOs/DataIntegrationDtos.cs`

- [ ] **Step 1: Write DTO file with all request/response types**

```csharp
namespace EliteLeads.Application.DTOs;

// Existing from Phase F.1 (copy from spec as placeholders)
public class ApiKeyResponseDto
{
    public long ApiKeyId { get; set; }
    public string KeyName { get; set; }
    public string KeyPrefix { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}

public class ApiKeyCreatedDto : ApiKeyResponseDto
{
    public string FullKey { get; set; }
}

public class OutboundCredentialDto
{
    public long CredentialId { get; set; }
    public string ServiceName { get; set; }
    public string MaskedValue { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertOutboundCredentialDto
{
    public long? CredentialId { get; set; }
    public string ServiceName { get; set; }
    public string CredentialValue { get; set; }
    public bool IsActive { get; set; }
}

public class WebhookConfigDto
{
    public long WebhookId { get; set; }
    public string Url { get; set; }
    public string[] EventTypes { get; set; }
    public bool HasSecret { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertWebhookConfigDto
{
    public long? WebhookId { get; set; }
    public string Url { get; set; }
    public string[] EventTypes { get; set; }
    public string? Secret { get; set; }
    public bool IsActive { get; set; }
}

public class WebhookLogDto
{
    public long LogId { get; set; }
    public string Direction { get; set; }
    public string EventType { get; set; }
    public string Payload { get; set; }
    public int? StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SourceMappingDto
{
    public long MappingId { get; set; }
    public string MappingType { get; set; }
    public string Name { get; set; }
    public long? TargetId { get; set; }
    public string ConfigJson { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertSourceMappingDto
{
    public long? MappingId { get; set; }
    public string MappingType { get; set; }
    public string Name { get; set; }
    public long? TargetId { get; set; }
    public string ConfigJson { get; set; }
}

public class ImportLogDto
{
    public long ImportId { get; set; }
    public string FileName { get; set; }
    public DateTime ImportTime { get; set; }
    public int? TotalRecords { get; set; }
    public int? FailedRecords { get; set; }
}

public class ImportResultDto
{
    public int TotalRows { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public long ImportId { get; set; }
}

// NEW for API Connector
public class ApiConnectorDto
{
    public long ConnectorId { get; set; }
    public string Name { get; set; }
    public string Url { get; set; }
    public string Method { get; set; }
    public string AuthType { get; set; }
    public string MaskedCredential { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertApiConnectorDto
{
    public long? ConnectorId { get; set; }
    public string Name { get; set; }
    public string Url { get; set; }
    public string Method { get; set; }
    public string AuthType { get; set; }
    public string? CredentialValue { get; set; }
    public string? HeadersJson { get; set; }
    public bool IsActive { get; set; }
}

public class ApiConnectorTestResponseDto
{
    public bool Success { get; set; }
    public Dictionary<string, object>? SampleData { get; set; }
    public string? ErrorMessage { get; set; }
}

public class ApiConnectorMappingDto
{
    public long MappingId { get; set; }
    public Dictionary<string, string> MappingJson { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertApiConnectorMappingDto
{
    public Dictionary<string, string> MappingJson { get; set; }
}

public class FetchPreviewDto
{
    public List<TransformedLeadDto> Rows { get; set; }
    public int TotalCount { get; set; }
}

public class TransformedLeadDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Company { get; set; }
    public string? Notes { get; set; }
    public string? SourceLabel { get; set; }
}

public class FetchQuotaDto
{
    public int DailyUsed { get; set; }
    public int DailyLimit { get; set; }
    public int WeeklyUsed { get; set; }
    public int WeeklyLimit { get; set; }
    public int MonthlyUsed { get; set; }
    public int MonthlyLimit { get; set; }
    public bool CanFetch { get; set; }
    public string NextResetDay { get; set; }
}

public class FetchLogDto
{
    public long LogId { get; set; }
    public string ConnectorName { get; set; }
    public int RecordsFetched { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime FetchedAt { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
```

- [ ] **Step 2: Commit**

```bash
git add EliteLeads.Application/DTOs/DataIntegrationDtos.cs
git commit -m "feat: add Phase F DTO definitions for data integration"
```

---

## Task 2: Create ApiRateLimitService

**Files:**
- Create: `EliteLeads.Application/Services/ApiRateLimitService.cs`
- Create: `EliteLeads.Application/Services/IApiRateLimitService.cs`

- [ ] **Step 1: Create interface**

```csharp
namespace EliteLeads.Application.Services;

public interface IApiRateLimitService
{
    Task<(bool CanFetch, string Message)> CanFetchAsync(long? agencyId, long connectorId);
    Task IncrementFetchCountAsync(long? agencyId, long connectorId, int recordCount);
    Task<FetchQuotaDto> GetRemainingQuotaAsync(long? agencyId, long connectorId);
    Task<PagedResult<FetchLogDto>> GetFetchHistoryAsync(long? agencyId, int page, int pageSize);
}
```

- [ ] **Step 2: Implement service**

```csharp
namespace EliteLeads.Application.Services;

using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using EliteLeads.Application.DTOs;
using Microsoft.EntityFrameworkCore;

public class ApiRateLimitService : IApiRateLimitService
{
    private readonly EliteLeadsDbContext _context;
    private const int DefaultDailyLimit = 10;
    private const int DefaultWeeklyLimit = 50;
    private const int DefaultMonthlyLimit = 200;

    public ApiRateLimitService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<(bool CanFetch, string Message)> CanFetchAsync(long? agencyId, long connectorId)
    {
        var config = await _context.Set<FetchRateLimitConfig>()
            .FirstOrDefaultAsync(c => c.AgencyId == agencyId) 
            ?? new FetchRateLimitConfig 
            { 
                FetchesPerDay = DefaultDailyLimit,
                FetchesPerWeek = DefaultWeeklyLimit,
                FetchesPerMonth = DefaultMonthlyLimit
            };

        var now = DateTime.UtcNow;
        var today = now.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var dailyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= today)
            .CountAsync();

        var weeklyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= weekStart)
            .CountAsync();

        var monthlyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= monthStart)
            .CountAsync();

        if (config.FetchesPerDay > 0 && dailyUsed >= config.FetchesPerDay)
            return (false, $"Daily limit reached ({dailyUsed} of {config.FetchesPerDay} used). Resets tomorrow.");

        if (config.FetchesPerWeek > 0 && weeklyUsed >= config.FetchesPerWeek)
        {
            var nextMonday = weekStart.AddDays(7);
            return (false, $"Weekly limit reached ({weeklyUsed} of {config.FetchesPerWeek} used). Resets {nextMonday:MMM d}.");
        }

        if (config.FetchesPerMonth > 0 && monthlyUsed >= config.FetchesPerMonth)
        {
            var nextMonth = monthStart.AddMonths(1);
            return (false, $"Monthly limit reached ({monthlyUsed} of {config.FetchesPerMonth} used). Resets {nextMonth:MMM 1}.");
        }

        return (true, "");
    }

    public async Task IncrementFetchCountAsync(long? agencyId, long connectorId, int recordCount)
    {
        var log = new FetchLog
        {
            AgencyId = agencyId,
            ConnectorId = connectorId,
            UserId = 0, // Will be set by controller
            RecordsFetched = recordCount,
            Success = true,
            FetchedAt = DateTime.UtcNow
        };

        _context.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<FetchQuotaDto> GetRemainingQuotaAsync(long? agencyId, long connectorId)
    {
        var config = await _context.Set<FetchRateLimitConfig>()
            .FirstOrDefaultAsync(c => c.AgencyId == agencyId)
            ?? new FetchRateLimitConfig
            {
                FetchesPerDay = DefaultDailyLimit,
                FetchesPerWeek = DefaultWeeklyLimit,
                FetchesPerMonth = DefaultMonthlyLimit
            };

        var now = DateTime.UtcNow;
        var today = now.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var dailyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= today)
            .CountAsync();

        var weeklyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= weekStart)
            .CountAsync();

        var monthlyUsed = await _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId && l.ConnectorId == connectorId && l.FetchedAt >= monthStart)
            .CountAsync();

        return new FetchQuotaDto
        {
            DailyUsed = dailyUsed,
            DailyLimit = config.FetchesPerDay,
            WeeklyUsed = weeklyUsed,
            WeeklyLimit = config.FetchesPerWeek,
            MonthlyUsed = monthlyUsed,
            MonthlyLimit = config.FetchesPerMonth,
            CanFetch = (config.FetchesPerDay == 0 || dailyUsed < config.FetchesPerDay) &&
                       (config.FetchesPerWeek == 0 || weeklyUsed < config.FetchesPerWeek) &&
                       (config.FetchesPerMonth == 0 || monthlyUsed < config.FetchesPerMonth),
            NextResetDay = weekStart.AddDays(7).ToString("MMM d")
        };
    }

    public async Task<PagedResult<FetchLogDto>> GetFetchHistoryAsync(long? agencyId, int page, int pageSize)
    {
        var query = _context.Set<FetchLog>()
            .Where(l => l.AgencyId == agencyId)
            .OrderByDescending(l => l.FetchedAt);

        var totalCount = await query.CountAsync();
        var logs = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new FetchLogDto
            {
                LogId = l.LogId,
                ConnectorName = l.Connector.Name,
                RecordsFetched = l.RecordsFetched,
                Success = l.Success,
                ErrorMessage = l.ErrorMessage,
                FetchedAt = l.FetchedAt
            })
            .ToListAsync();

        return new PagedResult<FetchLogDto>
        {
            Items = logs,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
```

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Application/Services/IApiRateLimitService.cs EliteLeads.Application/Services/ApiRateLimitService.cs
git commit -m "feat: implement ApiRateLimitService for fetch quota enforcement"
```

---

## Task 3-6: Controllers & DI Registration

**Files:**
- Create: `EliteLeads.API/Controllers/DataIntegrationController.cs`
- Create: `EliteLeads.API/Controllers/ImportController.cs`
- Modify: `EliteLeads.API/Program.cs` (DI registration)

### Task 3a: DataIntegrationController

- [ ] **Step 1: Create controller with API connector endpoints**

```csharp
using Microsoft.AspNetCore.Mvc;
using EliteLeads.Application.Services;
using EliteLeads.Application.DTOs;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/data-integration")]
[Authorize]
public class DataIntegrationController : ControllerBase
{
    private readonly IDataIntegrationService _dataIntegrationService;
    private readonly IApiRateLimitService _rateLimitService;
    private readonly IUserService _userService;

    public DataIntegrationController(
        IDataIntegrationService dataIntegrationService,
        IApiRateLimitService rateLimitService,
        IUserService userService)
    {
        _dataIntegrationService = dataIntegrationService;
        _rateLimitService = rateLimitService;
        _userService = userService;
    }

    // API Connector endpoints
    [HttpGet("api-connectors")]
    public async Task<IActionResult> GetApiConnectors()
    {
        var userId = User.GetUserId();
        var connectors = await _dataIntegrationService.GetApiConnectorsAsync(userId);
        return Ok(new { success = true, data = connectors });
    }

    [HttpPost("api-connectors")]
    public async Task<IActionResult> CreateApiConnector([FromBody] UpsertApiConnectorDto dto)
    {
        var userId = User.GetUserId();
        var result = await _dataIntegrationService.CreateApiConnectorAsync(userId, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpPut("api-connectors/{id}")]
    public async Task<IActionResult> UpdateApiConnector(long id, [FromBody] UpsertApiConnectorDto dto)
    {
        var userId = User.GetUserId();
        var result = await _dataIntegrationService.UpdateApiConnectorAsync(userId, id, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpDelete("api-connectors/{id}")]
    public async Task<IActionResult> DeleteApiConnector(long id)
    {
        var userId = User.GetUserId();
        await _dataIntegrationService.DeleteApiConnectorAsync(userId, id);
        return Ok(new { success = true, message = "Connector deleted" });
    }

    [HttpPost("api-connectors/test")]
    public async Task<IActionResult> TestApiConnector([FromBody] UpsertApiConnectorDto dto)
    {
        var userId = User.GetUserId();
        var result = await _dataIntegrationService.TestApiConnectorAsync(userId, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("api-connectors/{id}/mapping")]
    public async Task<IActionResult> GetApiMapping(long id)
    {
        var userId = User.GetUserId();
        var mapping = await _dataIntegrationService.GetApiMappingAsync(userId, id);
        return Ok(new { success = true, data = mapping });
    }

    [HttpPost("api-connectors/{id}/mapping")]
    public async Task<IActionResult> SaveApiMapping(long id, [FromBody] UpsertApiConnectorMappingDto dto)
    {
        var userId = User.GetUserId();
        var result = await _dataIntegrationService.SaveApiMappingAsync(userId, id, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("api-connectors/{id}/fetch")]
    public async Task<IActionResult> FetchFromConnector(long id)
    {
        var userId = User.GetUserId();
        var agencyId = await _userService.ResolveAgencyIdAsync(userId);
        
        var (canFetch, message) = await _rateLimitService.CanFetchAsync(agencyId, id);
        if (!canFetch)
            return StatusCode(429, new { success = false, message });

        var result = await _dataIntegrationService.FetchFromConnectorAsync(userId, id);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("api-connectors/{id}/save-fetch")]
    public async Task<IActionResult> SaveFetchedData(long id, [FromBody] FetchPreviewDto preview)
    {
        var userId = User.GetUserId();
        var result = await _dataIntegrationService.SaveFetchedDataAsync(userId, id, preview.Rows);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("fetch-logs")]
    public async Task<IActionResult> GetFetchLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var userId = User.GetUserId();
        var agencyId = await _userService.ResolveAgencyIdAsync(userId);
        var logs = await _rateLimitService.GetFetchHistoryAsync(agencyId, page, pageSize);
        return Ok(new { success = true, data = logs });
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add EliteLeads.API/Controllers/DataIntegrationController.cs
git commit -m "feat: add DataIntegrationController with API connector endpoints"
```

### Task 3b: ImportController

- [ ] **Step 1: Create import controller**

```csharp
using Microsoft.AspNetCore.Mvc;
using EliteLeads.Application.Services;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/import")]
[Authorize]
public class ImportController : ControllerBase
{
    private readonly IImportService _importService;

    public ImportController(IImportService importService)
    {
        _importService = importService;
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetImportHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var userId = User.GetUserId();
        var history = await _importService.GetImportHistoryAsync(userId, page, pageSize);
        return Ok(new { success = true, data = history });
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadCsv(IFormFile file, [FromQuery] long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file provided" });

        var userId = User.GetUserId();
        var result = await _importService.ImportCsvAsync(userId, file, columnMapId);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryImport(long id)
    {
        var userId = User.GetUserId();
        var result = await _importService.RetryImportAsync(userId, id);
        return Ok(new { success = true, data = result });
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add EliteLeads.API/Controllers/ImportController.cs
git commit -m "feat: add ImportController for CSV upload and retry"
```

### Task 3c: DI Registration

- [ ] **Step 1: Add service registrations to Program.cs**

Find the section where other services are registered (e.g., `AddScoped<ILeadService, LeadService>`) and add:

```csharp
builder.Services.AddScoped<IDataIntegrationService, DataIntegrationService>();
builder.Services.AddScoped<IApiRateLimitService, ApiRateLimitService>();
builder.Services.AddScoped<IImportService, ImportService>();
```

- [ ] **Step 2: Verify compilation**

```bash
cd EliteLeads.API
dotnet build
```

Expected: BUILD SUCCESS

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.API/Program.cs
git commit -m "feat: register DataIntegration and Import services in DI"
```

---

## Task 7: Frontend Models (data-integration.model.ts)

**Files:**
- Create: `frontend/eliteleads-ui/src/app/core/models/data-integration.model.ts`

- [ ] **Step 1: Create model file with all DTOs**

```typescript
export interface ApiKeyResponseDto {
  apiKeyId: number;
  keyName: string;
  keyPrefix: string;
  isActive: boolean;
  createdAt: string;
  lastUsedAt: string | null;
}

export interface ApiKeyCreatedDto extends ApiKeyResponseDto {
  fullKey: string;
}

export interface OutboundCredentialDto {
  credentialId: number;
  serviceName: string;
  maskedValue: string;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertOutboundCredentialDto {
  credentialId?: number;
  serviceName: string;
  credentialValue: string;
  isActive: boolean;
}

export interface WebhookConfigDto {
  webhookId: number;
  url: string;
  eventTypes: string[];
  hasSecret: boolean;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertWebhookConfigDto {
  webhookId?: number;
  url: string;
  eventTypes: string[];
  secret?: string;
  isActive: boolean;
}

export interface WebhookLogDto {
  logId: number;
  direction: string;
  eventType: string;
  statusCode: number | null;
  isSuccess: boolean;
  createdAt: string;
  payload: string;
}

export interface SourceMappingDto {
  mappingId: number;
  mappingType: string;
  name: string;
  targetId: number | null;
  configJson: string;
  createdAt: string;
}

export interface UpsertSourceMappingDto {
  mappingId?: number;
  mappingType: string;
  name: string;
  targetId?: number;
  configJson: string;
}

export interface ImportLogDto {
  importId: number;
  fileName: string;
  importTime: string;
  totalRecords: number | null;
  failedRecords: number | null;
}

export interface ImportResultDto {
  totalRows: number;
  succeeded: number;
  failed: number;
  importId: number;
}

export interface ApiConnectorDto {
  connectorId: number;
  name: string;
  url: string;
  method: string;
  authType: string;
  maskedCredential: string;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertApiConnectorDto {
  connectorId?: number;
  name: string;
  url: string;
  method: string;
  authType: string;
  credentialValue?: string;
  headersJson?: string;
  isActive: boolean;
}

export interface ApiConnectorTestResponseDto {
  success: boolean;
  sampleData?: Record<string, any>;
  errorMessage?: string;
}

export interface ApiConnectorMappingDto {
  mappingId: number;
  mappingJson: Record<string, string>;
  createdAt: string;
}

export interface UpsertApiConnectorMappingDto {
  mappingJson: Record<string, string>;
}

export interface FetchPreviewDto {
  rows: TransformedLeadDto[];
  totalCount: number;
}

export interface TransformedLeadDto {
  firstName?: string;
  lastName?: string;
  phone?: string;
  email?: string;
  company?: string;
  notes?: string;
  sourceLabel?: string;
}

export interface FetchQuotaDto {
  dailyUsed: number;
  dailyLimit: number;
  weeklyUsed: number;
  weeklyLimit: number;
  monthlyUsed: number;
  monthlyLimit: number;
  canFetch: boolean;
  nextResetDay: string;
}

export interface FetchLogDto {
  logId: number;
  connectorName: string;
  recordsFetched: number;
  success: boolean;
  errorMessage?: string;
  fetchedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
```

- [ ] **Step 2: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/data-integration.model.ts
git commit -m "feat: add data integration TypeScript DTOs"
```

---

## Next Phases

Due to token limits, breaking into phases:

**Phase 1 (Just completed):**
- DTOs, ApiRateLimitService, Controllers, DI, Frontend Models

**Phase 2 (Next):**
- DataIntegrationService implementation
- ImportService implementation
- Frontend services (data-integration.service.ts, import.service.ts)

**Phase 3:**
- Angular components (api-config, api-connector, webhook-monitor, bulk-import, source-mapping)
- Route updates

Ready to proceed with Phase 2?


