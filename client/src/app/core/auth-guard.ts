import { CanActivateFn } from '@angular/router';

export const authGuard: CanActivateFn = () => {
  throw new Error('not implemented');
};

export const guestGuard: CanActivateFn = () => {
  throw new Error('not implemented');
};
