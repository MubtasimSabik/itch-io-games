/**
 * Colours. The game art is the original's sprites; these are for the bits
 * drawn in code (text, flashes) and the HTML screens.
 */
export const COLORS = {
  /** Behind everything, outside the walls. */
  soil: 0x2b1a0e,
  text: 0xfff4e0,
  textShadow: 0x2b1a0e,
} as const;

/** Each ant's colour, by ant number (1 brown, 2 red, 3 orange, 4 grey). Used for its player's text and flashes. */
export const ANT_COLORS: Record<number, number> = {
  1: 0xa0612e,
  2: 0xd2382f,
  3: 0xf0892b,
  4: 0xa9b3bb,
};

export function antColor(ant: number): number {
  return ANT_COLORS[ant] ?? 0xffffff;
}

export function cssColor(color: number): string {
  return `#${color.toString(16).padStart(6, '0')}`;
}

/** The original's pixel font, loaded in main.ts. */
export const PIXEL_FONT = 'PixelGame, system-ui, sans-serif';
