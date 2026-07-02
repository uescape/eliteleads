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

export interface AgencySettings {
  agencyId: number;
  agencyName: string;
  subscriptionStatus: string | null;
  planName: string | null;
  totalMembers: number;
  maxUsers: number;
}

export interface AgencyMember {
  id: number;
  email: string;
  fullName: string;
  isActive: boolean;
  lastLogin: string | null;
  createdAt: string | null;
  roles: string[];
}

export interface AddMemberRequest {
  fullName: string;
  email: string;
  password: string;
  role: string;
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
