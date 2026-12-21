import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Api } from '../api/api';
import {
  approveClaim,
  getStaffClaim,
  pickUpClaim,
  rejectClaim,
  requestInfo,
  setReserve,
  settleClaim,
} from '../api/functions';
import { StaffClaim } from '../api/models';
import { errorMessage } from '../core/error-message';
import { polled } from '../core/polled';
import { ClaimIdPipe } from '../shared/claim-id.pipe';
import { ClaimRoad } from '../shared/claim-road';
import { MoneyPipe } from '../shared/money.pipe';
import { StatusTag } from '../shared/status-tag';

@Component({
  selector: 'app-staff-claim-page',
  imports: [ClaimIdPipe, ClaimRoad, DatePipe, FormsModule, MoneyPipe, StatusTag],
  templateUrl: './staff-claim-page.html',
  styles: `
    .inline {
      display: flex;
      gap: 0.75rem;
      align-items: end;
    }
    .inline > div {
      flex: 1;
    }
    form + form {
      border-top: 1px solid var(--line);
      padding-top: 1rem;
    }
    textarea {
      min-height: 4rem;
    }
  `,
})
export class StaffClaimPage {
  private readonly api = inject(Api);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;

  protected readonly claim = polled(() => this.api.invoke(getStaffClaim, { id: this.id }));
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  protected readonly reserve = signal<number | null>(null);
  protected readonly amount = signal<number | null>(null);
  protected readonly question = signal('');
  protected readonly reason = signal('');

  protected pickUp = () => this.act(() => this.api.invoke(pickUpClaim, { id: this.id }));
  protected settle = () => this.act(() => this.api.invoke(settleClaim, { id: this.id }));

  protected saveReserve = () =>
    this.act(async () => {
      const claim = await this.api.invoke(setReserve, {
        id: this.id,
        body: { amount: this.reserve()! },
      });
      this.reserve.set(null);
      return claim;
    });

  protected approve = () =>
    this.act(() =>
      this.api.invoke(approveClaim, { id: this.id, body: { amount: this.amount()! } }),
    );

  protected ask = () =>
    this.act(async () => {
      const claim = await this.api.invoke(requestInfo, {
        id: this.id,
        body: { question: this.question() },
      });
      this.question.set('');
      return claim;
    });

  protected reject = () =>
    this.act(() => this.api.invoke(rejectClaim, { id: this.id, body: { reason: this.reason() } }));

  private async act(action: () => Promise<StaffClaim>): Promise<void> {
    this.busy.set(true);
    this.problem.set(null);
    try {
      this.claim.set(await action());
    } catch (e) {
      this.problem.set(errorMessage(e));
      // Often refused because someone else changed the claim, so show what it looks like now
      void this.claim.refresh();
    } finally {
      this.busy.set(false);
    }
  }
}
