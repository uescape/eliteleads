import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';

export interface ImportResult {
  totalRows: number;
  succeeded: number;
  failed: number;
  errors: string[];
}

@Injectable({ providedIn: 'root' })
export class PlatformLeadsService {
  private readonly base = `${environment.apiUrl}/leads/platform-import`;

  constructor(private http: HttpClient) {}

  upload(file: File): Observable<ApiResponse<ImportResult>> {
    const formData = new FormData();
    formData.append('file', file);
    return this.http.post<ApiResponse<ImportResult>>(this.base, formData);
  }
}
