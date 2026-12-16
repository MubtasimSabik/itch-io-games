import { Assets, Sprite, type Spritesheet, type Texture } from 'pixi.js';
import { PX_PER_UNIT } from '../coords';
import { FRAME_PPU } from './manifest.generated';

/**
 * The original game's art, packed into one atlas by tools/export-art.
 * Each frame keeps the anchor (pivot) it had in Unity, and its own pixels
 * per world unit, since the originals were imported at different scales.
 */
let sheet: Spritesheet | null = null;

/** Paths are relative to the page, so the build works from itch.io's sub-folder. */
const BASE = import.meta.env.BASE_URL;

export async function loadArt(): Promise<void> {
  sheet = await Assets.load<Spritesheet>(`${BASE}art/atlas.json`);
}

export function texture(frame: string): Texture {
  const found = sheet?.textures[frame];
  if (!found) throw new Error(`No art frame "${frame}" (was loadArt() called?)`);
  return found;
}

/** Design pixels per texture pixel for a frame, so it's drawn at its size in world units. */
export function frameScale(frame: string): number {
  const ppu = FRAME_PPU[frame];
  if (ppu === undefined) throw new Error(`No pixels-per-unit for frame "${frame}"`);
  return PX_PER_UNIT / ppu;
}

/** A sprite of `frame`, scaled to its world size. `scale` multiplies that, like a Unity transform scale. */
export function artSprite(frame: string, scale = 1): Sprite {
  const sprite = new Sprite(texture(frame));
  sprite.scale.set(frameScale(frame) * scale);
  return sprite;
}

/** Changes a sprite's frame, keeping it at the right size (frames can differ in scale). */
export function setFrame(sprite: Sprite, frame: string, scale = 1): void {
  sprite.texture = texture(frame);
  const size = frameScale(frame) * scale;
  sprite.scale.set(Math.sign(sprite.scale.x || 1) * size, size);
}
