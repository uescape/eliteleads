export interface Lead {
  leadId: number;
  firstName: string;
  lastName: string;
  email?: string;
  phone?: string;
  title?: string;
  notes?: string;
  isPublic?: boolean;
  companyId?: number;
  companyName?: string;
  statusId: number;
  statusName?: string;
  sourceId?: number;
  sourceName?: string;
  ownerId: number;
  ownerName?: string;
  mobilePhone?: string;
  linkedInUrl?: string;
  twitterHandle?: string;
  website?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  timezone?: string;
  department?: string;
  industry?: string;
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  budget?: number;
  currency?: string;
  doNotCall: boolean;
  doNotEmail: boolean;
  utmSource?: string;
  utmMedium?: string;
  utmCampaign?: string;
  referredBy?: string;
  lastContactedAt?: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateLeadRequest {
  firstName: string;
  lastName: string;
  email?: string;
  phone?: string;
  title?: string;
  companyId?: number;
  sourceId?: number;
  notes?: string;
  isPublic: boolean;
  mobilePhone?: string;
  linkedInUrl?: string;
  department?: string;
  companyName?: string;
  industry?: string;
  city?: string;
  country?: string;
  leadRating?: string;
  doNotCall?: boolean;
  doNotEmail?: boolean;
}

export interface UpdateLeadRequest {
  firstName?: string;
  lastName?: string;
  email?: string;
  phone?: string;
  title?: string;
  companyId?: number;
  statusId?: number;
  sourceId?: number;
  ownerId?: number;
  notes?: string;
  isPublic?: boolean;
  mobilePhone?: string;
  linkedInUrl?: string;
  twitterHandle?: string;
  website?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  timezone?: string;
  department?: string;
  companyName?: string;
  industry?: string;
  leadRating?: string;
  leadScore?: number;
  budget?: number;
  currency?: string;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  utmSource?: string;
  utmMedium?: string;
  utmCampaign?: string;
  referredBy?: string;
  lastContactedAt?: string;
}

export interface LeadSearchParams {
  search?: string;
  statusId?: number;
  ownerId?: number;
  companyId?: number;
  isPublic?: boolean;
  leadRating?: string;
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDesc?: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface LeadStatus {
  statusId: number;
  statusName: string;
  description?: string;
}

export interface LeadSource {
  sourceId: number;
  sourceName: string;
  description?: string;
}

export interface ImportResult {
  successCount: number;
  errors: string[];
}
