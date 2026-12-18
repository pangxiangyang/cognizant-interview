import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Session } from './core/session';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    @if (session.user(); as user) {
      <header>
        <a class="name" [routerLink]="session.home()">Motor claims</a>
        <nav aria-label="Main">
          @for (link of links(); track link.path) {
            <a [routerLink]="link.path" routerLinkActive="here" ariaCurrentWhenActive="page">{{
              link.label
            }}</a>
          }
        </nav>
        <span class="who">{{ user.displayName }}</span>
        <button type="button" (click)="logOut()">Log out</button>
      </header>
    }
    <main><router-outlet /></main>
  `,
  styles: `
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem 1.5rem;
      padding: 0.75rem 1.25rem;
      background: var(--green);
      color: #fff;
      font-family: var(--sign);
    }
    header a {
      color: #fff;
      text-decoration: none;
    }
    .name {
      font-size: 1.25rem;
      font-weight: 600;
    }
    nav {
      display: flex;
      gap: 0.25rem;
      flex: 1;
    }
    nav a {
      padding: 0.375rem 0.75rem;
      border-radius: 6px;
    }
    nav a:hover {
      background: var(--green-deep);
    }
    nav a.here {
      background: #fff;
      color: var(--green);
    }
    @media (max-width: 48rem) {
      nav {
        order: 1;
        flex-basis: 100%;
      }
      .who {
        margin-left: auto;
      }
    }
    button {
      background: transparent;
      border-color: #fff;
      padding: 0.25rem 0.75rem;
    }
  `,
})
export class App {
  protected readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly links = computed(() =>
    this.session.user()?.role === 'Officer'
      ? [
          { path: '/staff/queue', label: 'Queue' },
          { path: '/staff/claims', label: 'My claims' },
          { path: '/staff/team', label: 'Team' },
        ]
      : [{ path: '/my/claims', label: 'My claims' }],
  );

  protected logOut(): void {
    this.session.end();
    void this.router.navigateByUrl('/login');
  }
}
