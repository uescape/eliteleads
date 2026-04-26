namespace EliteLeads.Application.DTOs;

public class WebhookConfigDto
{
    public long WebhookId { get; set; }
    public string? Url { get; set; }
    public string[]? EventTypes { get; set; }
    public bool HasSecret { get; set; }
    public bool IsActive { get; set; }
    public string? CreatedAt { get; set; }
}

public class UpsertWebhookConfigDto
{
    public long? WebhookId { get; set; }
    public string? Url { get; set; }
    public string[]? EventTypes { get; set; }
    public string? Secret { get; set; }
    public bool IsActive { get; set; }
}

public class WebhookLogDto
{
    public long LogId { get; set; }
    public string? Direction { get; set; }
    public string? EventType { get; set; }
    public int? StatusCode { get; set; }
    public bool IsSuccess { get; set; }
    public string? CreatedAt { get; set; }
    public string? Payload { get; set; }
}

public class PagedResult<T>
{
    public List<T>? Items { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
