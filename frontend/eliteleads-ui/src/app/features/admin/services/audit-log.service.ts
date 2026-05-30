import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';

export interface AuditLogEntry {
  logId: number;
  entityType: string;
  entityId: string | null;
  action: string;
  details: string | null;
  performedByName: string | null;
  ipAddress: string | null;
  createdAt: string;
}

export interface AuditLogsPage {
  items: AuditLogEntry[];
  totalCount: number;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private readonly base = `${environment.apiUrl}/admin/audit-logs`;

  constructor(private http: HttpClient) {}

  getLogs(params: {
    search?: string;
    entityType?: string;
    page?: number;
    pageSize?: number;
  }): Observable<ApiResponse<AuditLogsPage>> {
    let httpParams = new HttpParams()
      .set('page', (params.page ?? 1).toString())
      .set('pageSize', (params.pageSize ?? 20).toString());

    if (params.search?.trim()) httpParams = httpParams.set('search', params.search.trim());
    if (params.entityType) httpParams = httpParams.set('entityType', params.entityType);

    return this.http.get<ApiResponse<AuditLogsPage>>(this.base, { params: httpParams });
  }
}
