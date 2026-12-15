import {
  DROPS_PER_LAYER,
  DROPS_PER_SMALL_PUDDLE,
  FIRST_LAYER_Y,
  LAYER_HEIGHT,
  SMALL_PUDDLES_FOR_LONG,
} from './tuning';
import type { WaterState } from './types';

export function createWater(): WaterState {
  return {
    dropsTowardsPuddle: 0,
    smallPuddles: 0,
    longPuddle: false,
    dropsTowardsLayer: 0,
    layers: 0,
  };
}

/**
 * One drop reached the floor or the water. The flood builds in stages:
 *   every 3 drops -> a small puddle
 *   5 small puddles -> they join into one long puddle
 *   then every 8 drops -> one more water layer
 * Returns a new WaterState; the input isn't changed.
 */
export function addMissedDrop(water: WaterState): WaterState {
  const next = { ...water };

  if (!next.longPuddle) {
    next.dropsTowardsPuddle++;
    if (next.dropsTowardsPuddle >= DROPS_PER_SMALL_PUDDLE) {
      next.dropsTowardsPuddle = 0;
      next.smallPuddles++;
      if (next.smallPuddles >= SMALL_PUDDLES_FOR_LONG) {
        next.longPuddle = true;
      }
    }
    return next;
  }

  next.dropsTowardsLayer++;
  if (next.dropsTowardsLayer >= DROPS_PER_LAYER) {
    next.dropsTowardsLayer = 0;
    next.layers++;
  }
  return next;
}

/**
 * Height of the water surface, or null while there are only puddles (too
 * shallow to drown in).
 */
export function waterSurface(water: WaterState): number | null {
  if (water.layers === 0) return null;
  return FIRST_LAYER_Y + (water.layers - 1) * LAYER_HEIGHT;
}
