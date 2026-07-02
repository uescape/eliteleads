import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { AgencyDashboardDto, AgencyMember, AgencySettings, AddMemberRequest } from '../models/agency-dashboard.model';

@Injectable({ providedIn: 'root' })
export class AgencyDashboardService {
  private readonly dashboardUrl = `${environment.apiUrl}/agency-dashboard`;
  private readonly agenciesUrl = `${environment.apiUrl}/agencies`;

  constructor(private http: HttpClient) {}

  getDashboard(): Observable<ApiResponse<AgencyDashboardDto>> {
    return this.http.get<ApiResponse<AgencyDashboardDto>>(this.dashboardUrl);
  }

  getSettings(): Observable<ApiResponse<AgencySettings>> {
    return this.http.get<ApiResponse<AgencySettings>>(`${this.agenciesUrl}/me`);
  }

  updateSettings(agencyName: string): Observable<ApiResponse<void>> {
    return this.http.put<ApiResponse<void>>(`${this.agenciesUrl}/me`, { agencyName });
  }

  getMembers(): Observable<ApiResponse<AgencyMember[]>> {
    return this.http.get<ApiResponse<AgencyMember[]>>(`${this.agenciesUrl}/members`);
  }

  addMember(req: AddMemberRequest): Observable<ApiResponse<AgencyMember>> {
    return this.http.post<ApiResponse<AgencyMember>>(`${this.agenciesUrl}/members`, req);
  }

  toggleMemberStatus(memberId: number, isActive: boolean): Observable<ApiResponse<void>> {
    return this.http.patch<ApiResponse<void>>(`${this.agenciesUrl}/members/${memberId}/status`, { isActive });
  }
}
