import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { StaffClaim } from '../api/models';
import { staffRoutes } from './staff.routes';

const claim = (id: string, description: string): StaffClaim => ({
  id,
  description,
  policyNumber: 'SG-MOTOR-1001',
  market: 'SG',
  claimantName: 'Mei Tan',
  officerName: null,
  assignedToMe: false,
  incidentAt: '2026-12-20T10:00:00Z',
  submittedAt: '2026-12-21T10:00:00Z',
  isOverdue: false,
  currency: 'SGD',
  estimatedAmount: 1000,
  reserve: null,
  approvedAmount: null,
  status: 'Submitted',
  timeline: [],
});

describe('staff queue', () => {
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'staff', children: staffRoutes }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    harness = await RouterTestingHarness.create();
  });

  const answer = async (after: string | null, claims: StaffClaim[], next: string | null) => {
    TestBed.inject(HttpTestingController)
      .expectOne((r) => r.url.endsWith('/api/staff/queue') && r.params.get('after') === after)
      .flush({ claims, next });
    // The response reaches the page through a promise, which whenStable doesn't wait for
    await new Promise((resolve) => setTimeout(resolve));
    await harness.fixture.whenStable();
  };
  const page = () => harness.routeNativeElement!;
  const link = (text: string) =>
    [...page().querySelectorAll('a')].find((a) => a.textContent!.trim() === text);

  it('loads the next page from where this one ended', async () => {
    await harness.navigateByUrl('/staff/queue');
    await answer(null, [claim('a', 'First')], 'a');

    link('Next page')!.click();
    await harness.fixture.whenStable();
    await answer('a', [claim('b', 'Second')], null);

    expect(page().textContent).toContain('Second');
    expect(page().textContent).not.toContain('First');
    expect(link('Next page')).toBeUndefined();
  });

  it('leads back to the first page', async () => {
    await harness.navigateByUrl('/staff/queue?after=a');
    await answer('a', [claim('b', 'Second')], null);

    link('Back to the first page')!.click();
    await harness.fixture.whenStable();
    await answer(null, [claim('a', 'First')], 'a');

    expect(page().textContent).toContain('First');
    expect(link('Back to the first page')).toBeUndefined();
  });

  it('does not call the queue empty when only a later page is', async () => {
    await harness.navigateByUrl('/staff/queue?after=a');
    await answer('a', [], null);

    expect(page().textContent).not.toContain('The queue is empty');
    expect(link('Back to the first page')).toBeDefined();
  });
});
