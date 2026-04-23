import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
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
  PagedResult,
  ApiResponse,
  PagedApiResponse
} from '../models/data-integration.model';

@Injectable({ providedIn: 'root' })
export class DataIntegrationService {
  private baseUrl = '/api/data-integration';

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
}
