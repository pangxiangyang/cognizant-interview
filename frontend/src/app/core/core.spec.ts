import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';
import { Role } from '../api/models';
import { authInterceptor } from './auth.interceptor';
import { errorMessage } from './error-message';
import { onlyFor, onlySignedOut } from './guards';
import { Polled, polled } from './polled';
import { Session } from './session';

const signIn = (role: Role, token = 'token-1') =>
  TestBed.inject(Session).start({ token, displayName: 'Test', role });

beforeEach(() => {
  sessionStorage.clear();
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
    ],
  });
});

describe('guards', () => {
  const run = (guard: ReturnType<typeof onlyFor>) => {
    const result = TestBed.runInInjectionContext(() => guard({}, [], undefined as never));
    return result instanceof UrlTree ? result.toString() : result;
  };

  it('lets people into their own area', () => {
    signIn('Officer');
    expect(run(onlyFor('Officer'))).toBe(true);
  });

  it('sends a claimant away from the staff area to their own', () => {
    signIn('Claimant');
    expect(run(onlyFor('Officer'))).toBe('/my');
  });

  it('sends signed-out people to the login page', () => {
    expect(run(onlyFor('Claimant'))).toBe('/login');
  });

  it('skips the login page for someone already signed in', () => {
    signIn('Officer');
    expect(run(onlySignedOut)).toBe('/staff');
  });
});

describe('authInterceptor', () => {
  const get = (url: string) => {
    TestBed.inject(HttpClient)
      .get(url)
      .subscribe({ error: () => {} });
    return TestBed.inject(HttpTestingController).expectOne(url);
  };

  it('sends the token to our API', () => {
    signIn('Claimant');
    expect(get('/api/my/claims').request.headers.get('Authorization')).toBe('Bearer token-1');
  });

  it('never sends the token anywhere else', () => {
    signIn('Claimant');
    expect(get('https://example.com/api/').request.headers.has('Authorization')).toBe(false);
  });

  it('ends the session and returns to login when the token is refused', () => {
    signIn('Claimant');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    get('/api/my/claims').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(Session).user()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { ended: true } });
  });

  it('keeps a new session when an old token is refused late', () => {
    signIn('Claimant', 'old');
    const late = get('/api/my/claims');
    signIn('Claimant', 'new');

    late.flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(Session).user()?.token).toBe('new');
  });
});

describe('errorMessage', () => {
  const failure = (status: number, error: unknown = null) =>
    errorMessage(new HttpErrorResponse({ status, error }));

  it('passes on the rule the API says was broken', () => {
    expect(failure(422, { detail: 'Set a reserve first.' })).toBe('Set a reserve first.');
  });

  it('lists what was invalid', () => {
    expect(failure(400, { errors: { Description: ['Too long.'] } })).toBe('Too long.');
  });

  it('says so when the API is unreachable', () => {
    expect(failure(0)).toContain("can't reach");
  });

  it('does not leak details of unexpected errors', () => {
    expect(errorMessage(new Error('x is undefined'))).toContain('Something went wrong');
  });
});

describe('polled', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  const start = <T>(load: () => Promise<T>): Polled<T> =>
    TestBed.runInInjectionContext(() => polled(load, 1000));

  it('loads straight away and then keeps checking', async () => {
    let count = 0;
    const result = start(async () => ++count);

    await vi.advanceTimersByTimeAsync(0);
    expect(result.value()).toBe(1);
    await vi.advanceTimersByTimeAsync(2000);
    expect(result.value()).toBe(3);
  });

  it('does not let a slow old answer replace a newer value', async () => {
    let answer!: (value: string) => void;
    const result = start(() => new Promise<string>((resolve) => (answer = resolve)));

    result.set('from my action');
    answer('old');
    await vi.advanceTimersByTimeAsync(0);

    expect(result.value()).toBe('from my action');
  });

  it('keeps showing the last value when a check fails, and recovers', async () => {
    let fail = false;
    const result = start(async () => {
      if (fail) throw new HttpErrorResponse({ status: 0 });
      return 'ok';
    });
    await vi.advanceTimersByTimeAsync(0);

    fail = true;
    await vi.advanceTimersByTimeAsync(1000);
    expect(result.value()).toBe('ok');
    expect(result.error()).toContain("can't reach");

    fail = false;
    await vi.advanceTimersByTimeAsync(1000);
    expect(result.error()).toBeNull();
  });

  it('stops checking once the page is gone', async () => {
    let count = 0;
    start(async () => ++count);
    await vi.advanceTimersByTimeAsync(0);

    TestBed.resetTestingModule();
    await vi.advanceTimersByTimeAsync(5000);

    expect(count).toBe(1);
  });
});
