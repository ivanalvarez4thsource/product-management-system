import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { apiConfig } from '../config/api.config';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const trustedUrls = [apiConfig.identityBaseUrl, apiConfig.productsBaseUrl];
  const isTrusted = trustedUrls.some(baseUrl => request.url.startsWith(baseUrl));
  const token = auth.accessToken();

  const authorizedRequest = isTrusted && token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorizedRequest).pipe(
    catchError(error => {
      if (isTrusted && error.status === 401) {
        auth.logout();
      }
      return throwError(() => error);
    })
  );
};
