using System.Collections.Generic;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating or updating a CSV column mapping profile.
/// </summary>
public class SaveCsvProfileDto
{
    /// <summary>
    /// User-assigned name for this profile.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// The column mapping dictionary (e.g., { "firstName": "First Name", "lastName": "Last Name", "phone": "Phone Number", "email": "Email" }).
    /// Supported keys: firstName, lastName, phone, email, company, notes.
    /// </summary>
    public Dictionary<string, string> ColumnMap { get; set; } = new();
}
