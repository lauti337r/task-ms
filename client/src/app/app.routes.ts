import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth-guard';

/** Every page is lazy-loaded; guards keep anonymous users out of /tasks. */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'tasks' },
  {
    path: 'login',
    title: 'Log in · TaskTracker',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login').then((m) => m.Login),
  },
  {
    path: 'register',
    title: 'Create an account · TaskTracker',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register').then((m) => m.Register),
  },
  {
    path: 'tasks',
    title: 'My tasks · TaskTracker',
    canActivate: [authGuard],
    loadComponent: () => import('./features/tasks/tasks-page').then((m) => m.TasksPage),
  },
  { path: '**', redirectTo: 'tasks' },
];
