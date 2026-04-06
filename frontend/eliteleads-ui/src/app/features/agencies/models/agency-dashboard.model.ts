export interface CampaignProgressDto {
  campaignId: number;
  campaignName: string;
  totalLeads: number;
  wonLeads: number;
  lostLeads: number;
  activeTasks: number;
  completedTasks: number;
}

export interface MemberPerformanceDto {
  userId: number;
  fullName: string;
  acquiredLeads: number;
  wonLeads: number;
}

export interface AgencyDashboardDto {
  agencyName: string;
  totalMembers: number;
  totalAcquiredLeads: number;
  wonLeads: number;
  activeCampaigns: number;
  creditBalance: number;
  campaigns: CampaignProgressDto[];
  members: MemberPerformanceDto[];
}
