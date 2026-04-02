namespace EliteLeads.Application.DTOs;

public class DashboardDto
{
    public int TotalLeads { get; set; }
    public int TotalCompanies { get; set; }
    public int TotalUsers { get; set; }
    public int NewLeadsThisMonth { get; set; }
    public List<StatusCountDto> LeadsByStatus { get; set; } = [];
    public List<SourceCountDto> LeadsBySource { get; set; } = [];
    public List<RecentLeadDto> RecentLeads { get; set; } = [];
}

public class StatusCountDto
{
    public string StatusName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class SourceCountDto
{
    public string SourceName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class RecentLeadDto
{
    public long LeadId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? StatusName { get; set; }
    public DateTime? CreatedAt { get; set; }
}
