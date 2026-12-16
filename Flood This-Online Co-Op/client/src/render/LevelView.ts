import { Container } from 'pixi.js';
import { artSprite } from './art/art';
import { LEVEL_SPRITES } from './art/manifest.generated';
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
  for (const placed of LEVEL_SPRITES) {
    const sprite = artSprite(placed.frame);
    sprite.position.set(toScreenX(placed.x), toScreenY(placed.y));
    // Unity: y up, counter-clockwise degrees. Screen: y down, so the angle flips.
    // Mirrored sprites (flipped, or turned 180 degrees around y in Unity) get a
    // negative x scale, applied before the rotation, as in Unity.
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
