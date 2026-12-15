import { ROOM_CODE_ALPHABET, ROOM_CODE_LENGTH } from '../constants';

/**
 * Builds a random room code. `random` is injectable so tests can make the
 * output deterministic; in production it's Math.random.
 */
export function generateRoomCode(random: () => number = Math.random): string {
  let code = '';
  for (let i = 0; i < ROOM_CODE_LENGTH; i++) {
    const index = Math.floor(random() * ROOM_CODE_ALPHABET.length);
    code += ROOM_CODE_ALPHABET.charAt(index);
  }
  return code;
}

/**
 * Generates codes until one isn't in `taken`. Gives up after `maxAttempts`
 * so a bug (or a nearly full code space) can't hang the server.
 */
export function generateUniqueRoomCode(
  taken: ReadonlySet<string>,
  random: () => number = Math.random,
  maxAttempts = 100,
): string {
  for (let attempt = 0; attempt < maxAttempts; attempt++) {
    const code = generateRoomCode(random);
    if (!taken.has(code)) return code;
  }
  throw new Error(`Could not find a free room code after ${maxAttempts} attempts`);
}

/**
 * Turns what a player typed (or what came from an invite link) into the
 * canonical form: trimmed and upper-case. "k7qf " -> "K7QF".
 */
export function normalizeRoomCode(input: string): string {
  return input.trim().toUpperCase();
}

/** True if `code` is exactly ROOM_CODE_LENGTH characters, all from the alphabet. */
export function isValidRoomCode(code: string): boolean {
  if (code.length !== ROOM_CODE_LENGTH) return false;
  for (const char of code) {
    if (!ROOM_CODE_ALPHABET.includes(char)) return false;
  }
  return true;
}
