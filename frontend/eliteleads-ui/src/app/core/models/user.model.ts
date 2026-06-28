export interface User {
  id: number;
  email: string;
  fullName: string;
  userName?: string;
  isActive: boolean;
  lastLogin?: string;
  createdAt?: string;
  roles: string[];
  agencyId?: number;
  agencyName?: string;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: string;
  agencyId?: number;
}

export interface UpdateUserRequest {
  fullName?: string;
  email?: string;
  isActive?: boolean;
}

export interface PlanInfo {
  planId: number;
  planName: string;
  priceMonthly: number;
  maxLeads: number;
  maxUsers: number;
  quotaResetType: string;
  canUsePipeline: boolean;
  canUseActivityLog: boolean;
  canExportData: boolean;
  canManageCampaigns: boolean;
  canUseRbac: boolean;
  canBypassMasking: boolean;
  canAccessMarketplace: boolean;
  leadQuotaUsed: number;
  isUnlimited: boolean;
}
