/**
 * A tiny seeded random number generator (mulberry32).
 *
 * Game logic must be pure, so it can't call Math.random(). Instead the seed is
 * part of the game state: each call returns a number and the next seed. The
 * same seed always gives the same rain, which makes tests deterministic.
 */
export function nextRandom(seed: number): { value: number; seed: number } {
  const nextSeed = (seed + 0x6d2b79f5) | 0;
  let r = Math.imul(nextSeed ^ (nextSeed >>> 15), 1 | nextSeed);
  r = (r + Math.imul(r ^ (r >>> 7), 61 | r)) ^ r;
  const value = ((r ^ (r >>> 14)) >>> 0) / 4294967296; // 0 <= value < 1
  return { value, seed: nextSeed };
}
