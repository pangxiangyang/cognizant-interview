import { DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { Role, TimelineEntry } from '../api/models';
import { stepsOf } from './claim-progress';

/** A claim's progress as a road: a solid line for the part travelled, dashes for the part still ahead. */
@Component({
  selector: 'app-claim-road',
  imports: [DatePipe],
  template: `
    <ol>
      @for (step of steps(); track $index) {
        <li
          [class]="step.state + ' ' + (step.status ?? '')"
          [attr.aria-current]="step.state === 'current' ? 'step' : null"
        >
          <div class="step">
            <strong>{{ step.label }}</strong>
            @if (step.at) {
              <span class="hint">{{ step.at | date: 'd MMM y, HH:mm' }}</span>
            }
            @if (step.note) {
              <p>{{ step.note }}</p>
            }
          </div>
        </li>
      }
    </ol>
  `,
  styles: `
    ol {
      list-style: none;
      margin: 0;
      padding: 0;
    }
    li {
      position: relative;
      display: flex;
      min-height: 5rem;
      padding-left: 4rem;
    }

    /* The road surface, then the line down its middle */
    li::before {
      content: '';
      position: absolute;
      inset: 0 auto 0 0;
      width: 2.5rem;
      background: var(--asphalt);
    }
    li + li::before,
    li + li::after {
      top: -1px;
    } /* overlap, so no seam shows between sections */
    li:first-child::before {
      border-radius: 8px 8px 0 0;
    }
    li:last-child::before {
      border-radius: 0 0 8px 8px;
    }
    li:only-child::before {
      border-radius: 8px;
    }
    li::after {
      content: '';
      position: absolute;
      inset: 0 auto 0 calc(1.25rem - 2px);
      width: 4px;
      background: #fff;
    }
    li.current::after,
    li.ahead::after {
      background: repeating-linear-gradient(#fff 0 12px, transparent 12px 24px);
    }

    /* Nothing ahead: the line ends at the last stop */
    li.current:last-child::after {
      background: #fff;
      bottom: auto;
      height: 1.5rem;
    }

    .step {
      flex: 1;
      padding: 0.625rem 0 1rem;
      display: grid;
      align-content: start;
    }
    .step::before {
      content: '';
      position: absolute;
      z-index: 1;
      left: 0.5rem;
      top: 0.75rem;
      width: 1.5rem;
      height: 1.5rem;
      border-radius: 50%;
      border: 4px solid #fff;
      background: var(--green);
    }
    .ahead .step::before {
      background: var(--asphalt);
      border-color: #a9b3ae;
    }
    .current .step::before {
      left: 0.25rem;
      top: 0.5rem;
      width: 2rem;
      height: 2rem;
    }
    .InfoRequested.current .step::before {
      background: var(--amber);
    }
    .Rejected .step::before {
      background: var(--red);
    }

    strong {
      font: 600 1.0625rem/1.4 var(--sign);
    }
    .current strong {
      font-size: 1.375rem;
      line-height: 1.3;
    }
    .ahead strong {
      color: var(--muted);
      font-weight: 400;
    }
    p {
      margin-top: 0.375rem;
      overflow-wrap: anywhere;
      white-space: pre-line;
    }
  `,
})
export class ClaimRoad {
  readonly timeline = input.required<TimelineEntry[]>();
  readonly role = input.required<Role>();
  protected readonly steps = computed(() => stepsOf(this.timeline(), this.role()));
}
