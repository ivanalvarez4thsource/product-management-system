import { describe, expect, it } from 'vitest';
import { apiConfig } from '../config/api.config';

describe('authentication interceptor URL rules', () => {
  it('recognizes the trusted Identity and Products origins', () => {
    expect('http://localhost:5102/api/auth/login'.startsWith(apiConfig.identityBaseUrl)).toBe(true);
    expect('http://localhost:5101/api/products'.startsWith(apiConfig.productsBaseUrl)).toBe(true);
  });

  it('does not treat external URLs as trusted', () => {
    expect('https://example.com/api/products'.startsWith(apiConfig.productsBaseUrl)).toBe(false);
  });
});
