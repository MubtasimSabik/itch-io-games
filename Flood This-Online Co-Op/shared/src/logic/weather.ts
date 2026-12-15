import { RAIN_DELAY, WEATHER_PHASES, type WeatherPhase } from './tuning';
import type { WeatherState } from './types';

export function createWeather(): WeatherState {
  return { phaseIndex: 0, phaseTime: 0, dropTimer: 0, stopped: false };
}

export function currentPhase(weather: WeatherState): WeatherPhase {
  // phaseIndex never goes past the last phase, so this always exists.
  const phase = WEATHER_PHASES[weather.phaseIndex];
  if (!phase) throw new Error(`No weather phase ${weather.phaseIndex}`);
  return phase;
}

/** Is it a rain phase? (The clouds are grey and the clock runs, even before the first drop.) */
export function isRaining(weather: WeatherState): boolean {
  return !weather.stopped && currentPhase(weather).type === 'rain';
}

/**
 * Advances the weather by dt seconds. Returns the new weather and how many
 * drops to spawn this step (0 or 1 at the tick rates we use).
 */
export function stepWeather(
  weather: WeatherState,
  dt: number,
): { weather: WeatherState; dropsToSpawn: number } {
  const next = { ...weather };
  if (next.stopped) return { weather: next, dropsToSpawn: 0 };

  // The small epsilons below are for floating point: 26 steps of 0.05 s add
  // up to 1.2999999, which would make a 1.3 s wait a whole extra tick.
  next.phaseTime += dt;
  const finished = currentPhase(next);
  if (
    next.phaseTime >= finished.duration - 1e-9 &&
    next.phaseIndex < WEATHER_PHASES.length - 1
  ) {
    // Carry the leftover time into the next phase, so no time is lost.
    next.phaseTime -= finished.duration;
    next.phaseIndex++;
    next.dropTimer = 0;
  }

  const phase = currentPhase(next);
  // Only the part of this step after the rain delay counts towards a drop.
  const rainTime = Math.min(dt, next.phaseTime - RAIN_DELAY);
  if (phase.type !== 'rain' || rainTime < -1e-9) {
    return { weather: next, dropsToSpawn: 0 };
  }

  next.dropTimer += Math.max(0, rainTime);
  if (next.dropTimer >= phase.dropInterval - 1e-9) {
    // Reset to 0 rather than subtracting, like the original RainController.
    next.dropTimer = 0;
    return { weather: next, dropsToSpawn: 1 };
  }
  return { weather: next, dropsToSpawn: 0 };
}
