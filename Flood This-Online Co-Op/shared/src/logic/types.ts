/**
 * The game state the rules work on. Plain data, no classes and no network
 * code: the server copies it into the Colyseus schema after every tick.
 */

/** What one player is doing this tick. Built by the server from input messages. */
export interface AntInput {
  /** -1 left, 0 still, 1 right. Held, so it stays until the player changes it. */
  move: -1 | 0 | 1;
  /** Jump was pressed since the last tick. */
  jump: boolean;
  /** Pour was pressed since the last tick. */
  pour: boolean;
}

export const NO_INPUT: AntInput = { move: 0, jump: false, pour: false };

export interface AntState {
  /** Feet position. */
  x: number;
  y: number;
  /** Vertical velocity, units/s (up is positive). */
  vy: number;
  /** -1 facing left, 1 facing right. The leaf is held on the facing side. */
  facing: -1 | 1;
  grounded: boolean;
  /** Time left in which a jump still works after leaving the ground. */
  coyoteTimer: number;
  /** Time left in which a pressed jump is still waiting to happen. */
  jumpBufferTimer: number;
  /** Drops on the leaf, 0..LEAF_CAPACITY. */
  drops: number;
  air: number;
  /** Counts up to the next air loss (underwater) or refill (above water). */
  airTimer: number;
  alive: boolean;
  // Stats for the game-over screen.
  caught: number;
  poured: number;
}

export interface DropState {
  id: number;
  x: number;
  y: number;
}

/** How far the flood has got. See water.ts for the stages. */
export interface WaterState {
  /** Missed drops counting towards the next small puddle. */
  dropsTowardsPuddle: number;
  smallPuddles: number;
  longPuddle: boolean;
  /** Missed drops counting towards the next water layer. */
  dropsTowardsLayer: number;
  /** Water layers. 0 until the long puddle has had DROPS_PER_LAYER more drops. */
  layers: number;
}

export interface WeatherState {
  phaseIndex: number;
  /** Seconds since the current phase started. */
  phaseTime: number;
  /** Seconds since the last drop was spawned. */
  dropTimer: number;
  /** True once the flood reached the top: no more rain, ever. */
  stopped: boolean;
}

export interface GameState {
  /** One ant per player, indexed by slot - 1. */
  ants: AntState[];
  drops: DropState[];
  nextDropId: number;
  water: WaterState;
  weather: WeatherState;
  /** Team score: seconds survived while it was raining. */
  clock: number;
  over: boolean;
  /** Seed for the next random number (see random.ts). */
  seed: number;
}
