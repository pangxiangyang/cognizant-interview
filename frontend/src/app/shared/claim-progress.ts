import { ClaimStatus, Role, TimelineEntry } from '../api/models';

const LABELS: Record<Role, Record<ClaimStatus, string>> = {
  Claimant: {
    Submitted: 'Received',
    UnderReview: 'Being reviewed',
    InfoRequested: 'Needs your answer',
    Approved: 'Approved',
    Rejected: 'Rejected',
    Settled: 'Paid',
  },
  Officer: {
    Submitted: 'New',
    UnderReview: 'Under review',
    InfoRequested: 'Waiting on claimant',
    Approved: 'Approved, not paid',
    Rejected: 'Rejected',
    Settled: 'Paid',
  },
};

const AHEAD: Record<ClaimStatus, string[]> = {
  Submitted: ['Review', 'Decision', 'Payment'],
  UnderReview: ['Decision', 'Payment'],
  InfoRequested: ['Decision', 'Payment'],
  Approved: ['Payment'],
  Rejected: [],
  Settled: [],
};

export interface Step {
  label: string;
  state: 'done' | 'current' | 'ahead';
  status?: ClaimStatus;
  at?: string;
  note?: string | null;
}

export const statusLabel = (status: ClaimStatus, role: Role): string => LABELS[role][status];

/** Everything that has happened to a claim, followed by what still has to. */
export function stepsOf(timeline: TimelineEntry[], role: Role): Step[] {
  const latest = timeline.at(-1);
  if (!latest) return [];

  const past = timeline.map<Step>((entry) => ({
    label: statusLabel(entry.status, role),
    state: entry === latest ? 'current' : 'done',
    status: entry.status,
    at: entry.at,
    note: entry.note,
  }));
  return [...past, ...AHEAD[latest.status].map<Step>((label) => ({ label, state: 'ahead' }))];
}
