import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { Role } from '../api/models';
import { Session } from './session';

/**
 * Sends people to the part of the app that is theirs. This is only for a sensible experience:
 * the API checks the role again on every request.
 */
export const onlyFor =
  (role: Role): CanMatchFn =>
  () => {
    const session = inject(Session);
    return session.user()?.role === role || inject(Router).parseUrl(session.home());
  };

export const onlySignedOut: CanMatchFn = () => {
  const session = inject(Session);
  return !session.user() || inject(Router).parseUrl(session.home());
};
