import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth-store';

/**
 * Only signed-in users may enter; everyone else goes to /login. An expired
 * session is cleared on the way so the header no longer shows its email.
 */
export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthStore);
  if (auth.isAuthenticated()) {
    return true;
  }
  auth.logout();
  return inject(Router).createUrlTree(['/login']);
};

/** Login and register are for signed-out users; signed-in users go to their tasks. */
export const guestGuard: CanActivateFn = () =>
  !inject(AuthStore).isAuthenticated() || inject(Router).createUrlTree(['/tasks']);
