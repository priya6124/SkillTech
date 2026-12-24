import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

const PUBLIC_AUTH_PATHS = [
  '/api/v1/auth/login',
  '/api/v1/auth/student/login',
  '/api/v1/auth/trainer/login',
  '/api/v1/auth/register',
  '/api/v1/auth/student/register',
  '/api/v1/auth/trainer/register',
  '/api/v1/auth/refresh',
  '/api/v1/auth/forgot-password',
  '/api/v1/auth/reset-password',
  '/api/v1/auth/verify-contact',
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const isApiRequest = req.url.startsWith('/api/');
  const isPublicAuth = PUBLIC_AUTH_PATHS.some((path) => req.url.startsWith(path));

  if (!isApiRequest || isPublicAuth) {
    return next(req);
  }

  const token = authService.accessToken;
  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        authService.refreshToken &&
        !req.url.startsWith('/api/v1/auth/logout')
      ) {
        return authService.refreshSession().pipe(
          switchMap((refreshed) =>
            next(req.clone({ setHeaders: { Authorization: `Bearer ${refreshed.accessToken}` } }))
          ),
          catchError(() => throwError(() => error))
        );
      }

      return throwError(() => error);
    })
  );
};
