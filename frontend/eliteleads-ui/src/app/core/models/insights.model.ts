export type DatePreset = 'week' | 'month' | 'quarter' | 'year' | 'custom';

// Shared
export interface TrendPoint { date: string; value: number; }
export interface IntakeTrendPoint { date: string; acquired: number; imported: number; added: number; }

// Agency Performance
export interface MemberPerformanceDetail {
  userId: number;
  fullName: string;
  acquiredLeads: number;
  wonLeads: number;
  activeCampaigns: number;
  tasksCompleted: number;
}
export interface MemberCredit { memberName: string; creditsSpent: number; }
export interface AgencyPerformance {
  members: MemberPerformanceDetail[];
  creditTrend: TrendPoint[];
  creditsByMember: MemberCredit[];
  intakeTrend: IntakeTrendPoint[];
}

// Lead Velocity
export interface StageFunnel { stageName: string; color: string | null; leadCount: number; }
export interface TimeInStage { stageName: string; averageDays: number; }
export interface ThroughputPoint { date: string; entering: number; exiting: number; }
export interface LeadVelocity {
  funnel: StageFunnel[];
  timeInStage: TimeInStage[];
  throughput: ThroughputPoint[];
}

// Conversion Reports
export interface WinLossTrendPoint { date: string; won: number; lost: number; }
export interface SourceConversion { sourceName: string; total: number; won: number; winRate: number; }
export interface MemberConversion { memberName: string; total: number; won: number; winRate: number; }
export interface CampaignConversion { campaignName: string; totalLeads: number; wonLeads: number; conversionRate: number; }
export interface RoiTrendPoint { date: string; creditsSpent: number; wins: number; }
export interface MarketplaceRoi {
  totalCreditsSpent: number;
  leadsAcquired: number;
  leadsWon: number;
  costPerWin: number | null;
  trend: RoiTrendPoint[];
}
export interface WinLoss {
  trend: WinLossTrendPoint[];
  bySource: SourceConversion[];
  byMember: MemberConversion[];
}
export interface ConversionReports {
  winLoss: WinLoss;
  campaigns: CampaignConversion[];
  marketplaceRoi: MarketplaceRoi;
}
