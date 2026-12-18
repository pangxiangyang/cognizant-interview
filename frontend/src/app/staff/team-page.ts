import { Component, inject } from '@angular/core';
import { Api } from '../api/api';
import { getLiability, getWorkload } from '../api/functions';
import { polled } from '../core/polled';
import { MoneyPipe } from '../shared/money.pipe';

@Component({
  selector: 'app-team-page',
  imports: [MoneyPipe],
  template: `
    <div class="page-head"><h1>Team</h1></div>
    @if (workload.error() ?? liability.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }

    <section class="stack" aria-labelledby="liability">
      <h2 id="liability">Outstanding liability</h2>
      <p class="muted">
        What we may still have to pay on open claims. Unassessed claims count at the claimant’s own
        estimate.
      </p>
      <div class="table-scroll">
        <table>
          <thead>
            <tr>
              <th>Market</th>
              <th class="num">Unassessed</th>
              <th class="num">Reserved</th>
              <th class="num">Approved, not paid</th>
              <th class="num">Total</th>
            </tr>
          </thead>
          <tbody>
            @for (row of liability.value(); track row.market + row.currency) {
              <tr>
                <th scope="row">{{ row.market }}</th>
                <td class="num">{{ row.unassessed | money: row.currency }}</td>
                <td class="num">{{ row.reserved | money: row.currency }}</td>
                <td class="num">{{ row.approvedUnpaid | money: row.currency }}</td>
                <td class="num">
                  <strong>{{ row.total! | money: row.currency }}</strong>
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="5">{{ liability.value() ? 'No open claims.' : 'Loading…' }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </section>

    @if (workload.value(); as team) {
      <section class="stack" aria-labelledby="workload">
        <h2 id="workload">Workload</h2>
        <p>
          {{ team.unassigned }} waiting in the queue
          @if (team.unassignedOverdue) {
            , <span class="late">{{ team.unassignedOverdue }} overdue</span>
          }
          .
        </p>
        <div class="table-scroll">
          <table>
            <thead>
              <tr>
                <th>Officer</th>
                <th class="num">Under review</th>
                <th class="num">Waiting on claimant</th>
                <th class="num">Approved, not paid</th>
                <th class="num">Overdue</th>
                <th class="num">Paid</th>
                <th class="num">Average days to pay</th>
              </tr>
            </thead>
            <tbody>
              @for (o of team.officers; track o.officerName) {
                <tr>
                  <th scope="row">{{ o.officerName }}</th>
                  <td class="num">{{ o.underReview }}</td>
                  <td class="num">{{ o.waitingOnClaimant }}</td>
                  <td class="num">{{ o.awaitingPayment }}</td>
                  <td class="num" [class.late]="o.overdue > 0">{{ o.overdue }}</td>
                  <td class="num">{{ o.settled }}</td>
                  <td class="num">{{ o.averageDaysToSettle ?? 'None yet' }}</td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="7">No officer has picked up a claim yet.</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
    }
  `,
  styles: `
    section + section {
      margin-top: 2.5rem;
    }
  `,
})
export class TeamPage {
  private readonly api = inject(Api);
  protected readonly workload = polled(() => this.api.invoke(getWorkload));
  protected readonly liability = polled(() => this.api.invoke(getLiability));
}
