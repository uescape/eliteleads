import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { MarketplaceConfigDto } from '../models/super-admin.model';

export interface UpdateMarketplaceConfigDto {
  creditsEarnedPerPublish: number;
  quotaBoostPerPublish: number;
  costToAcquireLead: number;
  minContributionRatio: number;
  isMarketplaceEnabled: boolean;
}

@Injectable({ providedIn: 'root' })
export class MarketplaceConfigService {
  private readonly base = `${environment.apiUrl}/marketplace/config`;

  constructor(private http: HttpClient) {}

  get(): Observable<ApiResponse<MarketplaceConfigDto>> {
    return this.http.get<ApiResponse<MarketplaceConfigDto>>(this.base);
  }

  update(dto: UpdateMarketplaceConfigDto): Observable<ApiResponse<MarketplaceConfigDto>> {
    return this.http.put<ApiResponse<MarketplaceConfigDto>>(this.base, dto);
  }
}
