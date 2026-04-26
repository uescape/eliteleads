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

// Async import accepted (returned for files >= 1000 rows)
export interface AsyncImportAcceptedDto {
  importJobId: number;
  fileName: string;
  totalRows: number;
  message: string;
  pollUrl: string;
}

// Import Job tracking
export interface ImportJobDto {
  importJobId: number;
  fileName: string;
  status: string;  // Queued | Running | Completed | Failed | Cancelled
  totalRows: number;
  processedRows: number;
  successCount: number;
  failureCount: number;
  duplicateCount: number;
  errorMessage: string | null;
  createdAt: string;
  startedAt: string | null;
  completedAt: string | null;
  percentComplete: number;
  elapsedSeconds: number | null;
  etaSeconds: number | null;
}

// CSV Preview models
export interface PreviewRowDto {
  rowNumber: number;
  firstName: string | null;
  lastName: string | null;
  email: string | null;
  phone: string | null;
  company: string | null;
  notes: string | null;
  isValid: boolean;
  errors: string[];
  isDuplicate: boolean;
  duplicateReason: string | null;
}

export interface CsvPreviewDto {
  fileName: string;
  totalRows: number;
  previewRows: PreviewRowDto[];
  validRowCount: number;
  invalidRowCount: number;
  duplicateCount: number;
  estimatedDuration: string;
  detectedColumns: string[];
}

// Upload response can be sync or async
export interface UploadResponse {
  success: boolean;
  data: ImportResultDto | AsyncImportAcceptedDto;
  message: string;
}

// ── Source Detection Rule Models ───────────────────────────────────────────

export interface SourceDetectionRuleDto {
  sourceDetectionRuleId: number;
  mappingId: number;
  agencyId: number | null;
  ruleType: string;       // FieldMatch | PatternMatch | CustomScript
  fieldName: string;      // Email | Phone | Company | Notes | Custom
  operator: string;       // Contains | Equals | StartsWith | RegexMatch
  value: string;
  priority: number;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface CreateSourceDetectionRuleDto {
  mappingId: number;
  ruleType: string;
  fieldName: string;
  operator: string;
  value: string;
  priority: number;
  isActive: boolean;
}

export interface UpdateSourceDetectionRuleDto {
  ruleType: string;
  fieldName: string;
  operator: string;
  value: string;
  priority: number;
  isActive: boolean;
}

export interface DetectionResultDto {
  mappingId: number | null;
  mappingName: string | null;
  confidence: number;
  matchedRuleId: number | null;
  isMatch: boolean;
}

export interface TestDetectionRequestDto {
  email?: string;
  phone?: string;
  company?: string;
  notes?: string;
  customFields: Record<string, string>;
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
