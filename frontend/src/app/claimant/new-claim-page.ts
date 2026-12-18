import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../api/api';
import { getMyPolicies, submitClaim } from '../api/functions';
import { MyPolicy } from '../api/models';
import { errorMessage } from '../core/error-message';

@Component({
  selector: 'app-new-claim-page',
  imports: [FormsModule, RouterLink],
  template: `
    <p class="back"><a routerLink="/my/claims">Back to my claims</a></p>
    <div class="page-head"><h1>Report an incident</h1></div>

    <form class="panel stack" (ngSubmit)="submit()">
      @if (problem(); as message) {
        <p class="error" role="alert">{{ message }}</p>
      }
      <div>
        <label for="policy">Which car?</label>
        <select id="policy" name="policy" [(ngModel)]="policyNumber" required>
          @for (policy of policies(); track policy.policyNumber) {
            <option [value]="policy.policyNumber">
              {{ policy.vehicle }} ({{ policy.policyNumber }})
            </option>
          }
        </select>
      </div>
      <div>
        <label for="when">When did it happen?</label>
        <input
          id="when"
          name="when"
          type="datetime-local"
          [(ngModel)]="incidentAt"
          [max]="now"
          required
        />
      </div>
      <div>
        <label for="what">What happened?</label>
        <textarea
          id="what"
          name="what"
          [(ngModel)]="description"
          required
          maxlength="2000"
        ></textarea>
      </div>
      <div>
        <label for="estimate"
          >Estimated repair cost{{ currency() ? ' in ' + currency() : '' }}</label
        >
        <input
          id="estimate"
          name="estimate"
          type="number"
          min="0.01"
          step="0.01"
          [(ngModel)]="estimate"
          required
          aria-describedby="estimate-hint"
        />
        <p id="estimate-hint" class="hint">A rough figure is fine. An officer will assess it.</p>
      </div>
      <div><button [disabled]="busy() || !complete()">Report incident</button></div>
    </form>
  `,
  styles: `
    form {
      max-width: 36rem;
    }
  `,
})
export class NewClaimPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);

  protected readonly now = localDateTime(new Date());
  protected readonly policies = signal<MyPolicy[]>([]);
  protected readonly policyNumber = signal('');
  protected readonly incidentAt = signal('');
  protected readonly description = signal('');
  protected readonly estimate = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly problem = signal<string | null>(null);

  protected readonly currency = computed(
    () => this.policies().find((p) => p.policyNumber === this.policyNumber())?.currency,
  );
  protected readonly complete = computed(
    () =>
      this.policyNumber() &&
      this.incidentAt() &&
      this.description().trim() &&
      (this.estimate() ?? 0) > 0,
  );

  constructor() {
    void this.loadPolicies();
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.problem.set(null);
    try {
      const claim = await this.api.invoke(submitClaim, {
        body: {
          policyNumber: this.policyNumber(),
          incidentAt: new Date(this.incidentAt()).toISOString(),
          description: this.description().trim(),
          estimatedAmount: this.estimate()!,
        },
      });
      await this.router.navigate(['/my/claims', claim.id]);
    } catch (e) {
      this.problem.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }

  private async loadPolicies(): Promise<void> {
    try {
      const policies = await this.api.invoke(getMyPolicies);
      this.policies.set(policies);
      this.policyNumber.set(policies[0]?.policyNumber ?? '');
    } catch (e) {
      this.problem.set(errorMessage(e));
    }
  }
}

/** The format a datetime-local input expects, in the person's own time zone. */
function localDateTime(date: Date): string {
  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 16);
}
