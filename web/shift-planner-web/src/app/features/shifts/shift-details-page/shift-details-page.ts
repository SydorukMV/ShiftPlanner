import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth-service';
import { problemMessage } from '../../../core/http/problem-details';
import { ShiftStatusPipe } from '../../../shared/shift-status-pipe';
import { StatePanel } from '../../../shared/state-panel/state-panel';
import { ShiftDetails } from '../shift';
import { ShiftApiService } from '../shift-api-service';

@Component({
  imports: [RouterLink, DatePipe, ShiftStatusPipe, StatePanel],
  selector: 'app-shift-details-page',
  styleUrl: './shift-details-page.css',
  templateUrl: './shift-details-page.html',
})
export class ShiftDetailsPage {
  private readonly api = inject(ShiftApiService);
  private readonly router = inject(Router);
  protected readonly authService = inject(AuthService);

  readonly shift = input.required<ShiftDetails>();

  protected readonly missing = computed(() => this.shift().requiredEmployees - this.shift().assignments.length);
  protected readonly deleting = signal(false);
  protected readonly error = signal<string | null>(null);

  delete(): void {
    const shift = this.shift();
    if (!confirm(`Видалити зміну #${shift.id} разом із призначеннями?`)) {
      return;
    }

    this.deleting.set(true);
    this.error.set(null);
    this.api.delete(shift.id).subscribe({
      next: () => this.router.navigate(['/shifts']),
      error: error => {
        this.error.set(problemMessage(error));
        this.deleting.set(false);
      }
    });
  }
}
