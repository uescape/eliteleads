import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import {
  PlatformOverviewDto, AgencySummaryDto, AgencyDetailDto
} from '../models/super-admin.model';

@Injectable({ providedIn: 'root' })
export class SuperAdminService {
  private readonly base = `${environment.apiUrl}/super-admin`;

  constructor(private http: HttpClient) {}

  getOverview(): Observable<ApiResponse<PlatformOverviewDto>> {
    return this.http.get<ApiResponse<PlatformOverviewDto>>(`${this.base}/overview`);
  }

  getAgencies(): Observable<ApiResponse<AgencySummaryDto[]>> {
    return this.http.get<ApiResponse<AgencySummaryDto[]>>(`${this.base}/agencies`);
  }

  getAgencyDetail(id: number): Observable<ApiResponse<AgencyDetailDto>> {
    return this.http.get<ApiResponse<AgencyDetailDto>>(`${this.base}/agencies/${id}`);
  }

  updateAgencyPlan(id: number, planId: number): Observable<ApiResponse<boolean>> {
    return this.http.put<ApiResponse<boolean>>(`${this.base}/agencies/${id}/plan`, { planId });
  }

  overrideAgencyQuota(id: number, newQuotaUsed: number): Observable<ApiResponse<boolean>> {
    return this.http.put<ApiResponse<boolean>>(`${this.base}/agencies/${id}/quota`, { newQuotaUsed });
  }

  adjustAgencyCredit(id: number, amount: number, reason: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`${this.base}/agencies/${id}/credit`, { amount, reason });
  }
}
