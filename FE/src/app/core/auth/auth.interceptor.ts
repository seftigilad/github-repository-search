import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

/**
 * Adds the JWT to every backend request and handles 401 responses in one place.
 *
 * A 401 means the token is invalid or expired, or the server-side session is gone (sessions
 * are kept in memory, so restarting the backend logs everyone out). In all those cases the
 * user is logged out locally and sent to the login page.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  // Only our own API gets the token; never leak it to third-party URLs.
  const isApiCall = request.url.startsWith(environment.apiBaseUrl);
  const isLogin = request.url.endsWith('/auth/login');
  const token = auth.token();

  const authorized =
    isApiCall && !isLogin && token
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401 && isApiCall && !isLogin) {
        // Remember where the user was so they can return there after logging in again.
        const returnUrl = router.url.startsWith('/login') ? undefined : router.url;
        auth.clearSession('Your session has expired. Please log in again.');
        void router.navigate(['/login'], { queryParams: { returnUrl } });
      }
      return throwError(() => error);
    }),
  );
};
