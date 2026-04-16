namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for filtering webhook logs.
/// Allows querying logs by time range and optionally by direction.
/// </summary>
public class WebhookLogFilterDto
{
    /// <summary>
    /// Number of days of history to retrieve. Default is 7 days.
    /// </summary>
    public int Days { get; set; } = 7;

    /// <summary>
    /// Optional filter by direction: "Inbound" or "Outbound".
    /// If null, logs of all directions are returned.
    /// </summary>
    public string? Direction { get; set; }
}
