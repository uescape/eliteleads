namespace EliteLeads.Application.DTOs;

public class ApiKeyResponseDto
{
    public long ApiKeyId { get; set; }
    public string? KeyName { get; set; }
    public string? KeyPrefix { get; set; }
    public bool IsActive { get; set; }
    public string? CreatedAt { get; set; }
    public string? LastUsedAt { get; set; }
}

public class ApiKeyCreatedDto : ApiKeyResponseDto
{
    public string? FullKey { get; set; }
}

public class CreateApiKeyDto
{
    public string? KeyName { get; set; }
}
