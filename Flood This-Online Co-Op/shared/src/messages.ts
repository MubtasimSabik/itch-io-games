import { ANT_COUNT, LEAF_COUNT } from './constants';
import type { AntInput } from './logic/types';

/**
 * Client -> server messages. Clients only ever send inputs: never positions,
 * drop counts or scores. The server decides what happens.
 *
 *   'input'  InputMessage  one per client step (TICK_RATE per second)
 *   'ready'  ReadyMessage  the Ready / Play again button
 *   'pickAnt' PickAntMessage  choosing an ant in the lobby
 *   'pickLeaf' PickLeafMessage  choosing a leaf in the lobby
 *
 * Inputs are numbered so the client can predict its own ant: it moves the ant
 * straight away, and when the server reports the last input it applied
 * (`ackSeq` in PlayerState), the client re-runs only the newer ones on top of
 * the server's position. See client/src/net/Prediction.ts.
 */
export const Messages = {
  input: 'input',
  ready: 'ready',
  pickAnt: 'pickAnt',
  pickLeaf: 'pickLeaf',
} as const;

export type MoveDirection = -1 | 0 | 1;

export interface InputMessage extends AntInput {
  /** Increases by 1 with every input a client sends. */
  seq: number;
}

/** Messages arrive from the network, so the server checks their shape before trusting them. */
export function isInputMessage(value: unknown): value is InputMessage {
  if (typeof value !== 'object' || value === null) return false;
  const v = value as Record<string, unknown>;
  return (
    typeof v.seq === 'number' &&
    Number.isInteger(v.seq) &&
    v.seq >= 0 &&
    (v.move === -1 || v.move === 0 || v.move === 1) &&
    typeof v.jump === 'boolean' &&
    typeof v.pour === 'boolean'
  );
}

export interface ReadyMessage {
  ready: boolean;
}

export function isReadyMessage(value: unknown): value is ReadyMessage {
  return (
    typeof value === 'object' &&
    value !== null &&
    typeof (value as Record<string, unknown>).ready === 'boolean'
  );
}

export interface PickAntMessage {
  ant: number;
}

export function isPickAntMessage(value: unknown): value is PickAntMessage {
  if (typeof value !== 'object' || value === null) return false;
  const ant = (value as Record<string, unknown>).ant;
  return typeof ant === 'number' && Number.isInteger(ant) && ant >= 1 && ant <= ANT_COUNT;
}

export interface PickLeafMessage {
  leaf: number;
}

export function isPickLeafMessage(value: unknown): value is PickLeafMessage {
  if (typeof value !== 'object' || value === null) return false;
  const leaf = (value as Record<string, unknown>).leaf;
  return typeof leaf === 'number' && Number.isInteger(leaf) && leaf >= 1 && leaf <= LEAF_COUNT;
}
