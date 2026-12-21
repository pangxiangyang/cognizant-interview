import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api } from '../api/api';
import { getMyClaim, provideInfo } from '../api/functions';
import { errorMessage } from '../core/error-message';
import { polled } from '../core/polled';
import { ClaimIdPipe } from '../shared/claim-id.pipe';
import { ClaimRoad } from '../shared/claim-road';
import { MoneyPipe } from '../shared/money.pipe';

@Component({
  selector: 'app-my-claim-page',
  imports: [ClaimIdPipe, ClaimRoad, DatePipe, FormsModule, MoneyPipe, RouterLink],
  template: `
    <p class="back"><a routerLink="/my/claims">Back to my claims</a></p>
    @if (claim.error(); as message) {
      <p class="error" role="alert">{{ message }}</p>
    }

    @if (claim.value(); as c) {
      <div class="page-head">
        <h1>{{ c.description }}</h1>
      </div>
      <div class="split">
        <section class="panel" aria-label="Progress">
          <app-claim-road [timeline]="c.timeline" role="Claimant" />
        </section>

        <div class="stack">
          @if (c.status === 'InfoRequested') {
            <form class="panel call stack" (ngSubmit)="answer()">
              <h2>We need your answer</h2>
              <p>{{ c.timeline.at(-1)?.note }}</p>
              @if (problem(); as message) {
                <p class="error" role="alert">{{ message }}</p>
              }
              <div>
                <label for="answer">Your answer</label>
                <textarea
                  id="answer"
                  name="answer"
                  [(ngModel)]="text"
                  required
                  maxlength="2000"
                ></textarea>
              </div>
              <button [disabled]="busy() || !text().trim()">Send answer</button>
            </form>
          }
          <section class="panel stack">
            <h2>Details</h2>
            <dl class="facts">
              <dt>Claim ID</dt>
              <dd>{{ c.id | claimId }}</dd>
              <dt>What happened</dt>
              <dd class="said">{{ c.description }}</dd>
              <dt>Policy</dt>
              <dd>{{ c.policyNumber }}</dd>
              <dt>Incident</dt>
              <dd>{{ c.incidentAt | date: 'd MMM y, HH:mm' }}</dd>
              <dt>Your estimate</dt>
              <dd>{{ c.estimatedAmount | money: c.currency }}</dd>
              @if (c.approvedAmount !== null) {
                <dt>Approved amount</dt>
                <dd>
                  <strong>{{ c.approvedAmount | money: c.currency }}</strong>
                </dd>
              }
            </dl>
          </section>
        </div>
      </div>
    }
  `,
})
export class MyClaimPage {
  private readonly api = inject(Api);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  protected readonly claim = polled(() => this.api.invoke(getMyClaim, { id: this.id }));
  protected readonly text = signal('');
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  protected async answer(): Promise<void> {
    this.busy.set(true);
    this.problem.set(null);
    try {
      this.claim.set(
        await this.api.invoke(provideInfo, { id: this.id, body: { answer: this.text() } }),
      );
      this.text.set('');
    } catch (e) {
      this.problem.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
