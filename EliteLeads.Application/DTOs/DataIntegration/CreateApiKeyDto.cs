namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating a new API key.
/// </summary>
public class CreateApiKeyDto
{
    /// <summary>
    /// Friendly name for the API key.
    /// </summary>
    public string KeyName { get; set; } = null!;
}
