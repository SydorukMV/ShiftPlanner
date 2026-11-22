import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResponse, Shift, ShiftDetails, ShiftInput, ShiftQuery, ShiftType, WorkZone } from './shift';

@Injectable({
  providedIn: 'root'
})
export class ShiftApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/shifts`;

  getAll(query: ShiftQuery): Observable<PagedResponse<Shift>> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sortBy', 'startsAt');

    if (query.zoneId) {
      params = params.set('zoneId', query.zoneId);
    }
    if (query.status) {
      params = params.set('status', query.status);
    }
    if (query.from) {
      params = params.set('from', query.from);
    }
    if (query.onlyUnderstaffed) {
      params = params.set('onlyUnderstaffed', true);
    }

    return this.http.get<PagedResponse<Shift>>(this.baseUrl, { params });
  }

  getById(id: number): Observable<ShiftDetails> {
    return this.http.get<ShiftDetails>(`${this.baseUrl}/${id}`);
  }

  create(input: ShiftInput): Observable<ShiftDetails> {
    return this.http.post<ShiftDetails>(this.baseUrl, input);
  }

  update(id: number, input: ShiftInput, version: string): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, { ...input, version });
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  getWorkZones(): Observable<WorkZone[]> {
    return this.http.get<WorkZone[]>(`${environment.apiUrl}/reference/work-zones`);
  }

  getShiftTypes(): Observable<ShiftType[]> {
    return this.http.get<ShiftType[]>(`${environment.apiUrl}/reference/shift-types`);
  }
}
