/** Name the room type is registered under on the server, and joined by on the client. */
export const ROOM_NAME = 'flood';

/** Two players per room: this is a 2-player co-op game. */
export const MAX_PLAYERS = 2;

/** Port the game server listens on when PORT isn't set. */
export const DEFAULT_SERVER_PORT = 2567;

/**
 * Server simulation and network update rate, in ticks per second. Each tick
 * the server applies inputs, steps the game rules and sends the changes.
 * 20 Hz keeps bandwidth and server CPU low; clients smooth the gaps by
 * interpolating (M3). Raising it makes input feel snappier at the cost of
 * more messages per second.
 */
export const TICK_RATE = 20;

/**
 * Players pick one of the original's four ants in the lobby:
 * 1 brown, 2 red, 3 orange, 4 grey. The two players' ants are always different.
 */
export const ANT_COUNT = 4;
/**
 * And one of the original's six leaves (the thing they catch rain with:
 * a leaf, a flower, a cup...). Both players may pick the same one.
 */
export const LEAF_COUNT = 6;

/** Each slot's ant until its player picks another: red for the host, grey for the joiner. */
export const DEFAULT_ANTS = [2, 4] as const;

/** Seconds of 3-2-1 before a round starts, and before it resumes after a pause. */
export const COUNTDOWN_SECONDS = 3;

/**
 * How long a dropped player's seat is held, in seconds. Phones lock their
 * screens and switch apps all the time; within this window they come back
 * into the same round. The partner sees the round paused meanwhile.
 */
export const RECONNECT_SECONDS = 20;

/**
 * Room codes are 4 digits: quick to read out and to type on a phone's number
 * pad, and with no letters there's nothing to confuse (0/O, 1/I/L).
 * That's 10,000 codes; the server picks one that isn't in use.
 */
export const ROOM_CODE_ALPHABET = '0123456789';
export const ROOM_CODE_LENGTH = 4;

/** Query-string key used by invite links, e.g. https://example.com/?room=4827 */
export const INVITE_QUERY_KEY = 'room';
