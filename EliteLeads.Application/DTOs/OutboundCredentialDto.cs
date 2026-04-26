namespace EliteLeads.Application.DTOs;

public class OutboundCredentialDto
{
    public long CredentialId { get; set; }
    public string? ServiceName { get; set; }
    public string? MaskedValue { get; set; }
    public bool IsActive { get; set; }
    public string? CreatedAt { get; set; }
}

public class UpsertOutboundCredentialDto
{
    public long? CredentialId { get; set; }
    public string? ServiceName { get; set; }
    public string? CredentialValue { get; set; }
    public bool IsActive { get; set; }
}
