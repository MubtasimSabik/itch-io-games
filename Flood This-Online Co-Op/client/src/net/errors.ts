import { ErrorCode } from '@colyseus/sdk';

/**
 * Turns a failed host/join into a sentence a player understands.
 *
 * Colyseus reports both "no such room" and "room is full" with the same code
 * (MATCHMAKE_INVALID_ROOM_ID, 522): a full room is "locked", and locked rooms
 * can't be joined by ID. The message text is the only way to tell them apart:
 *   room "4827" not found   |   room "4827" is locked
 * (checked against @colyseus/core 0.18's MatchMaker.joinById).
 */
export function describeConnectionError(error: unknown, code?: string): string {
  const errorCode = (error as { code?: unknown } | null)?.code;
  const message = error instanceof Error ? error.message : '';

  if (errorCode === ErrorCode.MATCHMAKE_INVALID_ROOM_ID) {
    if (message.includes('locked')) return 'That room is full. Only 2 players per room.';
    return code
      ? `No game found with code ${code}. Check the code and try again.`
      : 'Game not found.';
  }

  // Anything else is almost always a network problem: the server is down,
  // asleep (free hosting), or the phone is offline.
  console.error('Connection error', error);
  return "Can't reach the game server. Check your connection and try again.";
}
