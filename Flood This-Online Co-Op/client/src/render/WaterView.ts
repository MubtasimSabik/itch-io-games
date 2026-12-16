import { Container, type Sprite } from 'pixi.js';
import { FIRST_LAYER_Y, LAYER_HEIGHT } from '@flood/shared';
import { artSprite, setFrame } from './art/art';
import { ANIMATIONS } from './art/manifest.generated';
import { toScreenX, toScreenY } from './coords';

// From the original's PuddleSpawner set-up in the Main scene.
const SMALL_PUDDLE_Y = -4.65;
/** Small puddles appear at these spawn points. (The original picked them in random order.) */
const SMALL_PUDDLE_XS = [-1.3, 1.13, -0.08, 2.15, -2.29];
/** The long puddle: two "puddle_full" pieces around the long puddle spawn point. */
const LONG_PUDDLE_PIECES = [
  { x: 0.675, y: -4.64 },
  { x: -0.76, y: -4.64 },
];
/** Water layers are centred on x 0.02 (the wave puddle spawn point). */
const LAYER_X = 0.02;
/** Deep water and the long puddle are almost clear, so what's behind (and in) them stays visible. */
const DEEP_WATER_ALPHA = 0.3;

/**
 * The flood, drawn the way the original builds it:
 *   small puddles -> one long puddle -> water layers.
 * Each layer is a 0.42-tall water strip; the top one has animated waves.
 */
export class WaterView extends Container {
  private key = '';
  private waves: Sprite | null = null;

  update(
    state: { smallPuddles: number; longPuddle: boolean; waterLayers: number },
    timeMs: number,
  ): void {
    const key = `${state.smallPuddles}/${state.longPuddle}/${state.waterLayers}`;
    if (key !== this.key) {
      this.key = key;
      this.rebuild(state);
    }

    if (this.waves) {
      const waves = ANIMATIONS.waves;
      if (waves) {
        const frame = waves.frames[Math.floor((timeMs / 1000) * waves.fps) % waves.frames.length];
        if (frame) setFrame(this.waves, frame);
      }
    }
  }

  private rebuild(state: { smallPuddles: number; longPuddle: boolean; waterLayers: number }): void {
    for (const child of this.removeChildren()) child.destroy();
    this.waves = null;

    if (state.waterLayers > 0) {
      // Calm strips for every layer below the top, the animated one on top.
      for (let i = 0; i < state.waterLayers; i++) {
        const top = i === state.waterLayers - 1;
        const strip = artSprite(top ? 'puddle_wave2' : 'puddle_wave1');
        strip.alpha = DEEP_WATER_ALPHA;
        strip.position.set(toScreenX(LAYER_X), toScreenY(FIRST_LAYER_Y + i * LAYER_HEIGHT));
        this.addChild(strip);
        if (top) this.waves = strip;
      }
    } else if (state.longPuddle) {
      for (const piece of LONG_PUDDLE_PIECES) {
        this.place('puddle_full', piece.x, piece.y).alpha = DEEP_WATER_ALPHA;
      }
    } else {
      for (const x of SMALL_PUDDLE_XS.slice(0, state.smallPuddles)) {
        this.place('puddle_small', x, SMALL_PUDDLE_Y);
      }
    }
  }

  private place(frame: string, x: number, y: number): Sprite {
    const sprite = artSprite(frame);
    sprite.position.set(toScreenX(x), toScreenY(y));
    this.addChild(sprite);
    return sprite;
  }
}
