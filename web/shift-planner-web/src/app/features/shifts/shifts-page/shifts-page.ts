import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { AuthService } from '../../../core/auth/auth-service';
import { problemMessage } from '../../../core/http/problem-details';
import { ShiftStatusPipe } from '../../../shared/shift-status-pipe';
import { StatePanel } from '../../../shared/state-panel/state-panel';
import { Understaffed } from '../../../shared/understaffed';
import { PagedResponse, SHIFT_STATUSES, Shift, ShiftQuery, ShiftStatus } from '../shift';
import { ShiftApiService } from '../shift-api-service';

type ListState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'success'; data: PagedResponse<Shift> };

@Component({
  imports: [RouterLink, DatePipe, ShiftStatusPipe, StatePanel, Understaffed],
  selector: 'app-shifts-page',
  styleUrl: './shifts-page.css',
  templateUrl: './shifts-page.html',
})
export class ShiftsPage {
  private readonly api = inject(ShiftApiService);
  protected readonly authService = inject(AuthService);
  protected readonly statuses = SHIFT_STATUSES;
  protected readonly zones = toSignal(this.api.getWorkZones(), { initialValue: [] });

  protected readonly zoneId = signal<number | null>(null);
  protected readonly status = signal<ShiftStatus | null>(null);
  protected readonly from = signal<string | null>(null);
  protected readonly onlyUnderstaffed = signal(false);
  protected readonly page = signal(1);
  protected readonly notice = signal<{ kind: 'success' | 'error'; text: string } | null>(null);
  private readonly reloadCounter = signal(0);

  private readonly query = computed<ShiftQuery & { reload: number }>(() => ({
    zoneId: this.zoneId(),
    status: this.status(),
    from: this.from(),
    onlyUnderstaffed: this.onlyUnderstaffed(),
    page: this.page(),
    pageSize: 10,
    reload: this.reloadCounter()
  }));

  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      switchMap(query => this.api.getAll(query).pipe(
        map(data => ({ status: 'success', data }) as ListState),
        catchError(error => of({ status: 'error', message: problemMessage(error) } as ListState)),
        startWith({ status: 'loading' } as ListState)
      ))
    ),
    { initialValue: { status: 'loading' } as ListState }
  );

  protected readonly canManage = computed(() => this.authService.hasRole('manager', 'admin'));

  setZone(value: string): void {
    this.zoneId.set(value ? Number(value) : null);
    this.page.set(1);
  }

  setStatus(value: string): void {
    this.status.set(value ? value as ShiftStatus : null);
    this.page.set(1);
  }

  setFrom(value: string): void {
    this.from.set(value || null);
    this.page.set(1);
  }

  setUnderstaffed(value: boolean): void {
    this.onlyUnderstaffed.set(value);
    this.page.set(1);
  }

  reload(): void {
    this.reloadCounter.update(value => value + 1);
  }

  delete(shift: Shift): void {
    if (!confirm(`Видалити зміну «${shift.workZoneName}, ${shift.shiftTypeName}» #${shift.id}?`)) {
      return;
    }

    this.api.delete(shift.id).subscribe({
      next: () => {
        this.notice.set({ kind: 'success', text: `Зміну #${shift.id} видалено.` });
        this.reload();
      },
      error: error => this.notice.set({ kind: 'error', text: problemMessage(error) })
    });
  }
}
