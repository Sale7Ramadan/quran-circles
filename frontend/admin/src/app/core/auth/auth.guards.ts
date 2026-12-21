import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const administratorGuard: CanMatchFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.initialize();
  if (!auth.user()) return router.parseUrl('/login');
  return auth.isAdministrator() ? true : router.parseUrl('/forbidden');
};

export const loginGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  await auth.initialize();
  if (!auth.user()) return true;
  return router.parseUrl(auth.isAdministrator() ? '/mosques' : '/forbidden');
};

export const superAdministratorGuard: CanMatchFn = async () => {
  const auth = inject(AuthService),
    router = inject(Router);
  await auth.initialize();
  if (!auth.user()) return router.parseUrl('/login');
  return auth.user()?.role === 'SuperAdmin' ? true : router.parseUrl('/forbidden');
};
