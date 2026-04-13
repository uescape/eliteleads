namespace EliteLeads.Application.DTOs;

// ── Shared ────────────────────────────────────────────────────────────────
public class TrendPointDto
{
    public DateTime Date { get; set; }
    public long Value { get; set; }
}

public class IntakeTrendPointDto
{
    public DateTime Date { get; set; }
    public int Acquired { get; set; }
    public int Imported { get; set; }
    public int Added { get; set; }
}

// ── Agency Performance ─────────────────────────────────────────────────────
public class AgencyPerformanceDto
{
    public List<MemberPerformanceDetailDto> Members { get; set; } = [];
    public List<TrendPointDto> CreditTrend { get; set; } = [];
    public List<MemberCreditDto> CreditsByMember { get; set; } = [];
    public List<IntakeTrendPointDto> IntakeTrend { get; set; } = [];
}

public class MemberPerformanceDetailDto
{
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int AcquiredLeads { get; set; }
    public int WonLeads { get; set; }
    public int ActiveCampaigns { get; set; }
    public int TasksCompleted { get; set; }
}

public class MemberCreditDto
{
    public string MemberName { get; set; } = string.Empty;
    public long CreditsSpent { get; set; }
}

// ── Lead Velocity ─────────────────────────────────────────────────────────
public class LeadVelocityDto
{
    public List<StageFunnelDto> Funnel { get; set; } = [];
    public List<TimeInStageDto> TimeInStage { get; set; } = [];
    public List<ThroughputPointDto> Throughput { get; set; } = [];
}

public class StageFunnelDto
{
    public string StageName { get; set; } = string.Empty;
    public string? Color { get; set; }
    public int LeadCount { get; set; }
}

public class TimeInStageDto
{
    public string StageName { get; set; } = string.Empty;
    public double AverageDays { get; set; }
}

public class ThroughputPointDto
{
    public DateTime Date { get; set; }
    public int Entering { get; set; }
    public int Exiting { get; set; }
}

// ── Conversion Reports ────────────────────────────────────────────────────
public class ConversionReportsDto
{
    public WinLossDto WinLoss { get; set; } = new();
    public List<CampaignConversionDto> Campaigns { get; set; } = [];
    public MarketplaceRoiDto MarketplaceRoi { get; set; } = new();
}

public class WinLossDto
{
    public List<WinLossTrendPointDto> Trend { get; set; } = [];
    public List<SourceConversionDto> BySource { get; set; } = [];
    public List<MemberConversionDto> ByMember { get; set; } = [];
}

public class WinLossTrendPointDto
{
    public DateTime Date { get; set; }
    public int Won { get; set; }
    public int Lost { get; set; }
}

public class SourceConversionDto
{
    public string SourceName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Won { get; set; }
    public double WinRate { get; set; }
}

public class MemberConversionDto
{
    public string MemberName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Won { get; set; }
    public double WinRate { get; set; }
}

public class CampaignConversionDto
{
    public string CampaignName { get; set; } = string.Empty;
    public int TotalLeads { get; set; }
    public int WonLeads { get; set; }
    public double ConversionRate { get; set; }
}

public class MarketplaceRoiDto
{
    public long TotalCreditsSpent { get; set; }
    public int LeadsAcquired { get; set; }
    public int LeadsWon { get; set; }
    public double? CostPerWin { get; set; }
    public List<RoiTrendPointDto> Trend { get; set; } = [];
}

public class RoiTrendPointDto
{
    public DateTime Date { get; set; }
    public long CreditsSpent { get; set; }
    public int Wins { get; set; }
}
