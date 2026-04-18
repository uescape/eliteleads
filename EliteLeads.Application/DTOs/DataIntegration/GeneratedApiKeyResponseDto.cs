namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for the response when generating a new API key.
/// Contains the full key (shown only once), prefix, and key ID for identification.
/// </summary>
public class GeneratedApiKeyResponseDto
{
    /// <summary>
    /// The unique identifier for the created API key.
    /// Used to reference the key for revocation, updates, or management.
    /// </summary>
    public long KeyId { get; set; }

    /// <summary>
    /// The complete API key. This is shown only once to the user.
    /// After this response, the full key cannot be retrieved again.
    /// </summary>
    public string FullKey { get; set; } = null!;

    /// <summary>
    /// The prefix of the API key for identification (e.g., "sk-abc123").
    /// </summary>
    public string KeyPrefix { get; set; } = null!;

    /// <summary>
    /// When the key was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Friendly name for the API key.
    /// </summary>
    public string KeyName { get; set; } = null!;
}
