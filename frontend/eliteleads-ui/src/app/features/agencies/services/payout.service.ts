import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { PayoutRecordsPage } from '../models/payout.model';

@Injectable({ providedIn: 'root' })
export class PayoutService {
  private readonly base = `${environment.apiUrl}/agencies/payouts`;

  constructor(private http: HttpClient) {}

  getPayouts(page = 1, pageSize = 20, status?: string): Observable<ApiResponse<PayoutRecordsPage>> {
    let url = `${this.base}?page=${page}&pageSize=${pageSize}`;
    if (status) url += `&status=${encodeURIComponent(status)}`;
    return this.http.get<ApiResponse<PayoutRecordsPage>>(url);
  }
}
