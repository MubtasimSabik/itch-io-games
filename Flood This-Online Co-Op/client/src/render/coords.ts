import { VIEW_BOTTOM, VIEW_TOP } from '@flood/shared';
import { DESIGN_HEIGHT, DESIGN_WIDTH } from './layout';

/**
 * World units (y up, from the Unity original) -> design pixels (y down).
 *
 * The bottom of the screen is kept for the touch controls, so thumbs never
 * cover the anthill. The play area fills the rest: the full height of the
 * original's camera (y -5..5), and as much width as the screen allows,
 * centred on x = 0. That's x -3.4..3.4, which shows the side walls fully,
 * like the original did.
 */
export const CONTROLS_HEIGHT = 220;

const PLAY_AREA_HEIGHT = DESIGN_HEIGHT - CONTROLS_HEIGHT;
/** Design pixels per world unit (106 at the current sizes). */
export const PX_PER_UNIT = PLAY_AREA_HEIGHT / (VIEW_TOP - VIEW_BOTTOM);
/** Half the visible width, in world units. */
export const VIEW_HALF_WIDTH = DESIGN_WIDTH / 2 / PX_PER_UNIT;

export function toScreenX(worldX: number): number {
  return DESIGN_WIDTH / 2 + worldX * PX_PER_UNIT;
}

export function toScreenY(worldY: number): number {
  return (VIEW_TOP - worldY) * PX_PER_UNIT;
}

/** A length in world units, in design pixels. */
export function toPixels(worldLength: number): number {
  return worldLength * PX_PER_UNIT;
}
