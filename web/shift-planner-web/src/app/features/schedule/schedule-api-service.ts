import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ScheduleItem } from './schedule-item';

@Injectable({
  providedIn: 'root'
})
export class ScheduleApiService {
  private readonly http = inject(HttpClient);

  getMySchedule(): Observable<ScheduleItem[]> {
    return this.http.get<ScheduleItem[]>(`${environment.apiUrl}/me/schedule`);
  }
}
