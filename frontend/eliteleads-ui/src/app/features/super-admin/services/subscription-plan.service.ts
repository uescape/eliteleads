import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { SubscriptionPlanDto } from '../models/super-admin.model';

@Injectable({ providedIn: 'root' })
export class SubscriptionPlanService {
  private readonly base = `${environment.apiUrl}/subscription-plans`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<ApiResponse<SubscriptionPlanDto[]>> {
    return this.http.get<ApiResponse<SubscriptionPlanDto[]>>(this.base);
  }

  update(planId: number, dto: Omit<SubscriptionPlanDto, 'planId' | 'planName'>): Observable<ApiResponse<SubscriptionPlanDto>> {
    return this.http.put<ApiResponse<SubscriptionPlanDto>>(`${this.base}/${planId}`, dto);
  }

  delete(planId: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.base}/${planId}`);
  }
}
