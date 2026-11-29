import { signal } from '@angular/core';

export interface AuthSession {
  accessToken: string;
  expiresAt: string;
  userId: string;
  name: string;
  email: string;
}

const storageKey = 'product-management.session';

export function readStoredSession(): AuthSession | null {
  try {
    const value = localStorage.getItem(storageKey);
    return value ? JSON.parse(value) as AuthSession : null;
  } catch {
    return null;
  }
}

export function saveSession(session: AuthSession): void {
  localStorage.setItem(storageKey, JSON.stringify(session));
}

export function clearSession(): void {
  localStorage.removeItem(storageKey);
}

export function isSessionExpired(session: AuthSession): boolean {
  return new Date(session.expiresAt).getTime() <= Date.now();
}
