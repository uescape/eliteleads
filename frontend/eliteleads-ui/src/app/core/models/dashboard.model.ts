export interface Dashboard {
  totalLeads: number;
  totalCompanies: number;
  totalUsers: number;
  newLeadsThisMonth: number;
  leadsByStatus: StatusCount[];
  leadsBySource: SourceCount[];
  recentLeads: RecentLead[];
}

export interface StatusCount {
  statusName: string;
  count: number;
}

export interface SourceCount {
  sourceName: string;
  count: number;
}

export interface RecentLead {
  leadId: number;
  fullName: string;
  companyName?: string;
  statusName?: string;
  createdAt?: string;
}
