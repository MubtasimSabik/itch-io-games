import { COUNTDOWN_SECONDS, RECONNECT_SECONDS, type RoundPhase } from '@flood/shared';

/** Where the room is in the session. See RoundPhase in shared/schema.ts. */
export interface Flow {
  phase: RoundPhase;
  /** Seconds left in the countdown. */
  countdownLeft: number;
  /** Seconds left for a dropped player to come back. */
  pauseLeft: number;
  /** The countdown is resuming a paused round, not starting a new one. */
  resuming: boolean;
}

/** Things that happen to a room. The room works out when they happen. */
export type FlowEvent =
  /** Both players are here, connected, and have tapped Ready (or Play again). */
  | { type: 'bothReady' }
  /** A player's connection dropped without them leaving. Their seat is held. */
  | { type: 'dropped' }
  /** The dropped player came back, so both are connected again. */
  | { type: 'reconnected' }
  /** A player left for good: on purpose, or their reconnect window ran out. */
  | { type: 'left' }
  /** One fixed server tick. `gameOver`: the rules say everyone has drowned. */
  | { type: 'tick'; dt: number; gameOver: boolean };

export function createFlow(): Flow {
  return { phase: 'lobby', countdownLeft: 0, pauseLeft: 0, resuming: false };
}

/**
 * The room's state machine, as a pure function: (flow, event) -> new flow.
 * `startNewGame` tells the room to set up a fresh round.
 *
 *   lobby/over --bothReady--> countdown --3 s--> playing --everyone drowned--> over
 *   playing --dropped--> paused --reconnected--> countdown (resume) --3 s--> playing
 *   paused --left (window ran out)--> over
 *   countdown (new round) --dropped/left--> lobby
 */
export function applyFlowEvent(
  flow: Flow,
  event: FlowEvent,
): { flow: Flow; startNewGame: boolean } {
  const next = { ...flow };
  let startNewGame = false;

  switch (event.type) {
    case 'bothReady':
      if (flow.phase === 'lobby' || flow.phase === 'over') {
        next.phase = 'countdown';
        next.countdownLeft = COUNTDOWN_SECONDS;
        next.resuming = false;
        startNewGame = true;
      }
      break;

    case 'dropped':
      if (flow.phase === 'playing' || (flow.phase === 'countdown' && flow.resuming)) {
        next.phase = 'paused';
        next.pauseLeft = RECONNECT_SECONDS;
      } else if (flow.phase === 'countdown') {
        next.phase = 'lobby'; // not started yet: just cancel
      }
      // In the lobby or after game over, a drop changes nothing: the seat is
      // held, and the player can come back.
      break;

    case 'reconnected':
      if (flow.phase === 'paused') {
        next.phase = 'countdown';
        next.countdownLeft = COUNTDOWN_SECONDS;
        next.resuming = true;
      }
      break;

    case 'left':
      if (flow.phase === 'playing' || flow.phase === 'paused' || flow.resuming) {
        next.phase = 'over'; // the round can't go on: show the score
      } else if (flow.phase === 'countdown') {
        next.phase = 'lobby';
      }
      next.resuming = false;
      break;

    case 'tick':
      if (flow.phase === 'countdown') {
        next.countdownLeft = flow.countdownLeft - event.dt;
        if (next.countdownLeft <= 1e-9) {
          next.phase = 'playing';
          next.countdownLeft = 0;
          next.resuming = false;
        }
      } else if (flow.phase === 'paused') {
        next.pauseLeft = Math.max(0, flow.pauseLeft - event.dt);
      } else if (flow.phase === 'playing' && event.gameOver) {
        next.phase = 'over';
      }
      break;
  }

  return { flow: next, startNewGame };
}
