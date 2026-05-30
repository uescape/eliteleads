export type InventoryLogType = 'Acquired' | 'Imported' | 'Added';

export interface InventoryLogEntry {
  entryId: string;
  type: InventoryLogType;
  leadName: string | null;
  title: string | null;
  companyName: string | null;
  fileName: string | null;
  totalRecords: number | null;
  successfulRecords: number | null;
  failedRecords: number | null;
  performedByName: string;
  occurredAt: string;
  creditsSpent: number | null;
}

export interface InventoryLogsPage {
  items: InventoryLogEntry[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface LeadMapCountry {
  country: string;
  count: number;
}

export interface LeadMapData {
  totalLeads: number;
  leadsWithLocation: number;
  byCountry: LeadMapCountry[];
}
