// Data Integration Models for Phase F

// API Key Models
export interface ApiKeyResponseDto {
  apiKeyId: number;
  keyName: string;
  keyPrefix: string;
  isActive: boolean;
  createdAt: string;
  lastUsedAt: string | null;
}

export interface ApiKeyCreatedDto extends ApiKeyResponseDto {
  fullKey: string;
}

// Outbound Credential Models
export interface OutboundCredentialDto {
  credentialId: number;
  serviceName: string;
  maskedValue: string;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertCredentialDto {
  credentialId?: number;
  serviceName: string;
  credentialValue?: string;
  isActive: boolean;
}

// Webhook Models
export interface WebhookConfigDto {
  webhookId: number;
  url: string;
  eventTypes: string[];
  hasSecret: boolean;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertWebhookDto {
  webhookId?: number;
  url: string;
  eventTypes: string[];
  secret?: string;
  isActive: boolean;
}

export interface WebhookLogDto {
  logId: number;
  direction: string;
  eventType: string;
  statusCode: number | null;
  isSuccess: boolean;
  createdAt: string;
  payload: string;
}

// Source Mapping Models
export interface SourceMappingDto {
  mappingId: number;
  mappingType: string;
  name: string;
  targetId: number | null;
  configJson: string;
  createdAt: string;
}

export interface UpsertSourceMappingDto {
  mappingId?: number;
  mappingType: string;
  name: string;
  targetId?: number;
  configJson: string;
}

// Import Models
export interface ImportLogDto {
  importId: number;
  fileName: string;
  importTime: string;
  totalRecords: number | null;
  failedRecords: number | null;
}

export interface ImportResultDto {
  totalRows: number;
  succeeded: number;
  failed: number;
  importId: number;
}

// API Connector Models
export interface ApiConnectorDto {
  connectorId: number;
  name: string;
  url: string;
  method: string;
  authType: string;
  maskedCredential: string;
  isActive: boolean;
  createdAt: string;
}

export interface UpsertApiConnectorDto {
  connectorId?: number;
  name: string;
  url: string;
  method: string;
  authType: string;
  credentialValue?: string;
  headersJson?: string;
  isActive: boolean;
}

export interface ApiConnectorTestResponseDto {
  success: boolean;
  sampleData?: any;
  errorMessage?: string;
}

export interface ApiConnectorMappingDto {
  mappingId: number;
  mappingJson: Record<string, string>;
  createdAt: string;
}

export interface UpsertApiConnectorMappingDto {
  mappingJson: Record<string, string>;
}

// Fetch Models
export interface FetchPreviewDto {
  rows: TransformedLeadDto[];
  totalCount: number;
}

export interface TransformedLeadDto {
  firstName?: string;
  lastName?: string;
  phone?: string;
  email?: string;
  company?: string;
  notes?: string;
  sourceLabel?: string;
}

export interface FetchResultDto {
  totalRows: number;
  succeeded: number;
  failed: number;
}

export interface FetchQuotaDto {
  dailyUsed: number;
  dailyLimit: number;
  weeklyUsed: number;
  weeklyLimit: number;
  monthlyUsed: number;
  monthlyLimit: number;
  canFetch: boolean;
  nextResetDay: string;
}

export interface FetchLogDto {
  logId: number;
  connectorName: string;
  recordsFetched: number;
  success: boolean;
  errorMessage?: string;
  fetchedAt: string;
}

// Generic Paged Result
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}
