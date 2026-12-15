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
  it('has the right length and only uses the alphabet', () => {
    for (let i = 0; i < 1000; i++) {
      const code = generateRoomCode();
      expect(code).toHaveLength(ROOM_CODE_LENGTH);
      expect(isValidRoomCode(code)).toBe(true);
    }
  });

  it('never contains ambiguous characters', () => {
    for (const char of '0O1IL') {
      expect(ROOM_CODE_ALPHABET).not.toContain(char);
    }
  });

  it('maps random() to alphabet positions', () => {
    // 0 -> first letter; 0.9999 -> last letter.
    expect(generateRoomCode(sequence([0]))).toBe('AAAA');
    expect(generateRoomCode(sequence([0.9999]))).toBe('9999');
  });
});

describe('generateUniqueRoomCode', () => {
  it('skips codes that are already taken', () => {
    const taken = new Set(['AAAA']);
    // First 4 draws give AAAA (taken), next 4 give BBBB.
    // 1.5 slots in, so floating-point rounding can't land us back on 'A'.
    const step = 1.5 / ROOM_CODE_ALPHABET.length;
    const random = sequence([0, 0, 0, 0, step, step, step, step]);
    expect(generateUniqueRoomCode(taken, random)).toBe('BBBB');
  });

  it('throws instead of looping forever', () => {
    expect(() => generateUniqueRoomCode(new Set(['AAAA']), sequence([0]), 5)).toThrow();
  });
});

describe('normalizeRoomCode', () => {
  it('trims and upper-cases', () => {
    expect(normalizeRoomCode('  k7qf ')).toBe('K7QF');
  });
});

describe('isValidRoomCode', () => {
  it('accepts a good code', () => {
    expect(isValidRoomCode('K7QF')).toBe(true);
  });

  it('rejects wrong length, lower case and ambiguous characters', () => {
    expect(isValidRoomCode('K7Q')).toBe(false);
    expect(isValidRoomCode('K7QFX')).toBe(false);
    expect(isValidRoomCode('k7qf')).toBe(false);
    expect(isValidRoomCode('K0QF')).toBe(false);
    expect(isValidRoomCode('KLQF')).toBe(false);
  });
});
