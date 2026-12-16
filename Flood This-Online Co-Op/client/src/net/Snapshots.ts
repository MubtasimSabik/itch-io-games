import type { FloodState } from '@flood/shared';
import { lerp, type AntPose } from './Prediction';

/**
 * Draw other players this far in the past. With updates every 50 ms, there
 * are then almost always two updates to blend between, even if one arrives
 * late. That's the trade: 100 ms of delay on your partner, but smooth
 * movement instead of 20 jumps a second.
 */
export const INTERPOLATION_DELAY_MS = 100;

const MAX_SNAPSHOTS = 20;

interface Snapshot {
  /** When it arrived (performance.now()). */
  time: number;
  ants: Map<string, AntPose>;
}

/** Recent ant positions from the server, for drawing other players smoothly. */
export class SnapshotBuffer {
  private readonly snapshots: Snapshot[] = [];

  /** Call on every state update. */
  record(state: FloodState, time: number): void {
    const ants = new Map<string, AntPose>();
    for (const [sessionId, player] of state.players) {
      ants.set(sessionId, {
        x: player.x,
        y: player.y,
        facing: player.facing < 0 ? -1 : 1,
        grounded: player.grounded,
      });
    }
    this.snapshots.push({ time, ants });
    if (this.snapshots.length > MAX_SNAPSHOTS) this.snapshots.shift();
  }

  /** Where an ant was at `renderTime`, blended between the two updates around it. */
  pose(sessionId: string, renderTime: number): AntPose | null {
    // Find the first snapshot after renderTime; blend with the one before it.
    for (let i = 1; i < this.snapshots.length; i++) {
      const after = this.snapshots[i];
      const before = this.snapshots[i - 1];
      if (!after || !before || after.time < renderTime) continue;

      const a = before.ants.get(sessionId);
      const b = after.ants.get(sessionId);
      if (!a || !b) return b ?? a ?? null;
      const t = Math.min(1, Math.max(0, (renderTime - before.time) / (after.time - before.time)));
      return { x: lerp(a.x, b.x, t), y: lerp(a.y, b.y, t), facing: b.facing, grounded: b.grounded };
    }
    // renderTime is past the newest update (updates stopped): hold the latest.
    return this.snapshots.at(-1)?.ants.get(sessionId) ?? null;
  }
}
