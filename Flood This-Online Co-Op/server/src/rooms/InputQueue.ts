import { NO_INPUT, type AntInput, type InputMessage } from '@flood/shared';

/**
 * Steps a player can bank while their inputs are late. Lets the ant catch up
 * after a network hiccup, without letting anyone run faster than normal.
 */
const MAX_BUDGET = 4;

/**
 * Ticks without any input before the server takes over the ant (it stops
 * walking and falls normally). Covers normal network jitter; past that, the
 * player has probably switched apps.
 */
const MAX_WAIT_TICKS = 5;

/**
 * One player's inputs, waiting to be applied.
 *
 * Each input is exactly one movement step, on the server as on the client.
 * That's what makes the client's prediction match: the server moves the ant
 * for the same inputs, in the same order, with the same rules.
 *
 * Inputs don't arrive evenly over the network: sometimes two in one tick,
 * sometimes none. So the server applies however many have arrived, limited
 * by a budget that grows by one step per tick (a "token bucket"). On average
 * that's one step per tick, the same as the client sends, so a modified
 * client can't move faster by sending inputs faster.
 */
export class InputQueue {
  private readonly waiting: InputMessage[] = [];
  private budget = 0;
  private ticksWithoutInput = 0;
  /** seq of the last input applied. 0 = none yet. */
  ackSeq = 0;

  push(input: InputMessage): void {
    // Ignore old or repeated inputs (e.g. a duplicate after a reconnect).
    const newest = this.waiting.at(-1)?.seq ?? this.ackSeq;
    if (input.seq <= newest) return;
    this.waiting.push(input);
  }

  /** The movement steps to apply this tick (often one, sometimes none or a few). */
  takeForTick(): AntInput[] {
    this.budget = Math.min(MAX_BUDGET, this.budget + 1);

    const steps: AntInput[] = [];
    while (this.budget >= 1 && this.waiting.length > 0) {
      const input = this.waiting.shift();
      if (input === undefined) break;
      steps.push({ move: input.move, jump: input.jump, pour: input.pour });
      this.ackSeq = input.seq;
      this.budget--;
    }

    if (steps.length > 0) {
      this.ticksWithoutInput = 0;
      return steps;
    }

    // Nothing arrived. Briefly, the ant just waits for the late input. After
    // that, the server moves it with no input, so it stops and falls.
    this.ticksWithoutInput++;
    return this.ticksWithoutInput > MAX_WAIT_TICKS ? [NO_INPUT] : [];
  }

  /** Forget waiting inputs, e.g. at the start of a new round. ackSeq only grows. */
  clear(): void {
    this.waiting.length = 0;
    this.budget = 0;
    this.ticksWithoutInput = 0;
  }
}
