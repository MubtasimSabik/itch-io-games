/**
 * The anthill, in world units with y pointing up (as in Unity). Positions are
 * from the original's Main scene in Build 2.5; see docs/GAME_DESIGN.md.
 *
 * The visible area is x -2.8125..2.8125, y -5..5 (the Unity camera), which
 * maps to the 720x1280 design canvas at 128 px per unit.
 */

export interface Platform {
  /** Centre x. */
  x: number;
  /** Top surface y: what the ant stands on. */
  top: number;
  width: number;
}

export interface Flower {
  x: number;
  y: number;
  radius: number;
}

export const VIEW_LEFT = -2.8125;
export const VIEW_RIGHT = 2.8125;
export const VIEW_TOP = 5;
export const VIEW_BOTTOM = -5;

/** Inner faces of the side walls. */
export const WALL_LEFT = -2.885;
export const WALL_RIGHT = 2.885;

/** Top of the floor. */
export const FLOOR_Y = -4.7;

/** One-way platforms: the ant jumps up through them and lands on top. Bottom to top. */
export const PLATFORMS: readonly Platform[] = [
  { x: 1.91, top: -3.75, width: 1.48 },
  { x: 0.0, top: -3.45, width: 0.91 },
  { x: -1.5, top: -2.77, width: 1.48 },
  { x: 1.22, top: -2.07, width: 1.48 },
  { x: -0.84, top: -1.34, width: 0.91 },
  { x: 0.65, top: -0.55, width: 0.91 },
  { x: -1.44, top: 0.11, width: 2.44 },
  { x: 1.6, top: 0.41, width: 1.48 },
];

/**
 * Pour zones. Standing in one, Pour empties the leaf. The two on the right
 * sit under mirrored parents in the original (rotated 180 degrees around y),
 * which mirrors their offsets too.
 */
export const FLOWERS: readonly Flower[] = [
  { x: -2.05, y: -4.083, radius: 0.58 },
  { x: 2.177, y: -1.662, radius: 0.46 },
  { x: -2.227, y: 0.561, radius: 0.46 },
  { x: 2.139, y: 0.856, radius: 0.432 },
];

/** Where each player's ant starts (feet position), indexed by slot - 1. */
export const SPAWNS: readonly { x: number; y: number }[] = [
  { x: -1.35, y: FLOOR_Y },
  { x: 1.22, y: -2.07 },
];
