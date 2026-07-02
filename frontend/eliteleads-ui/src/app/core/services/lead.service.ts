import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  Lead,
  CreateLeadRequest,
  UpdateLeadRequest,
  LeadSearchParams,
  PagedResult,
  LeadStatus,
  LeadSource,
  ImportResult,
  BulkAssignRequest,
  BulkDeleteRequest,
  BulkStatusChangeRequest,
} from '../models/lead.model';

@Injectable({ providedIn: 'root' })
export class LeadService {
  private readonly apiUrl = `${environment.apiUrl}/leads`;

  constructor(private http: HttpClient) {}

  search(params: LeadSearchParams): Observable<ApiResponse<PagedResult<Lead>>> {
    let httpParams = new HttpParams();
    if (params.search)           httpParams = httpParams.set('search', params.search);
    if (params.statusId)         httpParams = httpParams.set('statusId', params.statusId.toString());
    if (params.ownerId)          httpParams = httpParams.set('ownerId', params.ownerId.toString());
    if (params.companyId)        httpParams = httpParams.set('companyId', params.companyId.toString());
    if (params.isPublic !== undefined) httpParams = httpParams.set('isPublic', params.isPublic.toString());
    if (params.sourceId != null)  httpParams = httpParams.set('sourceId', params.sourceId.toString());
    if (params.leadRating)       httpParams = httpParams.set('leadRating', params.leadRating);
    if (params.doNotCall != null) httpParams = httpParams.set('doNotCall', params.doNotCall.toString());
    if (params.doNotEmail != null) httpParams = httpParams.set('doNotEmail', params.doNotEmail.toString());
    if (params.unassignedOnly) httpParams = httpParams.set('unassignedOnly', 'true');
    if (params.country)          httpParams = httpParams.set('country', params.country);
    if (params.industry)         httpParams = httpParams.set('industry', params.industry);
    if (params.minScore != null) httpParams = httpParams.set('minScore', params.minScore.toString());
    if (params.maxScore != null) httpParams = httpParams.set('maxScore', params.maxScore.toString());
    if (params.page)             httpParams = httpParams.set('page', params.page.toString());
    if (params.pageSize)         httpParams = httpParams.set('pageSize', params.pageSize.toString());
    if (params.sortBy)           httpParams = httpParams.set('sortBy', params.sortBy);
    if (params.sortDesc !== undefined) httpParams = httpParams.set('sortDesc', params.sortDesc.toString());

    return this.http.get<ApiResponse<PagedResult<Lead>>>(this.apiUrl, {
      params: httpParams,
    });
  }

  getById(id: number): Observable<ApiResponse<Lead>> {
    return this.http.get<ApiResponse<Lead>>(`${this.apiUrl}/${id}`);
  }

  create(lead: CreateLeadRequest): Observable<ApiResponse<Lead>> {
    return this.http.post<ApiResponse<Lead>>(this.apiUrl, lead);
  }

  update(id: number, lead: UpdateLeadRequest): Observable<ApiResponse<Lead>> {
    return this.http.put<ApiResponse<Lead>>(`${this.apiUrl}/${id}`, lead);
  }

  delete(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }

  assignOwner(leadId: number, ownerId: number): Observable<ApiResponse<void>> {
    return this.http.put<ApiResponse<void>>(
      `${this.apiUrl}/${leadId}/assign/${ownerId}`,
      {},
    );
  }

  bulkAssign(dto: BulkAssignRequest): Observable<ApiResponse<number>> {
    return this.http.post<ApiResponse<number>>(`${this.apiUrl}/bulk-assign`, dto);
  }

  bulkDelete(dto: BulkDeleteRequest): Observable<ApiResponse<number>> {
    return this.http.post<ApiResponse<number>>(`${this.apiUrl}/bulk-delete`, dto);
  }

  bulkStatusChange(dto: BulkStatusChangeRequest): Observable<ApiResponse<number>> {
    return this.http.post<ApiResponse<number>>(`${this.apiUrl}/bulk-status`, dto);
  }

  downloadTemplate(): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/import/template`, {
      responseType: 'blob',
    });
  }

  importLeads(file: File): Observable<ApiResponse<ImportResult>> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ApiResponse<ImportResult>>(
      `${this.apiUrl}/import`,
      formData,
    );
  }

  updateNotes(leadId: number, notes: string | null): Observable<ApiResponse<boolean>> {
    return this.http.patch<ApiResponse<boolean>>(`${this.apiUrl}/${leadId}/notes`, { notes });
  }

  exportLeads(params: LeadSearchParams): Observable<Blob> {
    let httpParams = new HttpParams();
    if (params.search) httpParams = httpParams.set('search', params.search);
    if (params.statusId)
      httpParams = httpParams.set('statusId', params.statusId.toString());
    if (params.ownerId)
      httpParams = httpParams.set('ownerId', params.ownerId.toString());
    return this.http.get(`${this.apiUrl}/export`, {
      params: httpParams,
      responseType: 'blob',
    });
  }
}
