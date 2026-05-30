import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { InventoryLogsPage, LeadMapData } from '../models/inventory.model';

@Injectable({ providedIn: 'root' })
export class InventoryService {
  private readonly apiUrl = `${environment.apiUrl}/inventory`;

  constructor(private http: HttpClient) {}

  getLogs(params: {
    type?: string;
    search?: string;
    page?: number;
    pageSize?: number;
  }): Observable<ApiResponse<InventoryLogsPage>> {
    let httpParams = new HttpParams()
      .set('page', (params.page ?? 1).toString())
      .set('pageSize', (params.pageSize ?? 20).toString());

    if (params.type) httpParams = httpParams.set('type', params.type);
    if (params.search?.trim()) httpParams = httpParams.set('search', params.search.trim());

    return this.http.get<ApiResponse<InventoryLogsPage>>(
      `${this.apiUrl}/logs`,
      { params: httpParams }
    );
  }

  getMapData(): Observable<ApiResponse<LeadMapData>> {
    return this.http.get<ApiResponse<LeadMapData>>(`${this.apiUrl}/map-data`);
  }
}
