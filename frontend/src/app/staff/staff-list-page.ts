import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { skip } from 'rxjs';
import { Api } from '../api/api';
import { getAssignedClaims, getQueue } from '../api/functions';
import { QueuePage } from '../api/models';
import { polled } from '../core/polled';
import { ClaimIdPipe } from '../shared/claim-id.pipe';
import { MoneyPipe } from '../shared/money.pipe';
import { StatusTag } from '../shared/status-tag';

interface List {
  heading: string;
  empty: string;
  load: (api: Api, after?: string) => Promise<QueuePage>;
}

const LISTS: Record<'queue' | 'mine', List> = {
  queue: {
    heading: 'Queue',
    empty: 'The queue is empty. New claims appear here as they come in.',
    load: (api, after) => api.invoke(getQueue, { after }),
  },
  mine: {
    heading: 'My claims',
    empty: 'You have no claims yet. Pick one up from the queue.',
    load: async (api) => ({ claims: await api.invoke(getAssignedClaims), next: null }),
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
    @if (page.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }

    @if (page.value(); as current) {
      @if (current.claims.length) {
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
              @for (c of current.claims; track c.id) {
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
        <p class="panel">{{ after() ? 'There are no more claims after this.' : list.empty }}</p>
      }
      @if (after() || current.next) {
        <nav class="pages" aria-label="Pages">
          @if (after()) {
            <a routerLink=".">Back to the first page</a>
          }
          @if (current.next; as next) {
            <a class="next" routerLink="." [queryParams]="{ after: next }">Next page</a>
          }
        </nav>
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
    .pages {
      display: flex;
      margin-top: 1rem;
    }
    .next {
      margin-left: auto;
    }
  `,
})
export class StaffListPage {
  private readonly api = inject(Api);
  private readonly route = inject(ActivatedRoute);
  protected readonly list = LISTS[this.route.snapshot.data['list'] as keyof typeof LISTS];
  /** The last claim of the page before this one. It is in the address, so the back button works. */
  protected readonly after = signal(this.afterInAddress());
  protected readonly page = polled(() => this.list.load(this.api, this.after()));

  constructor() {
    // The first page load is already covered by polled()
    this.route.queryParamMap.pipe(skip(1), takeUntilDestroyed()).subscribe(() => {
      this.after.set(this.afterInAddress());
      void this.page.refresh();
    });
  }

  private afterInAddress(): string | undefined {
    return this.route.snapshot.queryParamMap.get('after') ?? undefined;
  }
}
