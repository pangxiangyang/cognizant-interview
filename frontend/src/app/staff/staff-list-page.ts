import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api } from '../api/api';
import { getAssignedClaims, getQueue } from '../api/functions';
import { polled } from '../core/polled';
import { ClaimIdPipe } from '../shared/claim-id.pipe';
import { MoneyPipe } from '../shared/money.pipe';
import { StatusTag } from '../shared/status-tag';

const LISTS = {
  queue: {
    heading: 'Queue',
    empty: 'The queue is empty. New claims appear here as they come in.',
    load: getQueue,
  },
  mine: {
    heading: 'My claims',
    empty: 'You have no claims yet. Pick one up from the queue.',
    load: getAssignedClaims,
  },
};

/** The unassigned queue and the officer's own claims are the same table over different data. */
@Component({
  selector: 'app-staff-list-page',
  imports: [ClaimIdPipe, DatePipe, MoneyPipe, RouterLink, StatusTag],
  template: `
    <div class="page-head">
      <h1>{{ list.heading }}</h1>
    </div>
    @if (claims.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }

    @if (claims.value(); as rows) {
      @if (rows.length) {
        <div class="table-scroll">
          <table>
            <thead>
              <tr>
                <th>Claim ID</th>
                <th>What happened</th>
                <th>Claimant</th>
                <th>Market</th>
                <th>Submitted</th>
                <th>Status</th>
                <th class="num">Claimant’s estimate</th>
              </tr>
            </thead>
            <tbody>
              @for (c of rows; track c.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/staff/claims', c.id]">{{ c.id | claimId }}</a>
                  </td>
                  <td class="what">
                    <a [routerLink]="['/staff/claims', c.id]">{{ c.description }}</a>
                  </td>
                  <td>{{ c.claimantName }}</td>
                  <td>{{ c.market }}</td>
                  <td class="date">
                    {{ c.submittedAt | date: 'd MMM y' }}
                    @if (c.isOverdue) {
                      <div class="late">Overdue</div>
                    }
                  </td>
                  <td><app-status [status]="c.status" role="Officer" /></td>
                  <td class="num">{{ c.estimatedAmount | money: c.currency }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      } @else {
        <p class="panel">{{ list.empty }}</p>
      }
    }
  `,
  styles: `
    .what {
      min-width: 14rem;
      max-width: 24rem;
      overflow-wrap: anywhere;
    }
    .date {
      white-space: nowrap;
    }
  `,
})
export class StaffListPage {
  private readonly api = inject(Api);
  protected readonly list =
    LISTS[inject(ActivatedRoute).snapshot.data['list'] as keyof typeof LISTS];
  protected readonly claims = polled(() => this.api.invoke(this.list.load));
}
