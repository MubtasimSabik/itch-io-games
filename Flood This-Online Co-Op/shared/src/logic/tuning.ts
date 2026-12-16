/**
 * Every gameplay number, in one place. Values come from the Unity original
 * (scripts, scene and prefabs, checked against Build 2.5); see
 * docs/GAME_DESIGN.md. Units: world units (1 unit = 128 design px), seconds.
 */

// --- Ant movement (PlayerInputHandler on the ant prefabs) ---
export const WALK_SPEED = 3;
export const JUMP_SPEED = 4.5;
export const GRAVITY = 9.81;
/** A jump still works this long after walking off an edge. */
export const COYOTE_TIME = 0.1;
/** A jump pressed this long before landing still happens on landing. */
export const JUMP_BUFFER = 0.12;

// --- Ant body (ant prefab colliders) ---
/** Half the width of the ant's feet: how far past a platform edge it can still stand. */
export const FEET_HALF_WIDTH = 0.125;
/** The ant's body box, for touching flowers. Feet are at the bottom. */
export const BODY_HALF_WIDTH = 0.25;
export const BODY_HEIGHT = 0.85;
/** Height of the head above the feet: underwater when the surface is above this. */
export const HEAD_HEIGHT = 0.55;

// --- Leaf (leaf prefabs and DropCollector) ---
/**
 * Leaf centre, relative to the feet. x is towards the way the ant faces.
 * From the ant prefab's HoldPoint plus the leaf's offset in the hand.
 */
export const LEAF_OFFSET_X = 0.145;
export const LEAF_HEIGHT = 0.848;
export const LEAF_HALF_WIDTH = 0.31;
export const LEAF_CAPACITY = 8;

// --- Rain (RainController in the Main scene) ---
export const DROP_SPAWN_Y = 3.5;
export const DROP_MIN_X = -2.7;
export const DROP_MAX_X = 2.7;
/** Drops fall at a constant speed, not with gravity. */
export const DROP_SPEED = 3;
export const DROP_RADIUS = 0.06;

// --- Flood (PuddleSpawner in the Main scene) ---
export const DROPS_PER_SMALL_PUDDLE = 3;
export const SMALL_PUDDLES_FOR_LONG = 5;
export const DROPS_PER_LAYER = 8;
/** Surface height of the first water layer. */
export const FIRST_LAYER_Y = -4.5;
export const LAYER_HEIGHT = 0.42;
/** Once the surface reaches this, the rain stops for good. */
export const FLOOD_TOP_Y = 1.88;

// --- Air (OxygenHUD on the ant prefabs) ---
export const MAX_AIR = 7;
/** Underwater, one unit of air is lost every this many seconds. */
export const AIR_LOSS_INTERVAL = 1;
/** Above water, one unit of air comes back every this many seconds. */
export const AIR_REFILL_INTERVAL = 0.8;

// --- Weather (WeatherManager) ---
export interface WeatherPhase {
  type: 'calm' | 'rain';
  /** Seconds. The last phase never ends. */
  duration: number;
  /** Seconds between drops (rain phases only). */
  dropInterval: number;
}

/** Seconds from the clouds turning grey to the first drop of a rain phase. */
export const RAIN_DELAY = 8;

export const WEATHER_PHASES: readonly WeatherPhase[] = [
  { type: 'calm', duration: 7, dropInterval: 0 },
  { type: 'rain', duration: 60, dropInterval: 1.3 },
  { type: 'calm', duration: 10, dropInterval: 0 },
  { type: 'rain', duration: 78, dropInterval: 1.2 },
  { type: 'calm', duration: 15, dropInterval: 0 },
  { type: 'rain', duration: 120, dropInterval: 1.0 },
  { type: 'calm', duration: 15, dropInterval: 0 },
  { type: 'rain', duration: 150, dropInterval: 0.8 },
  { type: 'calm', duration: 15, dropInterval: 0 },
  { type: 'rain', duration: 150, dropInterval: 0.75 },
  { type: 'calm', duration: 15, dropInterval: 0 },
  // In the original the phase list ends here with the rain still on, so the
  // last phase effectively lasts forever.
  { type: 'rain', duration: Infinity, dropInterval: 0.7 },
];
