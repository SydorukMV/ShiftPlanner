import { Routes } from '@angular/router';
import { roleGuard } from '../../core/auth/role-guard';
import { ShiftDetailsPage } from './shift-details-page/shift-details-page';
import { ShiftFormPage } from './shift-form-page/shift-form-page';
import { shiftResolver } from './shift-resolver';
import { ShiftsPage } from './shifts-page/shifts-page';

export const SHIFT_ROUTES: Routes = [
  { path: '', component: ShiftsPage, title: 'Графік змін' },
  {
    path: 'new',
    component: ShiftFormPage,
    canActivate: [roleGuard('manager', 'admin')],
    title: 'Нова зміна'
  },
  {
    path: ':id',
    component: ShiftDetailsPage,
    resolve: { shift: shiftResolver },
    title: 'Деталі зміни'
  },
  {
    path: ':id/edit',
    component: ShiftFormPage,
    canActivate: [roleGuard('manager', 'admin')],
    resolve: { shift: shiftResolver },
    title: 'Редагування зміни'
  }
];
