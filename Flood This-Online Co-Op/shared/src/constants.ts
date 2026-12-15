/** Name the room type is registered under on the server, and joined by on the client. */
export const ROOM_NAME = 'flood';

/** Two players per room: this is a 2-player co-op game. */
export const MAX_PLAYERS = 2;

/** Port the game server listens on when PORT isn't set. */
export const DEFAULT_SERVER_PORT = 2567;

/**
 * Room codes are 4 characters from this alphabet. It leaves out characters that
 * are easy to confuse when reading a code aloud or typing it on a phone:
 * 0/O, 1/I/L. That leaves 31 characters, so 31^4 = ~923k possible codes.
 */
export const ROOM_CODE_ALPHABET = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
export const ROOM_CODE_LENGTH = 4;

/** Query-string key used by invite links, e.g. https://example.com/?room=K7QF */
export const INVITE_QUERY_KEY = 'room';
