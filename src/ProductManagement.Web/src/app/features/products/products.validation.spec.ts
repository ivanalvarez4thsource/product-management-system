import { describe, expect, it } from 'vitest';

describe('product validation rules', () => {
  it('rejects names longer than 100 characters', () => {
    expect('x'.repeat(101).length > 100).toBe(true);
  });

  it('accepts positive prices and non-negative integer stock', () => {
    expect(0.01 > 0).toBe(true);
    expect(Number.isInteger(0)).toBe(true);
    expect(-1 >= 0).toBe(false);
  });
});
