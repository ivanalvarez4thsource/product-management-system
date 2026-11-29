import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { apiConfig } from '../config/api.config';
import { AuthSession, clearSession, isSessionExpired, readStoredSession, saveSession } from './auth-state';
import { LoginRequest, LoginResponse, RegisterRequest, RegisterResponse } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly initialSession = readStoredSession();
  readonly session = signal<AuthSession | null>(
    this.initialSession && !isSessionExpired(this.initialSession) ? this.initialSession : null
  );

  constructor() {
    if (this.initialSession && isSessionExpired(this.initialSession)) {
      this.logout();
    }
  }

  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(`${apiConfig.identityBaseUrl}/api/auth/register`, request);
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${apiConfig.identityBaseUrl}/api/auth/login`, request).pipe(
      tap(response => {
        const session: AuthSession = {
          accessToken: response.accessToken,
          expiresAt: response.expiresAt,
          userId: response.userId,
          name: response.name,
          email: response.email
        };
        saveSession(session);
        this.session.set(session);
      })
    );
  }

  logout(): void {
    clearSession();
    this.session.set(null);
    void this.router.navigate(['/auth/login']);
  }

  isAuthenticated(): boolean {
    const current = this.session();
    if (!current) {
      return false;
    }

    if (isSessionExpired(current)) {
      this.logout();
      return false;
    }

    return true;
  }

  accessToken(): string | null {
    return this.isAuthenticated() ? this.session()?.accessToken ?? null : null;
  }
}
