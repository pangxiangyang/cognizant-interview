import { Routes } from '@angular/router';
import { StaffClaimPage } from './staff-claim-page';
import { StaffListPage } from './staff-list-page';
import { TeamPage } from './team-page';

export const staffRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'queue' },
  {
    path: 'queue',
    title: 'Queue | Motor claims',
    component: StaffListPage,
    data: { list: 'queue' },
  },
  {
    path: 'claims',
    title: 'My claims | Motor claims',
    component: StaffListPage,
    data: { list: 'mine' },
  },
  { path: 'claims/:id', title: 'Claim | Motor claims', component: StaffClaimPage },
  { path: 'team', title: 'Team | Motor claims', component: TeamPage },
];
