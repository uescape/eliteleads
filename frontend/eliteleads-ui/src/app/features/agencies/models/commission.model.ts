export interface CommissionSummary {
  totalEarned: number;
  totalSpent: number;
  totalAdjustments: number;
  netCredits: number;
  transactionCount: number;
}

export interface CommissionTransaction {
  transactionId: number;
  type: 'Earned' | 'Spent' | 'Adjusted';
  credits: number;
  reason: string;
  performedByName: string | null;
  createdAt: string;
}

export interface CommissionTransactionsPage {
  items: CommissionTransaction[];
  totalCount: number;
  page: number;
  pageSize: number;
}
