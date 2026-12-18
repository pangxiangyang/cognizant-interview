import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, isDevMode, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Api } from '../api/api';
import { login } from '../api/functions';
import { errorMessage } from '../core/error-message';
import { Session } from '../core/session';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  template: `
    <div class="sign">
      <h1>Motor claims</h1>
      <p>Report an incident, or work on claims.</p>
    </div>
    <form class="panel stack" (ngSubmit)="logIn()">
      @if (ended) {
        <p class="call panel">Your session has ended. Log in to carry on.</p>
      }
      @if (error(); as message) {
        <p class="error" role="alert">{{ message }}</p>
      }
      <div>
        <label for="username">Username</label>
        <input
          id="username"
          name="username"
          [(ngModel)]="username"
          required
          autocomplete="username"
          autocapitalize="none"
        />
      </div>
      <div>
        <label for="password">Password</label>
        <input
          id="password"
          name="password"
          type="password"
          [(ngModel)]="password"
          required
          autocomplete="current-password"
        />
      </div>
      <button [disabled]="busy() || !username() || !password()">Log in</button>
      @if (demo) {
        <p class="hint">
          Demo accounts: mei and arjun are claimants, olivia and daniel are officers. The README has
          the password.
        </p>
      }
    </form>
  `,
  styles: `
    :host {
      display: block;
      max-width: 26rem;
      margin: 8vh auto 0;
    }
    .sign {
      background: var(--green);
      color: #fff;
      border-radius: 12px;
      padding: 1.5rem;
      margin-bottom: 1rem;
      outline: 2px solid #fff;
      outline-offset: -8px;
    }
    .sign p {
      margin-top: 0.25rem;
    }
  `,
})
export class Login {
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly demo = isDevMode();
  protected readonly ended = inject(ActivatedRoute).snapshot.queryParamMap.has('ended');
  protected readonly username = signal('');
  protected readonly password = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async logIn(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      this.session.start(
        await this.api.invoke(login, {
          body: { username: this.username(), password: this.password() },
        }),
      );
      await this.router.navigateByUrl(this.session.home());
    } catch (e) {
      const refused = e instanceof HttpErrorResponse && e.status === 401;
      this.error.set(
        refused
          ? 'That username and password don’t match. Check both and try again.'
          : errorMessage(e),
      );
    } finally {
      this.busy.set(false);
    }
  }
}
