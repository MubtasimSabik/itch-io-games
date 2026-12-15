import { VIEW_BOTTOM, VIEW_LEFT, VIEW_RIGHT, VIEW_TOP } from '@flood/shared';
import { DESIGN_HEIGHT, DESIGN_WIDTH } from './layout';

/**
 * World units (y up, from the Unity original) -> design pixels (y down).
 *
 * The bottom of the screen is kept for the touch controls, so thumbs never
 * cover the anthill. The play area fills the rest and is centred left-right.
 */
export const CONTROLS_HEIGHT = 220;

const PLAY_AREA_HEIGHT = DESIGN_HEIGHT - CONTROLS_HEIGHT;
/** Design pixels per world unit (106 at the current sizes). */
export const PX_PER_UNIT = PLAY_AREA_HEIGHT / (VIEW_TOP - VIEW_BOTTOM);
export const PLAY_AREA_WIDTH = (VIEW_RIGHT - VIEW_LEFT) * PX_PER_UNIT;
export const PLAY_AREA_LEFT = (DESIGN_WIDTH - PLAY_AREA_WIDTH) / 2;

export function toScreenX(worldX: number): number {
  return PLAY_AREA_LEFT + (worldX - VIEW_LEFT) * PX_PER_UNIT;
}

export function toScreenY(worldY: number): number {
  return (VIEW_TOP - worldY) * PX_PER_UNIT;
}

/** A length in world units, in design pixels. */
export function toPixels(worldLength: number): number {
  return worldLength * PX_PER_UNIT;
}
