import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ShiftApiService } from '../shift-api-service';
import { ShiftFormPage } from './shift-form-page';

describe('ShiftFormPage', () => {
  const api = {
    getWorkZones: () => of([{ id: 1, name: 'Каса', description: null }]),
    getShiftTypes: () => of([{ id: 1, name: 'Ранкова', startTime: '06:00:00', durationHours: 8 }]),
    create: vi.fn()
  };

  beforeEach(() => {
    api.create.mockReset();
    TestBed.configureTestingModule({
      imports: [ShiftFormPage],
      providers: [provideRouter([]), { provide: ShiftApiService, useValue: api }]
    });
  });

  function createForm() {
    const fixture = TestBed.createComponent(ShiftFormPage);
    fixture.detectChanges();
    return fixture.componentInstance as unknown as { form: ShiftFormPage['form']; submit(): void; serverError(): string | null };
  }

  it('should be invalid until required fields are filled and should not call API', () => {
    const page = createForm();
    page.submit();
    expect(page.form.invalid).toBe(true);
    expect(page.form.controls.workZoneId.hasError('min')).toBe(true);
    expect(page.form.controls.startsAt.hasError('required')).toBe(true);
    expect(api.create).not.toHaveBeenCalled();
  });

  it('should apply client validators for time and employee count', () => {
    const page = createForm();
    page.form.patchValue({ workZoneId: 1, shiftTypeId: 1, startsAt: '2026-12-01T06:30', requiredEmployees: 25 });
    expect(page.form.controls.startsAt.hasError('onTheHour')).toBe(true);
    expect(page.form.controls.requiredEmployees.hasError('max')).toBe(true);

    page.form.patchValue({ startsAt: '2026-12-01T06:00', requiredEmployees: 2 });
    expect(page.form.valid).toBe(true);
  });

  it('should show server-side validation error returned with 409', () => {
    api.create.mockReturnValue(throwError(() => new HttpErrorResponse({
      status: 409,
      error: { status: 409, title: 'Конфлікт', detail: 'У цій зоні вже є зміна, що починається 01.12.2026 06:00.' }
    })));
    const page = createForm();
    page.form.setValue({ workZoneId: 1, shiftTypeId: 1, startsAt: '2026-12-01T06:00', requiredEmployees: 2, status: 'Draft' });

    page.submit();

    expect(api.create).toHaveBeenCalledOnce();
    expect(page.form.controls.startsAt.getError('server')).toContain('вже є зміна');
    expect(page.serverError()).toBeNull();
  });
});
