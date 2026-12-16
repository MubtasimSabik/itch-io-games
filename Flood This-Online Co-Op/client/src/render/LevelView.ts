import { Container } from 'pixi.js';
import { FLOWERS } from '@flood/shared';
import { artSprite } from './art/art';
import { LEVEL_SPRITES, type PlacedSprite } from './art/manifest.generated';
import { toScreenX, toScreenY } from './coords';

/**
 * The anthill, rebuilt from the sprites placed in the original's Main scene
 * (exported by tools/export-art). Unity's three sorting layers become three
 * containers, so moving things (drops, ants, water) can go in between.
 */
export interface LevelLayers {
  /** Sky, background wall, roof. */
  background: Container;
  /** Platforms. */
  midground: Container;
  /** Side walls, vines, flowers. */
  foreground: Container;
}

export function createLevel(): LevelLayers {
  const layers: LevelLayers = {
    background: new Container(),
    midground: new Container(),
    foreground: new Container(),
  };
  for (const placed of LEVEL_SPRITES.map(portAdjusted)) {
    const sprite = artSprite(placed.frame);
    sprite.position.set(toScreenX(placed.x), toScreenY(placed.y));
    // Unity: y up, counter-clockwise degrees. Screen: y down, so the angle flips.
    sprite.rotation = (-placed.rotation * Math.PI) / 180;
    sprite.scale.x *= placed.scaleX * (placed.flipX ? -1 : 1);
    sprite.scale.y *= placed.scaleY;
    const target =
      placed.layer === 3
        ? layers.foreground
        : placed.layer === 2
          ? layers.midground
          : layers.background;
    target.addChild(sprite); // LEVEL_SPRITES is already sorted back to front
  }
  return layers;
}

/** The flower whose trigger the port moved (see level.ts): its sprite moves with it. */
const MOVED_FLOWER_BUILD_X = 3.58;

function portAdjusted(placed: PlacedSprite): PlacedSprite {
  const moved = FLOWERS[1];
  if (placed.frame !== 'Pump' || Math.abs(placed.x - MOVED_FLOWER_BUILD_X) > 0.01 || !moved) {
    return placed;
  }
  // In the build its trigger was 0.38 right of the sprite (x 3.96); keep that offset.
  return { ...placed, x: moved.x - 0.38 };
}
