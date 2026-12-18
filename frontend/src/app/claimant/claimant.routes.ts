import { Routes } from '@angular/router';
import { MyClaimPage } from './my-claim-page';
import { MyClaimsPage } from './my-claims-page';
import { NewClaimPage } from './new-claim-page';

export const claimantRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'claims' },
  { path: 'claims', title: 'My claims | Motor claims', component: MyClaimsPage },
  { path: 'claims/new', title: 'Report an incident | Motor claims', component: NewClaimPage },
  { path: 'claims/:id', title: 'Your claim | Motor claims', component: MyClaimPage },
];
