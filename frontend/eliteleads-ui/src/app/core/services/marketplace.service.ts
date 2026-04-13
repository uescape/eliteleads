import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  MarketplaceListing,
  MarketplaceListingsPage,
  MarketplaceFilter,
  CreditBalance
} from '../models/marketplace.model';

@Injectable({ providedIn: 'root' })
export class MarketplaceService {
  private readonly apiUrl = `${environment.apiUrl}/marketplace`;

  constructor(private http: HttpClient) {}

  getListings(params: {
    search?: string;
    page?: number;
    pageSize?: number;
    filters?: MarketplaceFilter | null;
  }): Observable<ApiResponse<MarketplaceListingsPage>> {
    let httpParams = new HttpParams()
      .set('page', (params.page ?? 1).toString())
      .set('pageSize', (params.pageSize ?? 20).toString());

    if (params.search?.trim()) {
      httpParams = httpParams.set('search', params.search.trim());
    }
    if (params.filters) {
      const nonNull = Object.fromEntries(
        Object.entries(params.filters).filter(([, v]) => v != null && v !== '')
      );
      if (Object.keys(nonNull).length > 0) {
        httpParams = httpParams.set('filters', JSON.stringify(nonNull));
      }
    }

    return this.http.get<ApiResponse<MarketplaceListingsPage>>(
      `${this.apiUrl}/listings`,
      { params: httpParams }
    );
  }

  acquireLead(leadId: number): Observable<ApiResponse<any>> {
    return this.http.post<ApiResponse<any>>(
      `${this.apiUrl}/leads/${leadId}/acquire`,
      {}
    );
  }

  getCreditBalance(): Observable<ApiResponse<CreditBalance>> {
    return this.http.get<ApiResponse<CreditBalance>>(`${this.apiUrl}/credits`);
  }
}
