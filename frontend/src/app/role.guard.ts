import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';
import { Role } from './models';

/** Requires a valid session, and the given role if one is specified. */
export const roleGuard = (role?: Role): CanActivateFn => () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isAuthenticated()) return router.parseUrl('/login');
  if (role && auth.user()?.role !== role) return router.parseUrl(auth.homeUrl());
  return true;
};
