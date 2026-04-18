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

public class UpsertCredentialDto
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

public class UpsertWebhookDto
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
