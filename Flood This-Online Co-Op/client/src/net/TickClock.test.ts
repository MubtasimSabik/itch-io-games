import { describe, expect, it } from 'vitest';
import { TickClock } from './TickClock';

const FRAME_MS = 1000 / 60;
const STEP_MS = 50;

describe('TickClock', () => {
  it('moves at an even speed even when its target jumps around', () => {
    const clock = new TickClock();
    const steps: number[] = [];
    let previous = clock.advance(100, FRAME_MS, STEP_MS);
    for (let frame = 1; frame <= 600; frame++) {
      const realTick = 100 + (frame * FRAME_MS) / STEP_MS;
      // The rough estimate wobbles like the real one: it changes when an
      // update arrives (every 3 frames at 20 Hz), by up to a whole tick
      // (the prediction's lead going up or down by one).
      const wobble = [0, 1, -1, 0.5, -0.5, 1, 0][Math.floor(frame / 3) % 7] ?? 0;
      const tick = clock.advance(realTick + wobble, FRAME_MS, STEP_MS);
      steps.push(tick - previous);
      previous = tick;
    }
    // A frame is a third of a tick. The smoothed clock never runs backwards,
    // and each frame stays within 0.1 tick of even speed: under 2 px for a
    // falling drop, where the raw estimate would jump 16 px.
    const perFrame = FRAME_MS / STEP_MS;
    for (const step of steps.slice(60)) {
      expect(step).toBeGreaterThan(0);
      expect(Math.abs(step - perFrame)).toBeLessThan(0.1);
    }
  });

  it('jumps straight to a far-away target (e.g. a new round)', () => {
    const clock = new TickClock();
    clock.advance(500, FRAME_MS, STEP_MS);
    expect(clock.advance(3, FRAME_MS, STEP_MS)).toBe(3);
  });
});
