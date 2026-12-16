/** How quickly the clock is nudged towards its target: about 63% of the gap every this many ms. */
const SMOOTHING_MS = 250;
/** Further off than this (in ticks), jump instead of nudging: a new round, or a long stall. */
const SNAP_TICKS = 10;

/**
 * A smooth estimate of "which game step is it right now?" from this phone's
 * point of view, in fractional ticks.
 *
 * The obvious estimate (the last update's tick, plus the time since it
 * arrived, plus how far the prediction runs ahead) jumps around: updates
 * arrive unevenly, and the prediction's lead changes in whole ticks. Drawing
 * drops from it made them stutter. So this clock runs at real-time speed and
 * is only nudged towards that estimate, which filters out the jumps.
 */
export class TickClock {
  private tick: number | null = null;

  /**
   * Advances the clock by one frame and returns the current render tick.
   * `target` is the rough estimate described above.
   */
  advance(target: number, frameMs: number, stepMs: number): number {
    if (this.tick === null || Math.abs(target - this.tick) > SNAP_TICKS) {
      this.tick = target;
      return this.tick;
    }
    this.tick += frameMs / stepMs; // real time moves on
    this.tick += (target - this.tick) * (1 - Math.exp(-frameMs / SMOOTHING_MS));
    return this.tick;
  }

  /** Forget the estimate, e.g. while not playing. */
  reset(): void {
    this.tick = null;
  }
}
