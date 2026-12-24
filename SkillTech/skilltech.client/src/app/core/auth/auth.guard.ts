import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree(['/login']);
};

export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree([authService.getDashboardRoute()]);
};

export const roleGuard = (allowedRoles: string[]): CanActivateFn => {
  return () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    if (!authService.isAuthenticated()) {
      return router.createUrlTree(['/login']);
    }

    const userRoles = authService.currentUser()?.roles ?? [];
    if (allowedRoles.some((role) => userRoles.includes(role))) {
      return true;
    }

    // If a user has no explicit role array (edge case) or different role, send them to their home dashboard.
    const fallback = authService.getDashboardRoute();
    if (allowedRoles.includes('Student') && userRoles.length === 0) {
      return true;
    }

    return router.createUrlTree([fallback]);
  };
};
