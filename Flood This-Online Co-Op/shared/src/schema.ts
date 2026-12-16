/**
 * Room state, as synced by Colyseus from server to clients.
 *
 * Defined with the schema() builder from @colyseus/schema v5 instead of
 * decorators, so neither the server (tsx) nor the client (Vite) needs the
 * experimentalDecorators / useDefineForClassFields compiler flags.
 *
 * Both sides import these same classes: the server to hold the state, the
 * client to decode it with full types.
 *
 * This is a mirror of the game state in logic/types.ts, minus what clients
 * don't need to draw (timers, the random seed). The server copies the game
 * state into it after every tick; Colyseus then sends only what changed.
 */
import { schema, t, type SchemaType } from '@colyseus/schema';

export const PlayerState = schema(
  {
    /** 1 for the host, 2 for the joiner. Picks the ant and the colour. */
    slot: t.uint8().default(0),
    /** False while the player's connection has dropped and their seat is held. */
    connected: t.boolean().default(true),
    /** Tapped Ready (lobby) or Play again (game over). */
    ready: t.boolean().default(false),
    /** Which of the original's ants this player picked (1-4, see ANT_COUNT). */
    ant: t.uint8().default(0),
    /** Which of the original's leaves this player catches rain with (1-6, see LEAF_COUNT). */
    leaf: t.uint8().default(1),

    // The player's ant. Positions are feet, in world units. Sent as float64:
    // the client replays movement from these values, and a y of -3.4500000477
    // (float32) instead of -3.45 is just below the platform, so the replayed
    // ant falls through it. Note: t.number() isn't enough, it quietly sends
    // float32 when the rounding error is under 0.0001 (see schema.test.ts).
    x: t.float64().default(0),
    y: t.float64().default(0),
    facing: t.int8().default(1),
    grounded: t.boolean().default(true),
    // Movement internals. Only the player's own client uses these: to
    // predict its ant, it restarts from exactly the server's movement state.
    vy: t.float64().default(0),
    coyoteTimer: t.float64().default(0),
    jumpBufferTimer: t.float64().default(0),
    /** The last input (by seq) the server applied to this ant. */
    ackSeq: t.uint32().default(0),

    drops: t.uint8().default(0),
    air: t.uint8().default(0),
    alive: t.boolean().default(true),
    caught: t.uint16().default(0),
    poured: t.uint16().default(0),
  },
  'PlayerState',
);
export type PlayerState = SchemaType<typeof PlayerState>;

export const DropView = schema(
  {
    x: t.float32().default(0),
    y: t.float32().default(0),
  },
  'DropView',
);
export type DropView = SchemaType<typeof DropView>;

/**
 * Where the room is in the session:
 *   lobby      waiting for two players to tap Ready
 *   countdown  3-2-1, before a round starts or resumes
 *   playing    the round is running
 *   paused     a player's connection dropped; waiting for them to come back
 *   over       the round has ended; Play again goes back through countdown
 */
export type RoundPhase = 'lobby' | 'countdown' | 'playing' | 'paused' | 'over';

export const FloodState = schema(
  {
    phase: t.string().default('lobby'),
    /** Whole seconds left in the countdown (3, 2, 1). */
    countdown: t.uint8().default(0),
    /** Whole seconds left for a dropped player to come back. */
    pauseSecondsLeft: t.uint8().default(0),
    /** Keyed by Colyseus sessionId. */
    players: t.map(PlayerState),
    /** Falling drops, keyed by drop id. */
    drops: t.map(DropView),

    // Flood progress (see logic/water.ts).
    smallPuddles: t.uint8().default(0),
    longPuddle: t.boolean().default(false),
    waterLayers: t.uint8().default(0),

    /** Clouds are grey and the clock runs. */
    raining: t.boolean().default(false),
    /**
     * Game steps since the round started. Lets the client place drops on a
     * smooth timeline instead of by when each update happened to arrive.
     */
    tick: t.uint32().default(0),
    /** Team score in seconds. */
    clock: t.float32().default(0),
  },
  'FloodState',
);
export type FloodState = SchemaType<typeof FloodState>;
