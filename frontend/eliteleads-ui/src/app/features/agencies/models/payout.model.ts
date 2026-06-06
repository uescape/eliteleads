export interface PayoutRecord {
  payoutId: number;
  amount: number;
  currency: string;
  status: string;
  period: string;
  method: string;
  notes: string | null;
  createdAt: string;
  processedAt: string | null;
}

export interface PayoutRecordsPage {
  items: PayoutRecord[];
  totalCount: number;
  page: number;
  pageSize: number;
}
