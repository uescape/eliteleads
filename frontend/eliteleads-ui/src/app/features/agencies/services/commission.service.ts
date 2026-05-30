import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { CommissionSummary, CommissionTransactionsPage } from '../models/commission.model';

@Injectable({ providedIn: 'root' })
export class CommissionService {
  private readonly base = `${environment.apiUrl}/agencies/commissions`;

  constructor(private http: HttpClient) {}

  getSummary(): Observable<ApiResponse<CommissionSummary>> {
    return this.http.get<ApiResponse<CommissionSummary>>(`${this.base}/summary`);
  }

  getTransactions(page = 1, pageSize = 20): Observable<ApiResponse<CommissionTransactionsPage>> {
    return this.http.get<ApiResponse<CommissionTransactionsPage>>(
      `${this.base}/transactions?page=${page}&pageSize=${pageSize}`
    );
  }
}
