import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, defer, from, map, switchMap, throwError } from 'rxjs';
import { AuthContextChangedError, AuthRetryRequiredError } from './auth.models';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const document = inject(DOCUMENT);
  const url = new URL(request.url, document.location.href);
  if (url.origin !== document.location.origin || !url.pathname.startsWith('/api/v1/'))
    return next(request);
  const auth = inject(AuthService);
  return defer(() => from(auth.authorize())).pipe(
    switchMap((session) => {
      if (!session) return next(request);
      const send = (token: string) => {
        if (!auth.isCurrent(session)) return throwError(() => new AuthContextChangedError());
        return next(request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
      };
      return send(session.token).pipe(
        catchError((error: unknown) => {
          if (!auth.isCurrent(session)) return throwError(() => new AuthContextChangedError());
          if (!(error instanceof HttpErrorResponse) || error.status !== 401)
            return throwError(() => error);
          return from(auth.refresh(session)).pipe(
            switchMap((renewed) => {
              if (!auth.isCurrent(renewed)) return throwError(() => new AuthContextChangedError());
              if (!['GET', 'HEAD'].includes(request.method))
                return throwError(() => new AuthRetryRequiredError());
              // This retry is outside the catch above: a second 401 cannot loop.
              return send(renewed.token).pipe(
                catchError((retryError: unknown) => {
                  if (retryError instanceof HttpErrorResponse && retryError.status === 401)
                    auth.reject(renewed);
                  return throwError(() => retryError);
                }),
              );
            }),
          );
        }),
        map((event) => {
          if (event instanceof HttpResponse && !auth.isCurrent(session))
            throw new AuthContextChangedError();
          return event;
        }),
      );
    }),
  );
};
