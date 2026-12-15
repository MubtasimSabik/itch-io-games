/**
 * Client -> server messages. Clients only ever send inputs: never positions,
 * drop counts or scores. The server decides what happens.
 *
 *   'move'  { dir: -1 | 0 | 1 }  sent when the held direction changes
 *   'jump'  (no payload)         sent on press
 *   'pour'  (no payload)         sent on press
 *
 * Movement is a held state, so it's sent once per change, not every frame.
 * Jump and pour are presses: the server remembers them until its next tick.
 */
export const Messages = {
  move: 'move',
  jump: 'jump',
  pour: 'pour',
} as const;

export type MoveDirection = -1 | 0 | 1;

export interface MoveMessage {
  dir: MoveDirection;
}

/** Messages arrive from the network, so the server checks their shape before trusting them. */
export function isMoveMessage(value: unknown): value is MoveMessage {
  if (typeof value !== 'object' || value === null) return false;
  const dir = (value as { dir?: unknown }).dir;
  return dir === -1 || dir === 0 || dir === 1;
}
