import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ImportLogDto, ImportResultDto, PagedResult, ApiResponse } from '../models/data-integration.model';

export interface PagedImportResponse {
  success: boolean;
  data: {
    items: ImportLogDto[];
    totalCount: number;
    page: number;
    pageSize: number;
  };
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ImportService {
  private baseUrl = '/api/import';

  constructor(private http: HttpClient) {}

  /**
   * Get import history for the current user
   */
  getHistory(page: number = 1, pageSize: number = 20): Observable<PagedImportResponse> {
    return this.http.get<PagedImportResponse>(
      `${this.baseUrl}/history?page=${page}&pageSize=${pageSize}`
    );
  }

  /**
   * Upload and import a CSV file
   */
  uploadCsv(file: File, columnMapId?: number): Observable<ApiResponse<ImportResultDto>> {
    const formData = new FormData();
    formData.append('file', file);
    if (columnMapId) {
      formData.append('columnMapId', columnMapId.toString());
    }
    return this.http.post<ApiResponse<ImportResultDto>>(`${this.baseUrl}/upload`, formData);
  }

  /**
   * Retry a previously failed import
   */
  retryImport(importId: number): Observable<ApiResponse<ImportResultDto>> {
    return this.http.post<ApiResponse<ImportResultDto>>(`${this.baseUrl}/${importId}/retry`, {});
  }
}
