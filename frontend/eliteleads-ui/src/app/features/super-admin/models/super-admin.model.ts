export interface PlatformOverviewDto {
  totalAgencies: number;
  activeAgencies: number;
  totalUsers: number;
  monthlyActiveUsers: number;
  publicLeadPoolSize: number;
  totalCreditsInCirculation: number;
}

export interface AgencySummaryDto {
  agencyId: number;
  agencyName: string;
  planName: string | null;
  subscriptionStatus: string | null;
  memberCount: number;
  acquiredLeads: number;
  creditBalance: number;
}

export interface AgencyDetailDto {
  agencyId: number;
  agencyName: string;
  ownerName: string;
  subscriptionPlanId: number | null;
  planName: string | null;
  subscriptionStatus: string | null;
  subscriptionStart: string | null;
  subscriptionEnd: string | null;
  maxUsers: number;
  isActive: boolean;
  totalAcquiredLeads: number;
  creditBalance: number;
  members: MemberQuotaDto[];
}

export interface MemberQuotaDto {
  userId: number;
  fullName: string;
  email: string;
  leadQuotaUsed: number;
  quotaLimit: number;
}

export interface SubscriptionPlanDto {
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
  isActive: boolean;
}

export interface FieldMaskingConfigDto {
  configId: number;
  entityName: string;
  fieldName: string;
  maskingFormat: string;
  maskPattern: string | null;
  appliesToPlans: string;
  isActive: boolean;
}

export interface MarketplaceConfigDto {
  configId: number;
  creditsEarnedPerPublish: number;
  quotaBoostPerPublish: number;
  costToAcquireLead: number;
  minContributionRatio: number;
  isMarketplaceEnabled: boolean;
}
