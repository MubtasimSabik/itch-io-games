import { describe, expect, it } from 'vitest';
import { breathe, createAnt, moveAnt, pour, touchingFlower } from './ant';
import { FLOOR_Y, FLOWERS, PLATFORMS, WALL_RIGHT } from './level';
import { HEAD_HEIGHT, MAX_AIR } from './tuning';
import { NO_INPUT, type AntInput, type AntState } from './types';

const DT = 0.05;
const JUMP: AntInput = { ...NO_INPUT, jump: true };

/** Steps the ant `steps` times; `inputFor` picks the input for each step. */
function simulate(
  ant: AntState,
  steps: number,
  inputFor: (step: number) => AntInput = () => NO_INPUT,
): number {
  let highest = ant.y;
  for (let i = 0; i < steps; i++) {
    moveAnt(ant, inputFor(i), DT);
    highest = Math.max(highest, ant.y);
  }
  return highest;
}

function platform(index: number) {
  const p = PLATFORMS[index];
  if (!p) throw new Error(`No platform ${index}`);
  return p;
}

describe('moveAnt', () => {
  it('walks at 3 units per second', () => {
    const ant = createAnt(0, FLOOR_Y);
    simulate(ant, 10, () => ({ ...NO_INPUT, move: 1 }));
    expect(ant.x).toBeCloseTo(1.5);
    expect(ant.facing).toBe(1);
  });

  it('stops at the wall', () => {
    const ant = createAnt(2, FLOOR_Y);
    simulate(ant, 40, () => ({ ...NO_INPUT, move: 1 }));
    expect(ant.x).toBeLessThan(WALL_RIGHT);
  });

  it('jumps about 1.03 units high at 20 Hz, like the original', () => {
    // Away from any platform, so nothing stops the jump.
    const ant = createAnt(-2.5, FLOOR_Y);
    const highest = simulate(ant, 30, (i) => (i === 0 ? JUMP : NO_INPUT));
    expect(highest - FLOOR_Y).toBeGreaterThan(0.95);
    expect(highest - FLOOR_Y).toBeLessThan(1.1);
    expect(ant.y).toBeCloseTo(FLOOR_Y);
    expect(ant.grounded).toBe(true);
  });

  it('jumps up through a one-way platform and lands on top', () => {
    const target = platform(0); // 0.95 above the floor: the hardest jump in the level
    const ant = createAnt(target.x, FLOOR_Y);
    simulate(ant, 30, (i) => (i === 0 ? JUMP : NO_INPUT));
    expect(ant.y).toBeCloseTo(target.top);
    expect(ant.grounded).toBe(true);
  });

  it('can climb every platform from the one below (or the floor)', () => {
    // Each platform is within jump height of the floor or a lower platform.
    for (let i = 0; i < PLATFORMS.length; i++) {
      const top = platform(i).top;
      const below = [FLOOR_Y, ...PLATFORMS.slice(0, i).map((p) => p.top)];
      const reachable = below.some((y) => top - y > 0 && top - y < 1.0);
      expect(reachable, `platform ${i} at ${top}`).toBe(true);
    }
  });

  it('falls when walking off a platform edge', () => {
    const p = platform(3);
    const ant = createAnt(p.x + p.width / 2, p.top);
    simulate(ant, 40, () => ({ ...NO_INPUT, move: 1 }));
    expect(ant.y).toBeLessThan(p.top);
  });

  it('still jumps just after walking off an edge (coyote time)', () => {
    // In the air, but it left the ground a moment ago: coyote time is still running.
    const ant = createAnt(-2.5, FLOOR_Y + 0.1);
    ant.grounded = false;
    ant.coyoteTimer = 0.1;
    moveAnt(ant, JUMP, DT);
    expect(ant.vy).toBeGreaterThan(0);
  });

  it('remembers a jump pressed just before landing (jump buffer)', () => {
    const ant = createAnt(-2.5, FLOOR_Y + 0.05);
    ant.grounded = false;
    ant.vy = -1;
    moveAnt(ant, JUMP, DT); // in the air: can't jump yet, but it's buffered
    simulate(ant, 2);
    expect(ant.vy).toBeGreaterThan(0);
  });
});

describe('pour', () => {
  it('empties the leaf at a flower and counts the pour', () => {
    const flower = FLOWERS[0];
    if (!flower) throw new Error('no flowers');
    const ant = createAnt(flower.x, FLOOR_Y);
    ant.drops = 5;
    expect(touchingFlower(ant)).toBe(flower);
    pour(ant);
    expect(ant.drops).toBe(0);
    expect(ant.poured).toBe(1);
  });

  it('does nothing away from a flower', () => {
    const ant = createAnt(0.5, FLOOR_Y);
    ant.drops = 5;
    pour(ant);
    expect(ant.drops).toBe(5);
  });

  it('every flower can be reached from the floor or a platform', () => {
    const surfaces = [{ x: 0, top: FLOOR_Y, width: 5.5 }, ...PLATFORMS];
    for (const flower of FLOWERS) {
      const reachable = surfaces.some((s) => {
        for (let x = s.x - s.width / 2; x <= s.x + s.width / 2; x += 0.05) {
          if (touchingFlower(createAnt(x, s.top))) return true;
        }
        return false;
      });
      expect(reachable, `flower at ${flower.x}, ${flower.y}`).toBe(true);
    }
  });
});

describe('breathe', () => {
  const surfaceOverHead = FLOOR_Y + HEAD_HEIGHT + 0.1;

  it('loses 1 air per second underwater and drowns after 7 s', () => {
    const ant = createAnt(0, FLOOR_Y);
    for (let i = 0; i < 20 * 6; i++) breathe(ant, surfaceOverHead, DT);
    expect(ant.air).toBe(1);
    expect(ant.alive).toBe(true);
    for (let i = 0; i < 20; i++) breathe(ant, surfaceOverHead, DT);
    expect(ant.air).toBe(0);
    expect(ant.alive).toBe(false);
  });

  it('refills 1 air per 0.8 s above water', () => {
    const ant = createAnt(0, FLOOR_Y);
    ant.air = 3;
    for (let i = 0; i < 16; i++) breathe(ant, null, DT);
    expect(ant.air).toBe(4);
  });

  it('keeps full air when the water is below the head', () => {
    const ant = createAnt(0, FLOOR_Y);
    for (let i = 0; i < 100; i++) breathe(ant, FLOOR_Y + 0.2, DT);
    expect(ant.air).toBe(MAX_AIR);
  });
});
