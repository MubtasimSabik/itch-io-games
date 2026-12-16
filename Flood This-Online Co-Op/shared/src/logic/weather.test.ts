import { describe, expect, it } from 'vitest';
import { WEATHER_PHASES } from './tuning';
import type { WeatherState } from './types';
import { createWeather, isRaining, stepWeather } from './weather';

const DT = 0.05;

/** Runs the weather for `seconds` and records when drops were spawned. */
function run(seconds: number, start: WeatherState = createWeather()) {
  let weather = start;
  const dropTimes: number[] = [];
  const steps = Math.round(seconds / DT);
  for (let i = 1; i <= steps; i++) {
    const result = stepWeather(weather, DT);
    weather = result.weather;
    if (result.dropsToSpawn > 0) dropTimes.push(Number((i * DT).toFixed(2)));
  }
  return { weather, dropTimes };
}

describe('stepWeather', () => {
  it('starts calm, with no drops', () => {
    const { weather, dropTimes } = run(6.9);
    expect(isRaining(weather)).toBe(false);
    expect(dropTimes).toEqual([]);
  });

  it('turns to rain after 7 s, with the first drop 8 s later plus one interval', () => {
    const { weather, dropTimes } = run(20);
    expect(isRaining(weather)).toBe(true);
    // Rain starts at 7, drops start at 7 + 8 = 15, first one after 1.3 s more.
    expect(dropTimes[0]).toBeCloseTo(16.3, 1);
    expect(dropTimes[1]).toBeCloseTo(17.6, 1);
  });

  it('spawns no drops during a calm phase', () => {
    // Phase 3 (calm) runs from 67 s to 77 s.
    const { dropTimes } = run(77);
    expect(dropTimes.filter((t) => t > 67.1 && t < 77)).toEqual([]);
  });

  it('never leaves the last phase, so it rains forever', () => {
    const last = WEATHER_PHASES.length - 1;
    const { weather } = run(100, { ...createWeather(), phaseIndex: last });
    expect(weather.phaseIndex).toBe(last);
    expect(isRaining(weather)).toBe(true);
  });

  it('stops for good once the flood reaches the top', () => {
    const { weather, dropTimes } = run(30, { ...createWeather(), phaseIndex: 1, stopped: true });
    expect(isRaining(weather)).toBe(false);
    expect(dropTimes).toEqual([]);
  });
});
