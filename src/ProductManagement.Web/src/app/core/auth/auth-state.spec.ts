import { describe, expect, it } from 'vitest';
import { isSessionExpired, readStoredSession, saveSession, clearSession } from './auth-state';

describe('auth state', () => {
  it('stores and reads a session', () => {
    const session = {
      accessToken: 'token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      userId: 'id',
      name: 'Ada',
      email: 'ada@example.com'
    };

    saveSession(session);
    expect(readStoredSession()).toEqual(session);
    clearSession();
  });

  it('detects expired sessions', () => {
    expect(isSessionExpired({
      accessToken: 'token',
      expiresAt: new Date(Date.now() - 60_000).toISOString(),
      userId: 'id',
      name: 'Ada',
      email: 'ada@example.com'
    })).toBe(true);
  });
});
