import { inject } from '@angular/core';
import { RedirectCommand, ResolveFn, Router } from '@angular/router';
import { catchError, of } from 'rxjs';
import { ShiftDetails } from './shift';
import { ShiftApiService } from './shift-api-service';

export const shiftResolver: ResolveFn<ShiftDetails> = route => {
  const api = inject(ShiftApiService);
  const router = inject(Router);
  const id = Number(route.paramMap.get('id'));

  if (!Number.isInteger(id) || id <= 0) {
    return new RedirectCommand(router.parseUrl('/not-found'));
  }

  return api.getById(id).pipe(
    catchError(() => of(new RedirectCommand(router.parseUrl('/not-found'))))
  );
};
