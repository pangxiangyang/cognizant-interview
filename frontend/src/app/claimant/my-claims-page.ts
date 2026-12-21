import { DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../api/api';
import { getMyClaims, getMyNotifications } from '../api/functions';
import { polled } from '../core/polled';
import { ClaimIdPipe } from '../shared/claim-id.pipe';
import { MoneyPipe } from '../shared/money.pipe';
import { StatusTag } from '../shared/status-tag';

@Component({
  selector: 'app-my-claims-page',
  imports: [ClaimIdPipe, DatePipe, MoneyPipe, RouterLink, StatusTag],
  template: `
    <div class="page-head">
      <h1>My claims</h1>
      <a class="button" routerLink="/my/claims/new">Report an incident</a>
    </div>
    @if (claims.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }

    <div class="split">
      <section class="stack" aria-label="Claims">
        @for (claim of claims.value(); track claim.id) {
          <a
            class="panel claim"
            [class.call]="claim.status === 'InfoRequested'"
            [routerLink]="['/my/claims', claim.id]"
          >
            <h2>{{ claim.description }}</h2>
            <app-status [status]="claim.status" role="Claimant" />
            <span class="muted"
              >Claim {{ claim.id | claimId }}, reported
              {{ claim.submittedAt | date: 'd MMM y' }}</span
            >
            <span class="num">{{
              claim.approvedAmount ?? claim.estimatedAmount | money: claim.currency
            }}</span>
          </a>
        } @empty {
          @if (claims.value()) {
            <p class="panel">
              You have no claims. If something has happened to your car, report the incident to
              start one.
            </p>
          }
        }
      </section>

      <section aria-labelledby="updates" class="panel">
        <h2 id="updates">Updates</h2>
        <ul>
          @for (update of updates.value(); track $index) {
            <li>
              <a class="update" [routerLink]="['/my/claims', update.claimId]">
                <span class="message">{{ update.message }}</span>
                <span class="hint">
                  <span class="id">Claim {{ update.claimId | claimId }}</span
                  >,
                  @if (descriptions().get(update.claimId); as claim) {
                    {{ claim }},
                  }
                  {{ update.createdAt | date: 'd MMM, HH:mm' }}
                </span>
              </a>
            </li>
          } @empty {
            <li class="muted">We’ll tell you here when something changes.</li>
          }
        </ul>
      </section>
    </div>
  `,
  styles: `
    .claim {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      gap: 0.5rem 1rem;
      align-items: center;
      color: inherit;
      text-decoration: none;
    }
    .claim:hover {
      border-color: var(--green);
    }
    .claim h2 {
      overflow-wrap: anywhere;
    }
    .claim app-status,
    .claim .num {
      justify-self: end;
    }
    ul {
      list-style: none;
      margin: 0.75rem 0 0;
      padding: 0;
      max-height: 32rem;
      overflow-y: auto;
    }
    li {
      padding: 0.625rem 0;
      border-top: 1px solid var(--line);
      overflow-wrap: anywhere;
    }
    .update {
      display: grid;
      text-decoration: none;
    }
    .update .id {
      color: var(--green);
      text-decoration: underline;
      text-underline-offset: 0.2em;
    }
    .update:hover .message {
      text-decoration: underline;
      text-underline-offset: 0.2em;
    }
  `,
})
export class MyClaimsPage {
  private readonly api = inject(Api);
  protected readonly claims = polled(() => this.api.invoke(getMyClaims));
  protected readonly updates = polled(() => this.api.invoke(getMyNotifications));
  protected readonly descriptions = computed(
    () => new Map(this.claims.value()?.map((c) => [c.id, c.description])),
  );
}
