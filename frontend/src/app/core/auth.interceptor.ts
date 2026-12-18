import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { Session } from './session';

/** Adds the login token to API calls, and returns to the login page when the token is no longer accepted. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const session = inject(Session);
  const router = inject(Router);
  const token = session.user()?.token;
  if (!token || !request.url.startsWith('/api/')) return next(request);

  return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((error: HttpErrorResponse) => {
      // Ignore a late answer to an old token if someone has signed in again since
      if (error.status === 401 && session.user()?.token === token) {
        session.end();
        router.navigate(['/login'], { queryParams: { ended: true } });
      }
      return throwError(() => error);
    }),
  );
};
