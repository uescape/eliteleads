export interface MarketplaceListing {
  leadId: number;
  maskedName: string;
  title: string | null;
  companyName: string | null;
  publishedAt: string | null;
  costInCredits: number;
  isAcquired: boolean;
}

export interface MarketplaceListingsPage {
  items: MarketplaceListing[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface MarketplaceFilter {
  firstName?: string | null;
  lastName?: string | null;
  title?: string | null;
  company?: string | null;
  publishedFrom?: string | null;
  publishedTo?: string | null;
}

export interface CreditBalance {
  balance: number;
  recentTransactions: CreditTransaction[];
}

export interface CreditTransaction {
  transactionId: number;
  type: string;
  credits: number;
  reason: string;
  relatedLeadId: number | null;
  createdAt: string;
}
