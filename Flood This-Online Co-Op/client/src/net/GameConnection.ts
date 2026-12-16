import { Client, type Room } from '@colyseus/sdk';
import { DEFAULT_SERVER_PORT, FloodState, ROOM_NAME } from '@flood/shared';

/** A joined Flood room, typed with our state schema. */
// `unknown` is the server room type parameter: we pass the state class
// explicitly instead of importing server code into the client bundle.
export type FloodRoomConnection = Room<unknown, FloodState>;

/** sessionStorage key for the reconnection token. */
const SESSION_KEY = 'flood:reconnectionToken';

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

/**
 * Thin wrapper over the Colyseus client, so scenes don't touch the SDK directly.
 *
 * Reconnecting happens at two levels:
 * - The SDK reconnects by itself when the connection drops (phone locked,
 *   Wi-Fi blip) and the page is still alive. The server holds the seat for
 *   RECONNECT_SECONDS.
 * - Mobile browsers sometimes reload a page that was in the background for a
 *   while. For that, the reconnection token is kept in sessionStorage (per
 *   tab, cleared when the tab closes), and restore() uses it on start-up.
 */
/** How long to keep trying to wake the server before giving up (free hosting takes up to a minute). */
const WAKE_TIMEOUT_MS = 90_000;

export class GameConnection {
  private readonly client = new Client(serverUrl());
  private waking: Promise<void> | null = null;
  /** True once the server has answered, so scenes know whether to say "waking up". */
  awake = false;

  /**
   * Makes sure the server is up. The free hosting plan puts the server to
   * sleep after 15 idle minutes, and the first request then takes about a
   * minute. The page calls this as soon as it opens, so the server is
   * usually awake by the time someone taps Host or Join. Safe to call often.
   */
  wake(): Promise<void> {
    this.waking ??= pingUntilAwake(`${serverUrl()}/health`).then(
      () => {
        this.awake = true;
      },
      (error: unknown) => {
        this.waking = null; // let the next tap try again
        throw error;
      },
    );
    return this.waking;
  }

  /** Creates a new room. The server picks the room code (= room ID). */
  async host(): Promise<FloodRoomConnection> {
    await this.wake();
    return this.track(await this.client.create<FloodState>(ROOM_NAME, {}, FloodState));
  }

  /** Joins an existing room by its code. Rejects with a Colyseus error on failure. */
  async join(code: string): Promise<FloodRoomConnection> {
    await this.wake();
    return this.track(await this.client.joinById<FloodState>(code, {}, FloodState));
  }

  /** Rejoins the room this tab was in before a reload, if its seat is still held. */
  async restore(): Promise<FloodRoomConnection | null> {
    const token = sessionStorage.getItem(SESSION_KEY);
    if (!token) return null;
    try {
      return this.track(await this.client.reconnect<FloodState>(token, FloodState));
    } catch {
      // The seat expired or the room is gone: start fresh.
      this.forget();
      return null;
    }
  }

  /** Leaves on purpose: the server frees the seat, and this tab won't try to come back. */
  async leave(room: FloodRoomConnection): Promise<void> {
    this.forget();
    await room.leave();
  }

  private forget(): void {
    sessionStorage.removeItem(SESSION_KEY);
  }

  private track(room: FloodRoomConnection): FloodRoomConnection {
    const save = (): void => {
      sessionStorage.setItem(SESSION_KEY, room.reconnectionToken);
    };
    save();
    // The token can change on each reconnect.
    room.onReconnect(save);
    // Retry quickly: when a phone wakes up, the player is looking at the
    // screen, and the server only holds the seat for a limited time.
    room.reconnection.maxDelay = 2000;
    return room;
  }
}

/** Asks /health until it answers, for up to WAKE_TIMEOUT_MS. */
async function pingUntilAwake(url: string): Promise<void> {
  const deadline = Date.now() + WAKE_TIMEOUT_MS;
  for (;;) {
    try {
      const response = await fetch(url, { cache: 'no-store', signal: AbortSignal.timeout(20_000) });
      if (response.ok) return;
    } catch {
      // Not up yet (or the network blinked): try again below.
    }
    if (Date.now() > deadline) throw new Error('The game server did not wake up in time');
    await new Promise((resolve) => setTimeout(resolve, 2000));
  }
}
