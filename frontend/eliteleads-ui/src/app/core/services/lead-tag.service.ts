import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { LeadTagModel, CreateLeadTagDto } from '../models/lead-tag.model';

@Injectable({ providedIn: 'root' })
export class LeadTagService {
  private readonly apiUrl = `${environment.apiUrl}/lead-tags`;

  constructor(private http: HttpClient) {}

  getTags(): Observable<ApiResponse<LeadTagModel[]>> {
    return this.http.get<ApiResponse<LeadTagModel[]>>(this.apiUrl);
  }

  createTag(dto: CreateLeadTagDto): Observable<ApiResponse<LeadTagModel>> {
    return this.http.post<ApiResponse<LeadTagModel>>(this.apiUrl, dto);
  }

  deleteTag(tagId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${tagId}`);
  }
}
