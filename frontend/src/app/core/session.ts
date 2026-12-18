import { Injectable, computed, signal } from '@angular/core';
import { LoginResponse } from '../api/models';

const KEY = 'claims-session';

/**
 * Who is signed in. Kept in sessionStorage, so it survives a refresh but belongs to one tab:
 * a claimant and an officer can be signed in side by side.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly state = signal<LoginResponse | null>(
    JSON.parse(sessionStorage.getItem(KEY) ?? 'null'),
  );

  readonly user = this.state.asReadonly();
  readonly home = computed(() => {
    const user = this.state();
    return !user ? '/login' : user.role === 'Officer' ? '/staff' : '/my';
  });

  start(login: LoginResponse): void {
    sessionStorage.setItem(KEY, JSON.stringify(login));
    this.state.set(login);
  }

  end(): void {
    sessionStorage.removeItem(KEY);
    this.state.set(null);
  }
}
