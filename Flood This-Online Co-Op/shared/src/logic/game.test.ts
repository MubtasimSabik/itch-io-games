import { describe, expect, it } from 'vitest';
import { leafPosition } from './ant';
import { cloneGame, createGame, stepGame } from './game';
import { FLOOR_Y } from './level';
import { LEAF_CAPACITY, MAX_AIR } from './tuning';
import { NO_INPUT, type GameState } from './types';
import { waterSurface } from './water';

const DT = 0.05;

function step(state: GameState, times = 1): GameState {
  let result = state;
  for (let i = 0; i < times; i++) result = stepGame(result, [[NO_INPUT], [NO_INPUT]], DT);
  return result;
}

function firstAnt(state: GameState) {
  const ant = state.ants[0];
  if (!ant) throw new Error('no ant');
  return ant;
}

/** A game with one drop placed just above ant 1's leaf. */
function dropAboveLeaf(): GameState {
  const game = createGame(1);
  const leaf = leafPosition(firstAnt(game));
  game.drops.push({ id: 99, x: leaf.x, y: leaf.y + 0.3 });
  return game;
}

describe('stepGame', () => {
  it("doesn't change the state it was given", () => {
    const game = createGame(1);
    const copy = cloneGame(game);
    stepGame(game, [[{ move: 1, jump: true, pour: false }], []], DT);
    expect(game).toEqual(copy);
  });

  it('is deterministic: the same seed gives the same rain', () => {
    const a = step(createGame(42), 400);
    const b = step(createGame(42), 400);
    expect(a.drops).toEqual(b.drops);
    expect(a.drops.length).toBeGreaterThan(0);
  });

  it('catches a drop on the leaf', () => {
    const game = step(dropAboveLeaf(), 5);
    expect(firstAnt(game).drops).toBe(1);
    expect(firstAnt(game).caught).toBe(1);
    expect(game.drops).toEqual([]);
  });

  it('lets drops through a full leaf, and they feed the flood', () => {
    const start = dropAboveLeaf();
    firstAnt(start).drops = LEAF_CAPACITY;
    const game = step(start, 60);
    expect(firstAnt(game).drops).toBe(LEAF_CAPACITY);
    expect(game.water.dropsTowardsPuddle).toBe(1);
  });

  it('counts a missed drop when it reaches the floor', () => {
    const start = createGame(1);
    start.drops.push({ id: 1, x: 0.4, y: FLOOR_Y + 0.1 });
    const game = step(start);
    expect(game.drops).toEqual([]);
    expect(game.water.dropsTowardsPuddle).toBe(1);
  });

  it('only runs the clock while it rains', () => {
    const calm = step(createGame(1), 20 * 6); // first 7 s are calm
    expect(calm.clock).toBe(0);
    const rainy = step(calm, 20 * 4); // rain from 7 s
    expect(rainy.clock).toBeGreaterThan(2.9);
    expect(rainy.clock).toBeLessThan(3.1);
  });

  it('drowns ants under deep water and ends the game when both are gone', () => {
    const start = createGame(1);
    start.water = { ...start.water, longPuddle: true, layers: 10 }; // surface ~-0.72
    let game = step(start, 20 * 6);
    expect(game.over).toBe(false);
    game = step(game, 20 * 2);
    expect(game.ants.every((ant) => !ant.alive)).toBe(true);
    expect(game.over).toBe(true);
    // Drowned ants float with their heads at the surface.
    expect(firstAnt(game).y).toBeLessThan(waterSurface(game.water) ?? 0);
  });

  it('keeps the other ant playing when one drowns', () => {
    const start = createGame(1);
    // Surface -3.24: over the head of ant 1 on the floor, below ant 2 on its platform.
    start.water = { ...start.water, longPuddle: true, layers: 4 };
    const game = step(start, 20 * 8);
    expect(firstAnt(game).alive).toBe(false);
    expect(game.ants[1]?.alive).toBe(true);
    expect(game.ants[1]?.air).toBe(MAX_AIR);
    expect(game.over).toBe(false);
  });

  it('ends a round where nobody plays in about 3 minutes', () => {
    // The lose condition is reachable without any special setup: if nobody
    // catches anything, the water rises until both ants drown.
    let game = createGame(7);
    let seconds = 0;
    while (!game.over && seconds < 600) {
      game = step(game);
      seconds += DT;
    }
    expect(game.over).toBe(true);
    expect(seconds).toBeGreaterThan(120);
    expect(seconds).toBeLessThan(300);
  });

  it('applies each input as one movement step, and waits when there are none', () => {
    const game = createGame(1);
    const right = { ...NO_INPUT, move: 1 as const };
    const x0 = firstAnt(game).x;
    const two = stepGame(game, [[right, right], []], DT);
    expect(firstAnt(two).x).toBeCloseTo(x0 + 2 * 3 * DT);
    const none = stepGame(two, [[], []], DT);
    expect(firstAnt(none).x).toBe(firstAnt(two).x);
  });

  it('freezes everything once the game is over', () => {
    const start = createGame(1);
    start.over = true;
    start.clock = 12;
    expect(step(start, 10)).toEqual(start);
  });

  it('stops the rain for good when the flood reaches the top', () => {
    const start = createGame(1);
    start.weather.phaseIndex = 1;
    start.water = { ...start.water, longPuddle: true, layers: 16, dropsTowardsLayer: 7 };
    start.drops.push({ id: 1, x: 0.4, y: -0.1 });
    const game = step(start, 40);
    expect(game.water.layers).toBe(17);
    expect(game.weather.stopped).toBe(true);
    const later = step(game, 200);
    expect(later.drops).toEqual([]);
    expect(later.clock).toBe(game.clock);
  });
});
