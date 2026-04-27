import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApiKeyResponseDto,
  ApiKeyCreatedDto,
  CreateApiKeyDto,
  OutboundCredentialDto,
  UpsertCredentialDto,
  WebhookConfigDto,
  UpsertWebhookDto,
  WebhookLogDto,
  SourceMappingDto,
  UpsertSourceMappingDto,
  SourceDetectionRuleDto,
  CreateSourceDetectionRuleDto,
  UpdateSourceDetectionRuleDto,
  DetectionResultDto,
  TestDetectionRequestDto,
  PagedResult,
  ApiResponse,
  PagedApiResponse
} from '../models/data-integration.model';

@Injectable({ providedIn: 'root' })
export class DataIntegrationService {
  private readonly baseUrl = `${environment.apiUrl}/data-integration`;

  constructor(private http: HttpClient) {}

  // ========== API KEY ENDPOINTS ==========

  createApiKey(dto: CreateApiKeyDto): Observable<ApiResponse<ApiKeyCreatedDto>> {
    return this.http.post<ApiResponse<ApiKeyCreatedDto>>(`${this.baseUrl}/api-keys`, dto);
  }

  getApiKeys(): Observable<ApiResponse<ApiKeyResponseDto[]>> {
    return this.http.get<ApiResponse<ApiKeyResponseDto[]>>(`${this.baseUrl}/api-keys`);
  }

  revokeApiKey(id: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/api-keys/${id}`);
  }

  // ========== CREDENTIAL ENDPOINTS ==========

  getCredentials(): Observable<ApiResponse<OutboundCredentialDto[]>> {
    return this.http.get<ApiResponse<OutboundCredentialDto[]>>(`${this.baseUrl}/credentials`);
  }

  upsertCredential(dto: UpsertCredentialDto): Observable<ApiResponse<OutboundCredentialDto>> {
    return this.http.post<ApiResponse<OutboundCredentialDto>>(`${this.baseUrl}/credentials`, dto);
  }

  deleteCredential(id: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/credentials/${id}`);
  }

  // ========== WEBHOOK ENDPOINTS ==========

  getWebhooks(): Observable<ApiResponse<WebhookConfigDto[]>> {
    return this.http.get<ApiResponse<WebhookConfigDto[]>>(`${this.baseUrl}/webhooks`);
  }

  createWebhook(dto: UpsertWebhookDto): Observable<ApiResponse<WebhookConfigDto>> {
    return this.http.post<ApiResponse<WebhookConfigDto>>(`${this.baseUrl}/webhooks`, dto);
  }

  updateWebhook(id: number, dto: UpsertWebhookDto): Observable<ApiResponse<WebhookConfigDto>> {
    return this.http.put<ApiResponse<WebhookConfigDto>>(`${this.baseUrl}/webhooks/${id}`, dto);
  }

  deleteWebhook(id: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/webhooks/${id}`);
  }

  testWebhook(id: number): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.baseUrl}/webhooks/${id}/test`, {});
  }

  // ========== WEBHOOK LOG ENDPOINTS ==========

  getWebhookLogs(page: number = 1, pageSize: number = 20): Observable<PagedApiResponse<WebhookLogDto>> {
    return this.http.get<PagedApiResponse<WebhookLogDto>>(
      `${this.baseUrl}/webhook-logs?page=${page}&pageSize=${pageSize}`
    );
  }

  // ========== SOURCE MAPPING ENDPOINTS ==========

  getSourceMappings(mappingType?: string): Observable<ApiResponse<SourceMappingDto[]>> {
    const url = mappingType
      ? `${this.baseUrl}/source-mappings?mappingType=${mappingType}`
      : `${this.baseUrl}/source-mappings`;
    return this.http.get<ApiResponse<SourceMappingDto[]>>(url);
  }

  upsertSourceMapping(dto: UpsertSourceMappingDto): Observable<ApiResponse<SourceMappingDto>> {
    return this.http.post<ApiResponse<SourceMappingDto>>(`${this.baseUrl}/source-mappings`, dto);
  }

  deleteSourceMapping(id: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.baseUrl}/source-mappings/${id}`);
  }

  // ========== SOURCE DETECTION RULE ENDPOINTS ==========

  private readonly detectionBaseUrl = `${environment.apiUrl}/source-detection`;

  getDetectionRules(mappingId: number): Observable<ApiResponse<SourceDetectionRuleDto[]>> {
    return this.http.get<ApiResponse<SourceDetectionRuleDto[]>>(
      `${this.detectionBaseUrl}/mappings/${mappingId}/rules`
    );
  }

  createDetectionRule(mappingId: number, dto: CreateSourceDetectionRuleDto): Observable<ApiResponse<SourceDetectionRuleDto>> {
    return this.http.post<ApiResponse<SourceDetectionRuleDto>>(
      `${this.detectionBaseUrl}/mappings/${mappingId}/rules`, dto
    );
  }

  updateDetectionRule(ruleId: number, dto: UpdateSourceDetectionRuleDto): Observable<ApiResponse<SourceDetectionRuleDto>> {
    return this.http.put<ApiResponse<SourceDetectionRuleDto>>(
      `${this.detectionBaseUrl}/rules/${ruleId}`, dto
    );
  }

  deleteDetectionRule(ruleId: number): Observable<any> {
    return this.http.delete(`${this.detectionBaseUrl}/rules/${ruleId}`);
  }

  testDetection(request: TestDetectionRequestDto): Observable<ApiResponse<DetectionResultDto>> {
    return this.http.post<ApiResponse<DetectionResultDto>>(
      `${this.detectionBaseUrl}/test`, request
    );
  }
}
