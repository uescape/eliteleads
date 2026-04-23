namespace EliteLeads.Application.DTOs;

public class SourceMappingDto
{
    public long MappingId { get; set; }
    public string MappingType { get; set; }
    public string Name { get; set; }
    public long? TargetId { get; set; }
    public string ConfigJson { get; set; }
    public string CreatedAt { get; set; }
}

public class UpsertSourceMappingDto
{
    public long? MappingId { get; set; }
    public string MappingType { get; set; }
    public string Name { get; set; }
    public long? TargetId { get; set; }
    public string ConfigJson { get; set; }
}

public class ImportLogDto
{
    public long ImportId { get; set; }
    public string FileName { get; set; }
    public string ImportTime { get; set; }
    public int? TotalRecords { get; set; }
    public int? FailedRecords { get; set; }
}

public class ImportResultDto
{
    public int TotalRows { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public long ImportId { get; set; }
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; }
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
