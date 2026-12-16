import { describe, expect, it } from 'vitest';
import { ROOM_CODE_ALPHABET, ROOM_CODE_LENGTH } from '../constants';
import {
  generateRoomCode,
  generateUniqueRoomCode,
  isValidRoomCode,
  normalizeRoomCode,
} from './roomCode';

/** Returns a fake random() that plays back the given values in a loop. */
function sequence(values: number[]): () => number {
  let i = 0;
  return () => values[i++ % values.length] ?? 0;
}

describe('generateRoomCode', () => {
  it('has the right length and only uses digits', () => {
    for (let i = 0; i < 1000; i++) {
      const code = generateRoomCode();
      expect(code).toHaveLength(ROOM_CODE_LENGTH);
      expect(code).toMatch(/^[0-9]+$/);
      expect(isValidRoomCode(code)).toBe(true);
    }
  });

  it('maps random() to digits', () => {
    // 0 -> first digit; 0.9999 -> last digit.
    expect(generateRoomCode(sequence([0]))).toBe('0000');
    expect(generateRoomCode(sequence([0.9999]))).toBe('9999');
  });
});

describe('generateUniqueRoomCode', () => {
  it('skips codes that are already taken', () => {
    const taken = new Set(['0000']);
    // First 4 draws give 0000 (taken), next 4 give 1111.
    // 1.5 slots in, so floating-point rounding can't land us back on '0'.
    const step = 1.5 / ROOM_CODE_ALPHABET.length;
    const random = sequence([0, 0, 0, 0, step, step, step, step]);
    expect(generateUniqueRoomCode(taken, random)).toBe('1111');
  });

  it('throws instead of looping forever', () => {
    expect(() => generateUniqueRoomCode(new Set(['0000']), sequence([0]), 5)).toThrow();
  });
});

describe('normalizeRoomCode', () => {
  it('removes spaces', () => {
    expect(normalizeRoomCode(' 48 27 ')).toBe('4827');
  });
});

describe('isValidRoomCode', () => {
  it('accepts a good code', () => {
    expect(isValidRoomCode('4827')).toBe(true);
    expect(isValidRoomCode('0001')).toBe(true);
  });

  it('rejects wrong lengths and anything but digits', () => {
    expect(isValidRoomCode('482')).toBe(false);
    expect(isValidRoomCode('48271')).toBe(false);
    expect(isValidRoomCode('48a7')).toBe(false);
    expect(isValidRoomCode('48-7')).toBe(false);
  });
});
