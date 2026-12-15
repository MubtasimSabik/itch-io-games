import { Client, type Room } from '@colyseus/sdk';
import { DEFAULT_SERVER_PORT, FloodState, ROOM_NAME } from '@flood/shared';

/** A joined Flood room, typed with our state schema. */
// `unknown` is the server room type parameter: we pass the state class
// explicitly instead of importing server code into the client bundle.
export type FloodRoomConnection = Room<unknown, FloodState>;

/**
 * Where the game server is.
 * - In production, VITE_SERVER_URL is set at build time (e.g. wss://... host).
 * - In development, it's the same host the page came from, on the server
 *   port. Then a phone that opened http://192.168.x.x:5173 connects to
 *   http://192.168.x.x:2567 with no config.
 */
function serverUrl(): string {
  const fromEnv = import.meta.env.VITE_SERVER_URL;
  if (fromEnv) return fromEnv;
  return `${window.location.protocol}//${window.location.hostname}:${DEFAULT_SERVER_PORT}`;
}

/** Thin wrapper over the Colyseus client, so scenes don't touch the SDK directly. */
export class GameConnection {
  private readonly client = new Client(serverUrl());

  /** Creates a new room. The server picks the room code (= room ID). */
  host(): Promise<FloodRoomConnection> {
    return this.client.create<FloodState>(ROOM_NAME, {}, FloodState);
  }

  /** Joins an existing room by its code. Rejects with a Colyseus error on failure. */
  join(code: string): Promise<FloodRoomConnection> {
    return this.client.joinById<FloodState>(code, {}, FloodState);
  }
}
