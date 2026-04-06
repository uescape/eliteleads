import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { AgencyDashboardDto } from '../models/agency-dashboard.model';

@Injectable({ providedIn: 'root' })
export class AgencyDashboardService {
  private readonly apiUrl = `${environment.apiUrl}/agency-dashboard`;

  constructor(private http: HttpClient) {}

  getDashboard(): Observable<ApiResponse<AgencyDashboardDto>> {
    return this.http.get<ApiResponse<AgencyDashboardDto>>(this.apiUrl);
  }
}
