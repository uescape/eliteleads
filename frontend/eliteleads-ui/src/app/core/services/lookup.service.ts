import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { Lookup, CreateLookupRequest, UpdateLookupRequest } from '../models/lookup.model';

@Injectable({ providedIn: 'root' })
export class LookupService {
  private readonly apiUrl = `${environment.apiUrl}/lookups`;

  constructor(private http: HttpClient) {}

  getTypeCodes(): Observable<ApiResponse<string[]>> {
    return this.http.get<ApiResponse<string[]>>(`${this.apiUrl}/types`);
  }

  getByTypeCode(typeCode: string, activeOnly = true): Observable<ApiResponse<Lookup[]>> {
    return this.http.get<ApiResponse<Lookup[]>>(`${this.apiUrl}/type/${typeCode}?activeOnly=${activeOnly}`);
  }

  getById(id: number): Observable<ApiResponse<Lookup>> {
    return this.http.get<ApiResponse<Lookup>>(`${this.apiUrl}/${id}`);
  }

  create(lookup: CreateLookupRequest): Observable<ApiResponse<Lookup>> {
    return this.http.post<ApiResponse<Lookup>>(this.apiUrl, lookup);
  }

  update(id: number, lookup: UpdateLookupRequest): Observable<ApiResponse<Lookup>> {
    return this.http.put<ApiResponse<Lookup>>(`${this.apiUrl}/${id}`, lookup);
  }

  delete(id: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${id}`);
  }
}
