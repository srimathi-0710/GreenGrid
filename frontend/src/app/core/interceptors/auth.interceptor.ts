import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, finalize, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { LoadingService, UiNotificationService } from '../services/ui-state.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const loading = inject(LoadingService);
  const notify = inject(UiNotificationService);

  const session = auth.session();
  const cloned = session?.token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${session.token}` } })
    : req;

  const skipLoader = req.url.includes('/aichat/ask') || req.url.includes('/notifications');
  if (!skipLoader) {
    loading.begin();
  }

  return next(cloned).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && !req.url.includes('/auth/login')) {
        notify.error('Your session expired. Please sign in again.', 'Unauthorized');
        auth.logout();
      } else {
        const message = extractErrorMessage(err);
        if (!req.url.includes('/aichat/ask')) {
          notify.error(message);
        }
      }
      return throwError(() => err);
    }),
    finalize(() => {
      if (!skipLoader) {
        loading.end();
      }
    })
  );
};

function extractErrorMessage(err: HttpErrorResponse): string {
  if (err.error?.error) return err.error.error;
  if (err.error?.title && err.error?.errors) {
    const firstKey = Object.keys(err.error.errors)[0];
    if (firstKey && Array.isArray(err.error.errors[firstKey])) {
      return err.error.errors[firstKey][0];
    }
  }
  if (typeof err.error === 'string' && err.error.length < 240) return err.error;
  if (err.status === 0) return 'Cannot reach GreenGrid Solar API server. Ensure the backend is running.';
  return err.message || 'Request failed.';
}
