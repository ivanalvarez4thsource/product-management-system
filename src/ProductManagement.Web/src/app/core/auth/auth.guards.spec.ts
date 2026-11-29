import { describe, expect, it } from 'vitest';
import { isSessionExpired } from './auth-state';

describe('authentication guard rules', () => {
  it('blocks an expired session', () => {
    const expired = {
      accessToken: 'expired',
      expiresAt: new Date(Date.now() - 1000).toISOString(),
      userId: 'id',
      name: 'Ada',
      email: 'ada@example.com'
    };

    expect(isSessionExpired(expired)).toBe(true);
  });

  it('allows a session with a future expiration', () => {
    const active = {
      accessToken: 'active',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      userId: 'id',
      name: 'Ada',
      email: 'ada@example.com'
    };

    expect(isSessionExpired(active)).toBe(false);
  });
});
