namespace EliteLeads.Application.DTOs;

public class AuditLogDto
{
    public long LogId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? PerformedByName { get; set; }
    public string? IpAddress { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public class AuditLogsPagedDto
{
    public List<AuditLogDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
