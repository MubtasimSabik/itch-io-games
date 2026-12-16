import { describe, expect, it } from 'vitest';
import { addMissedDrop, createWater, waterSurface } from './water';
import type { WaterState } from './types';

function missDrops(count: number, water: WaterState = createWater()): WaterState {
  let result = water;
  for (let i = 0; i < count; i++) result = addMissedDrop(result);
  return result;
}

describe('addMissedDrop', () => {
  it('makes a small puddle every 3 drops', () => {
    expect(missDrops(2).smallPuddles).toBe(0);
    expect(missDrops(3).smallPuddles).toBe(1);
    expect(missDrops(12).smallPuddles).toBe(4);
  });

  it('joins 5 small puddles into a long puddle after 15 drops', () => {
    expect(missDrops(14).longPuddle).toBe(false);
    expect(missDrops(15).longPuddle).toBe(true);
  });

  it('adds a water layer every 8 drops after the long puddle', () => {
    expect(missDrops(15 + 7).layers).toBe(0);
    expect(missDrops(15 + 8).layers).toBe(1);
    expect(missDrops(15 + 8 * 5).layers).toBe(5);
  });

  it("doesn't change the water it was given", () => {
    const water = createWater();
    addMissedDrop(water);
    expect(water).toEqual(createWater());
  });
});

describe('waterSurface', () => {
  it('is null while there are only puddles', () => {
    expect(waterSurface(missDrops(22))).toBeNull();
  });

  it('starts at -4.50 and rises 0.42 per layer', () => {
    expect(waterSurface(missDrops(23))).toBeCloseTo(-4.5);
    expect(waterSurface(missDrops(23 + 8))).toBeCloseTo(-4.08);
    expect(waterSurface({ ...createWater(), longPuddle: true, layers: 17 })).toBeCloseTo(2.22);
  });
});
