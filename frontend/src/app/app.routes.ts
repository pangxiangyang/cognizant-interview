import { Routes } from '@angular/router';
import { onlyFor, onlySignedOut } from './core/guards';

// Each audience's pages are a separate download, so claimants never load the staff area
export const routes: Routes = [
  {
    path: 'login',
    title: 'Log in | Motor claims',
    canMatch: [onlySignedOut],
    loadComponent: () => import('./login/login').then((m) => m.Login),
  },
  {
    path: 'my',
    canMatch: [onlyFor('Claimant')],
    loadChildren: () => import('./claimant/claimant.routes').then((m) => m.claimantRoutes),
  },
  {
    path: 'staff',
    canMatch: [onlyFor('Officer')],
    loadChildren: () => import('./staff/staff.routes').then((m) => m.staffRoutes),
  },
  { path: '**', redirectTo: 'login' },
];
