import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { PagedResult } from '../models/lead.model';
import {
  CampaignResponseDto,
  CreateCampaignDto,
  UpdateCampaignDto,
  CampaignProgressDto
} from '../models/campaign.model';

@Injectable({ providedIn: 'root' })
export class CampaignService {
  private readonly apiUrl = `${environment.apiUrl}/campaigns`;

  constructor(private http: HttpClient) {}

  getCampaigns(page = 1, pageSize = 20): Observable<ApiResponse<PagedResult<CampaignResponseDto>>> {
    const params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    return this.http.get<ApiResponse<PagedResult<CampaignResponseDto>>>(this.apiUrl, { params });
  }

  getCampaign(id: number): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.get<ApiResponse<CampaignResponseDto>>(`${this.apiUrl}/${id}`);
  }

  createCampaign(dto: CreateCampaignDto): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.post<ApiResponse<CampaignResponseDto>>(this.apiUrl, dto);
  }

  updateCampaign(id: number, dto: UpdateCampaignDto): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.put<ApiResponse<CampaignResponseDto>>(`${this.apiUrl}/${id}`, dto);
  }

  deleteCampaign(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }

  addLead(campaignId: number, acquisitionId: number): Observable<ApiResponse<void>> {
    return this.http.post<ApiResponse<void>>(
      `${this.apiUrl}/${campaignId}/leads/${acquisitionId}`, {}
    );
  }

  removeLead(campaignId: number, acquisitionId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(
      `${this.apiUrl}/${campaignId}/leads/${acquisitionId}`
    );
  }

  getById(id: number): Observable<ApiResponse<CampaignResponseDto>> {
    return this.http.get<ApiResponse<CampaignResponseDto>>(`${this.apiUrl}/${id}`);
  }

  getProgress(id: number): Observable<ApiResponse<CampaignProgressDto>> {
    return this.http.get<ApiResponse<CampaignProgressDto>>(`${this.apiUrl}/${id}/progress`);
  }
}
