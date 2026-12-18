import { ClaimStatus, TimelineEntry } from '../api/models';
import { stepsOf } from './claim-progress';

const timeline = (...statuses: ClaimStatus[]): TimelineEntry[] =>
  statuses.map((status, i) => ({ status, at: `2026-12-0${i + 1}T00:00:00Z`, note: null }));

const summary = (...statuses: ClaimStatus[]) =>
  stepsOf(timeline(...statuses), 'Claimant').map((s) => `${s.label}: ${s.state}`);

describe('stepsOf', () => {
  it('shows what happened, where the claim is now, and what is still to come', () => {
    expect(summary('Submitted', 'UnderReview')).toEqual([
      'Received: done',
      'Being reviewed: current',
      'Decision: ahead',
      'Payment: ahead',
    ]);
  });

  it('only marks the latest of two identical steps as current', () => {
    expect(summary('Submitted', 'UnderReview', 'InfoRequested', 'UnderReview').slice(0, 4)).toEqual(
      [
        'Received: done',
        'Being reviewed: done',
        'Needs your answer: done',
        'Being reviewed: current',
      ],
    );
  });

  it.each<ClaimStatus>(['Rejected', 'Settled'])('has nothing ahead once a claim is %s', (last) => {
    expect(stepsOf(timeline('Submitted', last), 'Claimant').some((s) => s.state === 'ahead')).toBe(
      false,
    );
  });
});
