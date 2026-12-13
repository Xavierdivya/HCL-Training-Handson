
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TokenService } from './token';

export const roleGuard = (allowedRoles: string[]): CanActivateFn => {
  return () => {
    const tokenService = inject(TokenService);
    const router = inject(Router);

    const token = tokenService.getToken();

    if (!token || !tokenService.isTokenValid(token)) {
      tokenService.removeToken();
      return router.createUrlTree(['/login']);
    }

    const role = tokenService.getRoleFromToken(token);

    if (role && allowedRoles.includes(role)) {
      return true;
    }

    return router.createUrlTree(role === 'Customer' ? ['/catalogue'] : ['/login']);
  };
};
