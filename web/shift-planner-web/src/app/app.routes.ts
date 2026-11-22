import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth-guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'shifts' },
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login-page/login-page').then(m => m.LoginPage),
    title: 'Вхід'
  },
  {
    path: 'forbidden',
    loadComponent: () => import('./features/auth/forbidden-page/forbidden-page').then(m => m.ForbiddenPage),
    title: 'Доступ заборонено'
  },
  {
    path: 'shifts',
    canActivate: [authGuard],
    loadChildren: () => import('./features/shifts/shifts.routes').then(m => m.SHIFT_ROUTES)
  },
  {
    path: 'schedule',
    canActivate: [authGuard],
    loadComponent: () => import('./features/schedule/my-schedule-page/my-schedule-page').then(m => m.MySchedulePage),
    title: 'Мій графік'
  },
  {
    path: '**',
    loadComponent: () => import('./features/not-found/not-found-page/not-found-page').then(m => m.NotFoundPage),
    title: 'Сторінку не знайдено'
  }
];
