export interface Company {
  companyId: number;
  companyName: string;
  industry?: string;
  addressLine1?: string;
  addressLine2?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  phone?: string;
  website?: string;
  annualRevenue?: number;
  employeeCount?: number;
  ownerId?: number;
  ownerName?: string;
  leadCount: number;
  createdAt?: string;
}

export interface CreateCompanyRequest {
  companyName: string;
  industry?: string;
  addressLine1?: string;
  addressLine2?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  phone?: string;
  website?: string;
  annualRevenue?: number;
  employeeCount?: number;
}

export interface UpdateCompanyRequest {
  companyName?: string;
  industry?: string;
  addressLine1?: string;
  addressLine2?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  phone?: string;
  website?: string;
  annualRevenue?: number;
  employeeCount?: number;
}

export interface CompanySearchParams {
  search?: string;
  industry?: string;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDesc?: boolean;
}
