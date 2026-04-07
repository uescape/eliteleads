import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../core/models/api-response.model';
import { FieldMaskingConfigDto } from '../models/super-admin.model';

export interface UpsertMaskingConfigDto {
  entityName: string;
  fieldName: string;
  maskingFormat: string;
  maskPattern: string | null;
  appliesToPlans: string;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class MaskingConfigService {
  private readonly base = `${environment.apiUrl}/masking-config`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<ApiResponse<FieldMaskingConfigDto[]>> {
    return this.http.get<ApiResponse<FieldMaskingConfigDto[]>>(this.base);
  }

  create(dto: UpsertMaskingConfigDto): Observable<ApiResponse<FieldMaskingConfigDto>> {
    return this.http.post<ApiResponse<FieldMaskingConfigDto>>(this.base, dto);
  }

  update(id: number, dto: UpsertMaskingConfigDto): Observable<ApiResponse<FieldMaskingConfigDto>> {
    return this.http.put<ApiResponse<FieldMaskingConfigDto>>(`${this.base}/${id}`, dto);
  }

  delete(id: number): Observable<ApiResponse<boolean>> {
    return this.http.delete<ApiResponse<boolean>>(`${this.base}/${id}`);
  }
}
