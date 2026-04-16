namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying an API key (without exposing the full key).
/// </summary>
public class ApiKeyDto
{
    /// <summary>
    /// The API key ID.
    /// </summary>
    public long KeyId { get; set; }

    /// <summary>
    /// Friendly name for the API key.
    /// </summary>
    public string KeyName { get; set; } = null!;

    /// <summary>
    /// The first 8 characters of the key for identification (e.g., "sk-abc123").
    /// </summary>
    public string KeyPrefix { get; set; } = null!;

    /// <summary>
    /// Whether the key is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// When the key was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the key was last used (null if never used).
    /// </summary>
    public DateTime? LastUsedAt { get; set; }
}
