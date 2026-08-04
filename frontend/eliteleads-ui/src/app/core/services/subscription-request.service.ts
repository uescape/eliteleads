import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { SubscriptionRequestDto } from '../models/subscription-request.model';

@Injectable({ providedIn: 'root' })
export class SubscriptionRequestService {
  private readonly base = `${environment.apiUrl}/subscription-requests`;
  private readonly superAdminBase = `${environment.apiUrl}/super-admin/subscription-requests`;

  constructor(private http: HttpClient) {}

  create(requestedPlanId: number, requestedAgencyName?: string): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.post<ApiResponse<SubscriptionRequestDto>>(this.base, { requestedPlanId, requestedAgencyName });
  }

  getMine(): Observable<ApiResponse<SubscriptionRequestDto[]>> {
    return this.http.get<ApiResponse<SubscriptionRequestDto[]>>(`${this.base}/mine`);
  }

  getPending(): Observable<ApiResponse<SubscriptionRequestDto[]>> {
    return this.http.get<ApiResponse<SubscriptionRequestDto[]>>(this.superAdminBase);
  }

  approve(id: number): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.put<ApiResponse<SubscriptionRequestDto>>(`${this.superAdminBase}/${id}/approve`, {});
  }

  reject(id: number, reason: string): Observable<ApiResponse<SubscriptionRequestDto>> {
    return this.http.put<ApiResponse<SubscriptionRequestDto>>(`${this.superAdminBase}/${id}/reject`, { reason });
  }
}
