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

export interface CreateApiKeyDto {
  keyName: string;
}

// Credential Models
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
  credentialValue: string;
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

// Pagination Model
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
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

// Response Wrapper
export interface ApiResponse<T> {
  success: boolean;
  data: T;
  message: string;
}

export interface PagedApiResponse<T> {
  success: boolean;
  data: PagedResult<T>;
  message: string;
}
