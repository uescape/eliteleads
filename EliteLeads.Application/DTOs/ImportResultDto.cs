namespace EliteLeads.Application.DTOs;

/// <summary>
/// DTO for import operation result
/// </summary>
public class ImportResultDto
{
    public int TotalRows { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public long ImportId { get; set; }

    // Legacy properties for backwards compatibility
    public int SuccessCount => Succeeded;
    public List<string> Errors { get; set; } = new List<string>();
}
