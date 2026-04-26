namespace EliteLeads.Application.DTOs;

public class SourceMappingDto
{
    public long MappingId { get; set; }
    public string? MappingType { get; set; }
    public string? Name { get; set; }
    public long? TargetId { get; set; }
    public string? ConfigJson { get; set; }
    public string? CreatedAt { get; set; }
}

public class UpsertSourceMappingDto
{
    public long? MappingId { get; set; }
    public string? MappingType { get; set; }
    public string? Name { get; set; }
    public long? TargetId { get; set; }
    public string? ConfigJson { get; set; }
}
