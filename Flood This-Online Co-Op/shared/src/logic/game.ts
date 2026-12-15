import { breathe, createAnt, float, leafPosition, moveAnt, pour } from './ant';
import { FLOOR_Y, SPAWNS } from './level';
import { nextRandom } from './random';
import {
  DROP_MAX_X,
  DROP_MIN_X,
  DROP_RADIUS,
  DROP_SPAWN_Y,
  DROP_SPEED,
  FLOOD_TOP_Y,
  LEAF_CAPACITY,
  LEAF_HALF_WIDTH,
} from './tuning';
import { type AntInput, type AntState, type DropState, type GameState } from './types';
import { addMissedDrop, createWater, waterSurface } from './water';
import { createWeather, isRaining, stepWeather } from './weather';

/** A new round: both ants at their spawn points, calm weather, no water. */
export function createGame(seed: number): GameState {
  return {
    ants: SPAWNS.map((spawn) => createAnt(spawn.x, spawn.y)),
    drops: [],
    nextDropId: 1,
    water: createWater(),
    weather: createWeather(),
    clock: 0,
    over: false,
    seed,
  };
}

/** A deep copy of the game state. The state is plain data, so copying each part is enough. */
export function cloneGame(state: GameState): GameState {
  return {
    ...state,
    ants: state.ants.map((ant) => ({ ...ant })),
    drops: state.drops.map((drop) => ({ ...drop })),
    water: { ...state.water },
    weather: { ...state.weather },
  };
}

/**
 * Advances the game by one fixed step: the single entry point the server calls.
 *
 * Pure: (state, inputs, dt) -> new state. The input state isn't changed, so
 * tests can compare before and after. Inside, it works on a copy and the
 * helpers mutate that copy, which keeps the step code short and readable.
 *
 * `inputs` is indexed like `state.ants` (slot - 1). Each entry is that ant's
 * movement steps for this tick: usually one input, but none if the player's
 * input is late (the ant waits) or a few if several arrived at once. Each
 * input is one step of `dt`, exactly as the player's own client predicted it.
 */
export function stepGame(
  state: GameState,
  inputs: readonly (readonly AntInput[])[],
  dt: number,
): GameState {
  const next = cloneGame(state);
  if (next.over) return next;

  // 1. Weather: advance the phase, maybe spawn a drop.
  const weatherStep = stepWeather(next.weather, dt);
  next.weather = weatherStep.weather;
  if (isRaining(next.weather)) next.clock += dt;
  for (let i = 0; i < weatherStep.dropsToSpawn; i++) spawnDrop(next);

  // 2. Ants: move, pour, breathe.
  const surface = waterSurface(next.water);
  const leavesBefore = next.ants.map(leafPosition);
  next.ants.forEach((ant, index) => {
    if (!ant.alive) {
      float(ant, surface);
      return;
    }
    for (const input of inputs[index] ?? []) {
      moveAnt(ant, input, dt);
      if (input.pour) pour(ant);
    }
    breathe(ant, surface, dt);
  });

  // 3. Drops: fall, get caught, or land and feed the flood.
  moveDrops(next, leavesBefore, dt);

  // 4. Once the flood reaches the top, the rain stops for good.
  const newSurface = waterSurface(next.water);
  if (newSurface !== null && newSurface >= FLOOD_TOP_Y) {
    next.weather.stopped = true;
    next.drops = [];
  }

  // 5. Game over when every ant has drowned.
  if (next.ants.every((ant) => !ant.alive)) next.over = true;

  return next;
}

function spawnDrop(state: GameState): void {
  const random = nextRandom(state.seed);
  state.seed = random.seed;
  state.drops.push({
    id: state.nextDropId++,
    x: DROP_MIN_X + random.value * (DROP_MAX_X - DROP_MIN_X),
    y: DROP_SPAWN_Y,
  });
}

/**
 * Moves every drop down. Catching uses a swept check: a drop falls 0.15
 * units per step at 20 Hz and a leaf is only 0.07 thick, so checking single
 * positions would let drops slip through. Instead, a drop is caught if the
 * vertical stretch it covered this step overlaps the stretch the leaf covered.
 */
function moveDrops(
  state: GameState,
  leavesBefore: readonly { x: number; y: number }[],
  dt: number,
): void {
  const floor = Math.max(FLOOR_Y, waterSurface(state.water) ?? FLOOR_Y);
  const remaining: DropState[] = [];

  for (const drop of state.drops) {
    const fromY = drop.y;
    drop.y -= DROP_SPEED * dt;

    const catcher = state.ants.find((ant, index) => {
      const before = leavesBefore[index];
      return before !== undefined && canCatch(ant, before, drop, fromY);
    });
    if (catcher) {
      catcher.drops++;
      catcher.caught++;
      continue;
    }

    if (drop.y <= floor) {
      state.water = addMissedDrop(state.water);
      continue;
    }
    remaining.push(drop);
  }
  state.drops = remaining;
}

function canCatch(
  ant: AntState,
  leafBefore: { x: number; y: number },
  drop: DropState,
  dropFromY: number,
): boolean {
  // A full leaf lets drops fall straight through.
  if (!ant.alive || ant.drops >= LEAF_CAPACITY) return false;
  const leaf = leafPosition(ant);
  if (Math.abs(drop.x - leaf.x) > LEAF_HALF_WIDTH + DROP_RADIUS) return false;

  const dropLow = drop.y - DROP_RADIUS;
  const dropHigh = dropFromY + DROP_RADIUS;
  const leafLow = Math.min(leaf.y, leafBefore.y);
  const leafHigh = Math.max(leaf.y, leafBefore.y);
  return dropLow <= leafHigh && dropHigh >= leafLow;
}
