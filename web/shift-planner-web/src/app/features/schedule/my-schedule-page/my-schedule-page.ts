import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { problemMessage } from '../../../core/http/problem-details';
import { ShiftStatusPipe } from '../../../shared/shift-status-pipe';
import { StatePanel } from '../../../shared/state-panel/state-panel';
import { ScheduleApiService } from '../schedule-api-service';
import { ScheduleItem } from '../schedule-item';

type ScheduleState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; items: ScheduleItem[] };

@Component({
  imports: [DatePipe, ShiftStatusPipe, StatePanel],
  selector: 'app-my-schedule-page',
  styleUrl: './my-schedule-page.css',
  templateUrl: './my-schedule-page.html',
})
export class MySchedulePage {
  private readonly api = inject(ScheduleApiService);
  private readonly reloadCounter = signal(0);

  protected readonly state = toSignal(
    toObservable(this.reloadCounter).pipe(
      switchMap(() => this.api.getMySchedule().pipe(
        map(items => ({ status: 'success', items }) as ScheduleState),
        catchError(error => of({ status: 'error', message: problemMessage(error) } as ScheduleState)),
        startWith({ status: 'loading' } as ScheduleState)
      ))
    ),
    { initialValue: { status: 'loading' } as ScheduleState }
  );

  reload(): void {
    this.reloadCounter.update(value => value + 1);
  }
}
