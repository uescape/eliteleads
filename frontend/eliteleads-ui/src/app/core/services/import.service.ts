import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ImportLogDto,
  ImportResultDto,
  AsyncImportAcceptedDto,
  ImportJobDto,
  CsvPreviewDto,
  UploadResponse,
  PagedResult,
  ApiResponse
} from '../models/data-integration.model';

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

export interface PagedJobResponse {
  success: boolean;
  data: {
    items: ImportJobDto[];
    totalCount: number;
    page: number;
    pageSize: number;
  };
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ImportService {
  private readonly baseUrl = `${environment.apiUrl}/import`;

  constructor(private http: HttpClient) {}

  /** Get import history for the current user */
  getHistory(page: number = 1, pageSize: number = 20): Observable<PagedImportResponse> {
    return this.http.get<PagedImportResponse>(
      `${this.baseUrl}/history?page=${page}&pageSize=${pageSize}`
    );
  }

  /**
   * Preview the first 10 rows of a CSV file without importing.
   * Returns validation results and duplicate warnings.
   */
  previewCsv(file: File): Observable<ApiResponse<CsvPreviewDto>> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ApiResponse<CsvPreviewDto>>(`${this.baseUrl}/preview`, formData);
  }

  /**
   * Upload and import a CSV file.
   * - Files < 1000 rows: processed synchronously, returns ImportResultDto.
   * - Files >= 1000 rows: queued, returns AsyncImportAcceptedDto with importJobId.
   */
  uploadCsv(file: File, columnMapId?: number): Observable<UploadResponse> {
    const formData = new FormData();
    formData.append('file', file);
    if (columnMapId) {
      formData.append('columnMapId', columnMapId.toString());
    }
    return this.http.post<UploadResponse>(`${this.baseUrl}/upload`, formData);
  }

  /** Retry a previously failed import */
  retryImport(importId: number): Observable<ApiResponse<ImportResultDto>> {
    return this.http.post<ApiResponse<ImportResultDto>>(`${this.baseUrl}/${importId}/retry`, {});
  }

  /** Get paged list of background import jobs */
  getJobs(page: number = 1, pageSize: number = 20): Observable<PagedJobResponse> {
    return this.http.get<PagedJobResponse>(
      `${this.baseUrl}/jobs?page=${page}&pageSize=${pageSize}`
    );
  }

  /** Poll status of a single background import job */
  getJobStatus(jobId: number): Observable<ApiResponse<ImportJobDto>> {
    return this.http.get<ApiResponse<ImportJobDto>>(`${this.baseUrl}/jobs/${jobId}`);
  }

  /** Cancel a queued or running background import job */
  cancelJob(jobId: number): Observable<ApiResponse<{ importJobId: number }>> {
    return this.http.post<ApiResponse<{ importJobId: number }>>(
      `${this.baseUrl}/jobs/${jobId}/cancel`,
      {}
    );
  }
}
