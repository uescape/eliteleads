namespace EliteLeads.Application.DTOs;

/// <summary>
/// DTO for import history log entry
/// </summary>
public class ImportLogDto
{
    public long ImportId { get; set; }
    public string? FileName { get; set; }
    public string? ImportTime { get; set; }
    public int? TotalRecords { get; set; }
    public int? FailedRecords { get; set; }
}
