import {
  createAnt,
  moveAnt,
  type AntInput,
  type AntState,
  type InputMessage,
  type PlayerState,
} from '@flood/shared';

/** A correction bigger than this (world units) snaps instead of blending. */
const SNAP_DISTANCE = 1;
/** How quickly a correction blends away: about 63% of it every this many seconds. */
const CORRECTION_TIME = 0.1;
/** Inputs kept for replay. Far more than a normal round trip needs. */
const MAX_PENDING = 60;

export interface AntPose {
  x: number;
  y: number;
  facing: -1 | 1;
  grounded: boolean;
}

/**
 * Client-side prediction for the player's own ant.
 *
 * Without it, a button press has to reach the server, wait for its next tick
 * and come back before the ant moves: 50-150 ms that feel like lag. Instead:
 *
 * 1. Every client step, the input is numbered, sent to the server, and also
 *    applied straight away to a local copy of the ant with the same shared
 *    moveAnt() the server uses. The input is kept in `pending`.
 * 2. When a server update arrives, it says which input it applied last
 *    (ackSeq). The local ant restarts from the server's ant, and the inputs
 *    the server hasn't applied yet are replayed on top. If client and server
 *    agree (the usual case), the result is exactly where the ant already was.
 * 3. If they disagree (a late packet, a step the server repeated), the
 *    difference is kept as an offset that fades out over ~0.1 s, so the
 *    correction is never a visible jump.
 *
 * Only movement is predicted. Catching, pouring, air and drowning are always
 * the server's decision.
 */
export class OwnAntPredictor {
  private seq = 0;
  private pending: InputMessage[] = [];
  /** The ant after the latest step, and after the one before (for smooth drawing). */
  private current: AntState | null = null;
  private previous: AntState | null = null;
  /** The fading correction, added when drawing. */
  private errorX = 0;
  private errorY = 0;

  constructor(
    private readonly send: (input: InputMessage) => void,
    private readonly stepSeconds: number,
  ) {}

  /** How many steps ahead of the server the prediction is. Drops use this to line up. */
  get stepsAhead(): number {
    return this.pending.length;
  }

  /** One fixed client step: send the input and apply it locally. */
  step(input: AntInput): void {
    const message: InputMessage = { ...input, seq: ++this.seq };
    this.send(message);
    if (this.current === null) return; // not predicting (no ant yet, or drowned)

    this.previous = { ...this.current };
    moveAnt(this.current, input, this.stepSeconds);
    this.pending.push(message);
    if (this.pending.length > MAX_PENDING) this.pending.shift();
  }

  /**
   * Stop predicting until the next server update, e.g. when the round pauses
   * or ends. Inputs the server never applied are dropped, not replayed later.
   */
  reset(): void {
    this.current = null;
    this.previous = null;
    this.pending = [];
    this.errorX = 0;
    this.errorY = 0;
  }

  /** A server update arrived: restart from the server's ant and replay what it hasn't seen. */
  reconcile(server: PlayerState): void {
    if (!server.alive) {
      // A drowned ant doesn't move, so there's nothing to predict.
      this.current = null;
      this.previous = null;
      this.pending = [];
      return;
    }

    const ant = antFromServer(server);
    this.pending = this.pending.filter((input) => input.seq > server.ackSeq);
    for (const input of this.pending) moveAnt(ant, input, this.stepSeconds);

    if (this.current === null || this.previous === null) {
      this.current = ant;
      this.previous = { ...ant };
      return;
    }

    const dx = this.current.x - ant.x;
    const dy = this.current.y - ant.y;
    if (Math.hypot(dx + this.errorX, dy + this.errorY) > SNAP_DISTANCE) {
      // Far off (e.g. the very first update): just go there.
      this.errorX = 0;
      this.errorY = 0;
      this.previous = { ...ant };
    } else {
      // Keep what's on screen where it is: move both stored steps by the
      // correction, and carry the correction as an offset that fades.
      this.errorX += dx;
      this.errorY += dy;
      this.previous.x -= dx;
      this.previous.y -= dy;
    }
    this.current = ant;
  }

  /**
   * Where to draw the ant this frame. `alpha` (0..1) is how far we are
   * between the last step and the next, so drawing is smooth at any frame rate.
   */
  pose(alpha: number, frameSeconds: number): AntPose | null {
    if (this.current === null || this.previous === null) return null;

    const fade = Math.exp(-frameSeconds / CORRECTION_TIME);
    this.errorX *= fade;
    this.errorY *= fade;

    return {
      x: lerp(this.previous.x, this.current.x, alpha) + this.errorX,
      y: lerp(this.previous.y, this.current.y, alpha) + this.errorY,
      facing: this.current.facing,
      grounded: this.current.grounded,
    };
  }
}

/** The ant's movement state, as the server last had it. */
function antFromServer(server: PlayerState): AntState {
  const ant = createAnt(server.x, server.y);
  ant.vy = server.vy;
  ant.facing = server.facing < 0 ? -1 : 1;
  ant.grounded = server.grounded;
  ant.coyoteTimer = server.coyoteTimer;
  ant.jumpBufferTimer = server.jumpBufferTimer;
  return ant;
}

export function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}
