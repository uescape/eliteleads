namespace EliteLeads.Application.DTOs;

public class AgencyDashboardDto
{
    public string AgencyName { get; set; } = string.Empty;
    public int TotalMembers { get; set; }
    public int TotalAcquiredLeads { get; set; }
    public int WonLeads { get; set; }
    public int ActiveCampaigns { get; set; }
    public long CreditBalance { get; set; }
    public List<CampaignProgressDto> Campaigns { get; set; } = new();
    public List<MemberPerformanceDto> Members { get; set; } = new();
}

public class MemberPerformanceDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int AcquiredLeads { get; set; }
    public int WonLeads { get; set; }
}
