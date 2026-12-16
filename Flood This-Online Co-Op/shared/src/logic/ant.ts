import { FLOOR_Y, FLOWERS, PLATFORMS, WALL_LEFT, WALL_RIGHT, type Flower } from './level';
import {
  AIR_LOSS_INTERVAL,
  AIR_REFILL_INTERVAL,
  BODY_HALF_WIDTH,
  BODY_HEIGHT,
  COYOTE_TIME,
  FEET_HALF_WIDTH,
  GRAVITY,
  HEAD_HEIGHT,
  JUMP_BUFFER,
  JUMP_SPEED,
  LEAF_HEIGHT,
  LEAF_OFFSET_X,
  MAX_AIR,
  WALK_SPEED,
} from './tuning';
import type { AntInput, AntState } from './types';

export function createAnt(x: number, y: number): AntState {
  return {
    x,
    y,
    vy: 0,
    facing: 1,
    grounded: true,
    coyoteTimer: 0,
    jumpBufferTimer: 0,
    drops: 0,
    air: MAX_AIR,
    airTimer: 0,
    alive: true,
    caught: 0,
    poured: 0,
  };
}

/** Where the leaf is: held at head height, on the side the ant faces. */
export function leafPosition(ant: AntState): { x: number; y: number } {
  return { x: ant.x + ant.facing * LEAF_OFFSET_X, y: ant.y + LEAF_HEIGHT };
}

/** Moves the ant for one step: walking, jumping, gravity and landing. Mutates `ant`. */
export function moveAnt(ant: AntState, input: AntInput, dt: number): void {
  // Walk. Facing only changes while moving, so the leaf stays put when you stop.
  if (input.move !== 0) ant.facing = input.move;
  const minX = WALL_LEFT + FEET_HALF_WIDTH;
  const maxX = WALL_RIGHT - FEET_HALF_WIDTH;
  ant.x = Math.min(maxX, Math.max(minX, ant.x + input.move * WALK_SPEED * dt));

  // Jump forgiveness, as in the original:
  // - coyote time: a jump still works for a moment after walking off an edge;
  // - jump buffer: a jump pressed just before landing happens on landing.
  ant.coyoteTimer = ant.grounded ? COYOTE_TIME : Math.max(0, ant.coyoteTimer - dt);
  ant.jumpBufferTimer = input.jump ? JUMP_BUFFER : Math.max(0, ant.jumpBufferTimer - dt);
  if (ant.jumpBufferTimer > 0 && ant.coyoteTimer > 0) {
    ant.vy = JUMP_SPEED;
    ant.jumpBufferTimer = 0;
    ant.coyoteTimer = 0;
  }

  // Gravity. Using the exact formula for constant acceleration (not just
  // y += vy * dt) keeps the jump height the same at any tick rate: about
  // 1.03 units, as in Unity. At 20 Hz the simple version loses ~0.1, and then
  // the lowest platform (0.95 above the floor) can't be reached.
  const previousY = ant.y;
  ant.y += ant.vy * dt - 0.5 * GRAVITY * dt * dt;
  ant.vy -= GRAVITY * dt;

  // Landing. Platforms are one-way, so only check while falling. A surface
  // counts if the feet crossed it during this step and are over it. An ant
  // standing still "lands" again every step, so walking off an edge needs no
  // special case: there's just nothing to land on.
  ant.grounded = false;
  if (ant.vy > 0) return;
  const landing = findLanding(ant.x, previousY, ant.y);
  if (landing !== null) {
    ant.y = landing;
    ant.vy = 0;
    ant.grounded = true;
  }
}

/** The highest surface the feet passed through going from `fromY` down to `toY`, or null. */
function findLanding(x: number, fromY: number, toY: number): number | null {
  let best: number | null = null;
  const surfaces = [{ x: 0, top: FLOOR_Y, width: Infinity }, ...PLATFORMS];
  for (const surface of surfaces) {
    const overIt = Math.abs(x - surface.x) <= surface.width / 2 + FEET_HALF_WIDTH;
    const crossed = fromY >= surface.top && toY <= surface.top;
    if (overIt && crossed && (best === null || surface.top > best)) best = surface.top;
  }
  return best;
}

/** The flower the ant is touching, if any (circle vs body box). */
export function touchingFlower(ant: AntState): Flower | null {
  for (const flower of FLOWERS) {
    // Closest point of the body box to the flower's centre.
    const closestX = Math.min(ant.x + BODY_HALF_WIDTH, Math.max(ant.x - BODY_HALF_WIDTH, flower.x));
    const closestY = Math.min(ant.y + BODY_HEIGHT, Math.max(ant.y, flower.y));
    const dx = flower.x - closestX;
    const dy = flower.y - closestY;
    if (dx * dx + dy * dy <= flower.radius * flower.radius) return flower;
  }
  return null;
}

/** Pour: at a flower, empties the leaf. Mutates `ant`. */
export function pour(ant: AntState): void {
  if (touchingFlower(ant) === null) return;
  if (ant.drops > 0) ant.poured++;
  ant.drops = 0;
}

/**
 * Air: underwater (head below the surface) loses 1 per second; above water
 * refills 1 per 0.8 s. At 0 the ant drowns. Mutates `ant`.
 * Mirrors the original's OxygenHUD, which shares one timer between both.
 */
export function breathe(ant: AntState, surface: number | null, dt: number): void {
  const underwater = surface !== null && ant.y + HEAD_HEIGHT < surface;

  if (underwater) {
    ant.airTimer += dt;
    if (ant.airTimer >= AIR_LOSS_INTERVAL - 1e-9) {
      ant.airTimer = 0;
      ant.air--;
      if (ant.air <= 0) {
        ant.air = 0;
        ant.alive = false;
      }
    }
  } else if (ant.air < MAX_AIR) {
    ant.airTimer += dt;
    if (ant.airTimer >= AIR_REFILL_INTERVAL - 1e-9) {
      ant.airTimer = 0;
      ant.air++;
    }
  } else {
    ant.airTimer = 0;
  }
}

/** A drowned ant floats with its head at the surface. Mutates `ant`. */
export function float(ant: AntState, surface: number | null): void {
  ant.vy = 0;
  ant.grounded = false;
  if (surface !== null) ant.y = surface - HEAD_HEIGHT;
}
