import { Component, computed, input } from '@angular/core';
import { ClaimStatus, Role } from '../api/models';
import { statusLabel } from './claim-progress';

@Component({
  selector: 'app-status',
  template: `<span [class]="status()">{{ label() }}</span>`,
  styles: `
    span {
      display: inline-block;
      white-space: nowrap;
      border-radius: 4px;
      padding: 0.125rem 0.5rem;
      background: #e0e7e3;
      font: 600 0.9375rem/1.4 var(--sign);
    }
    .InfoRequested {
      background: var(--amber);
    }
    .Approved,
    .Settled {
      background: var(--green);
      color: #fff;
    }
    .Rejected {
      background: var(--red);
      color: #fff;
    }
  `,
})
export class StatusTag {
  readonly status = input.required<ClaimStatus>();
  readonly role = input.required<Role>();
  protected readonly label = computed(() => statusLabel(this.status(), this.role()));
}
