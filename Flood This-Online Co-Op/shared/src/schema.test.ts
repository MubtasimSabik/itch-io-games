import { Decoder, Encoder } from '@colyseus/schema';
import { describe, expect, it } from 'vitest';
import { FLOOR_Y, PLATFORMS } from './logic/level';
import { FloodState, PlayerState } from './schema';

/** Sends a state through the real Colyseus encoder and decoder, as the network would. */
function roundTrip(state: FloodState): FloodState {
  const bytes = new Encoder(state).encodeAll();
  const received = new FloodState();
  new Decoder(received).decode(bytes);
  return received;
}

describe('schema', () => {
  it('sends ant positions exactly, so client replays land on platforms', () => {
    // float32 would turn -3.45 into -3.4500000477, just below the platform.
    for (const top of [FLOOR_Y, ...PLATFORMS.map((p) => p.top)]) {
      const state = new FloodState();
      const player = new PlayerState();
      player.y = top;
      player.x = 1.234567;
      state.players.set('a', player);
      const received = roundTrip(state).players.get('a');
      expect(received?.y).toBe(top);
      expect(received?.x).toBe(1.234567);
    }
  });
});
