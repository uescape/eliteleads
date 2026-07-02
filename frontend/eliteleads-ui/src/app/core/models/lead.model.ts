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
  ownerId?: number;
  ownerName?: string;
  createdAt?: string;
  updatedAt?: string;
  // Enrichment fields
  mobilePhone?: string;
  department?: string;
  industry?: string;
  city?: string;
  country?: string;
  linkedInUrl?: string;
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  doNotCall: boolean;
  doNotEmail: boolean;
  website?: string;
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
  // Enrichment fields
  mobilePhone?: string;
  department?: string;
  industry?: string;
  city?: string;
  country?: string;
  linkedInUrl?: string;
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  website?: string;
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
  // Enrichment fields
  mobilePhone?: string;
  department?: string;
  industry?: string;
  city?: string;
  country?: string;
  linkedInUrl?: string;
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  website?: string;
}

export interface LeadSearchParams {
  search?: string;
  statusId?: number;
  ownerId?: number;
  companyId?: number;
  isPublic?: boolean;
  sourceId?: number;
  leadRating?: string;
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  unassignedOnly?: boolean;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDesc?: boolean;
}

export interface BulkAssignRequest {
  leadIds: number[];
  ownerId: number;
}

export interface BulkDeleteRequest {
  leadIds: number[];
}

export interface BulkStatusChangeRequest {
  leadIds: number[];
  statusId: number;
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
