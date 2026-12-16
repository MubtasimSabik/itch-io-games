import { Container, type Sprite } from 'pixi.js';
import { artSprite, setFrame } from './art/art';
import { VIEW_HALF_WIDTH, toScreenX, toScreenY } from './coords';

// From the original's CloudController and cloud prefabs.
const SPAWN_X = -4.06;
const HEIGHTS = [3.4, 3.6, 3.8, 4];
const SPEED = 0.5; // units per second, to the right
const MIN_GAP_S = 3;
const MAX_GAP_S = 4;
const KINDS = 4;

interface Cloud {
  sprite: Sprite;
  x: number;
  index: number;
}

/**
 * Clouds drift across the sky: white when it's calm, grey when it rains,
 * like the original. Purely decoration, so it runs on each phone on its own
 * (Math.random is fine here; it's not part of the game rules).
 */
export class Clouds extends Container {
  private readonly clouds: Cloud[] = [];
  private untilNext = 0;
  private lastHeight = -1;
  private lastIndex = -1;
  private raining = false;

  constructor() {
    super();
    // Start with a sky already part-filled, not empty.
    for (let x = SPAWN_X + 1.5; x < VIEW_HALF_WIDTH; x += 2.3) this.spawn(x);
  }

  update(deltaSeconds: number, raining: boolean): void {
    if (raining !== this.raining) {
      this.raining = raining;
      for (const cloud of this.clouds) setFrame(cloud.sprite, this.frame(cloud.index));
    }

    this.untilNext -= deltaSeconds;
    if (this.untilNext <= 0) {
      this.spawn(SPAWN_X);
      this.untilNext = MIN_GAP_S + Math.random() * (MAX_GAP_S - MIN_GAP_S);
    }

    for (let i = this.clouds.length - 1; i >= 0; i--) {
      const cloud = this.clouds[i];
      if (!cloud) continue;
      cloud.x += SPEED * deltaSeconds;
      cloud.sprite.x = toScreenX(cloud.x);
      if (cloud.x > VIEW_HALF_WIDTH + 2.5) {
        cloud.sprite.destroy();
        this.clouds.splice(i, 1);
      }
    }
  }

  private spawn(x: number): void {
    // Like the original: never the same height or cloud twice in a row.
    const height = pickOther(HEIGHTS.length, this.lastHeight);
    const index = pickOther(KINDS, this.lastIndex);
    this.lastHeight = height;
    this.lastIndex = index;

    const sprite = artSprite(this.frame(index));
    sprite.position.set(toScreenX(x), toScreenY(HEIGHTS[height] ?? 3.6));
    this.addChild(sprite);
    this.clouds.push({ sprite, x, index });
  }

  private frame(index: number): string {
    return `cloud_${this.raining ? 'grey' : 'white'}${index + 1}`;
  }
}

function pickOther(count: number, last: number): number {
  let pick = Math.floor(Math.random() * count);
  if (pick === last) pick = (pick + 1) % count;
  return pick;
}
