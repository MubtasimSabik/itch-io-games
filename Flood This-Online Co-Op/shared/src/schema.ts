/**
 * Room state, as synced by Colyseus from server to clients.
 *
 * Defined with the schema() builder from @colyseus/schema v5 instead of
 * decorators, so neither the server (tsx) nor the client (Vite) needs the
 * experimentalDecorators / useDefineForClassFields compiler flags.
 *
 * Both sides import these same classes: the server to hold the state, the
 * client to decode it with full types.
 */
import { schema, t, type SchemaType } from '@colyseus/schema';

export const PlayerState = schema(
  {
    /** 1 for the host, 2 for the joiner. Drives colour identity later on. */
    slot: t.uint8().default(0),
    /** False while the player's connection has dropped (reconnect window, M3). */
    connected: t.boolean().default(true),
  },
  'PlayerState',
);
export type PlayerState = SchemaType<typeof PlayerState>;

export const FloodState = schema(
  {
    /** Keyed by Colyseus sessionId. */
    players: t.map(PlayerState),
  },
  'FloodState',
);
export type FloodState = SchemaType<typeof FloodState>;
