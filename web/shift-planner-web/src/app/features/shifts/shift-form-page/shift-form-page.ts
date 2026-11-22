import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, map } from 'rxjs';
import { ProblemDetails, problemMessage } from '../../../core/http/problem-details';
import { ShiftStatusPipe } from '../../../shared/shift-status-pipe';
import { SHIFT_STATUSES, ShiftDetails, ShiftInput, ShiftStatus } from '../shift';
import { ShiftApiService } from '../shift-api-service';
import { onTheHourValidator } from '../shift-validators';

type ShiftField = 'workZoneId' | 'shiftTypeId' | 'startsAt' | 'requiredEmployees' | 'status';

@Component({
  imports: [ReactiveFormsModule, RouterLink, ShiftStatusPipe],
  selector: 'app-shift-form-page',
  styleUrl: './shift-form-page.css',
  templateUrl: './shift-form-page.html',
})
export class ShiftFormPage implements OnInit {
  private readonly api = inject(ShiftApiService);
  private readonly router = inject(Router);

  readonly shift = input<ShiftDetails>();

  protected readonly zones = toSignal(this.api.getWorkZones(), { initialValue: [] });
  protected readonly shiftTypes = toSignal(this.api.getShiftTypes(), { initialValue: [] });
  protected readonly statuses = SHIFT_STATUSES;
  protected readonly isEdit = computed(() => this.shift() !== undefined);
  protected readonly saving = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    workZoneId: [0, [Validators.required, Validators.min(1)]],
    shiftTypeId: [0, [Validators.required, Validators.min(1)]],
    startsAt: ['', [Validators.required, onTheHourValidator]],
    requiredEmployees: [1, [Validators.required, Validators.min(1), Validators.max(20)]],
    status: ['Draft' as ShiftStatus, Validators.required]
  });

  ngOnInit(): void {
    const shift = this.shift();
    if (shift) {
      this.form.setValue({
        workZoneId: shift.workZoneId,
        shiftTypeId: shift.shiftTypeId,
        startsAt: shift.startsAt.slice(0, 16),
        requiredEmployees: shift.requiredEmployees,
        status: shift.status
      });
    }
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const input: ShiftInput = {
      workZoneId: Number(value.workZoneId),
      shiftTypeId: Number(value.shiftTypeId),
      startsAt: `${value.startsAt}:00`,
      requiredEmployees: value.requiredEmployees,
      status: value.status
    };

    this.saving.set(true);
    this.serverError.set(null);
    const shift = this.shift();
    const request: Observable<number> = shift
      ? this.api.update(shift.id, input, shift.version).pipe(map(() => shift.id))
      : this.api.create(input).pipe(map(created => created.id));

    request.subscribe({
      next: id => this.router.navigate(['/shifts', id]),
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        this.applyServerErrors(error);
      }
    });
  }

  protected hasError(control: ShiftField, error: string): boolean {
    const field = this.form.controls[control];
    return field.hasError(error) && (field.touched || field.dirty);
  }

  private applyServerErrors(error: HttpErrorResponse): void {
    const problem = error.error as ProblemDetails | null;
    if (error.status === 400 && problem?.errors) {
      for (const [key, messages] of Object.entries(problem.errors)) {
        const name = (key.charAt(0).toLowerCase() + key.slice(1)) as ShiftField;
        this.form.controls[name]?.setErrors({ server: messages.join(' ') });
      }
      return;
    }

    if (error.status === 409 && !this.shift()) {
      this.form.controls.startsAt.setErrors({ server: problemMessage(error) });
      return;
    }
    this.serverError.set(problemMessage(error));
  }
}
