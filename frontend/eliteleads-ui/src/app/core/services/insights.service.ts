import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { AgencyPerformance, LeadVelocity, ConversionReports } from '../models/insights.model';

@Injectable({ providedIn: 'root' })
export class InsightsService {
  private readonly base = `${environment.apiUrl}/insights`;

  constructor(private http: HttpClient) {}

  getAgencyPerformance(from: string, to: string): Observable<ApiResponse<AgencyPerformance>> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<ApiResponse<AgencyPerformance>>(`${this.base}/agency-performance`, { params });
  }

  getLeadVelocity(from: string, to: string): Observable<ApiResponse<LeadVelocity>> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<ApiResponse<LeadVelocity>>(`${this.base}/lead-velocity`, { params });
  }

  getConversionReports(from: string, to: string): Observable<ApiResponse<ConversionReports>> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<ApiResponse<ConversionReports>>(`${this.base}/conversion-reports`, { params });
  }
}
