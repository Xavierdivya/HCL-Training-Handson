import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { Role } from '../models/api.models';

export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const allowedRoles = (route.data?.['roles'] as Role[] | undefined) ?? [];
  if (allowedRoles.length === 0 || auth.hasRole(allowedRoles)) {
    return true;
  }

  return router.createUrlTree([auth.homeFor(auth.user()?.role)]);
};
