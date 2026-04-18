namespace EliteLeads.Application.DTOs;

public class ImportResultDto
{
    public int TotalRows { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public long ImportId { get; set; }
}
