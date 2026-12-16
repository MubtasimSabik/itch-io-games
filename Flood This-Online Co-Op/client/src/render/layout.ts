/**
 * The game is designed at one fixed portrait resolution. On any screen it's
 * scaled to fit and centred, with bars on the sides or top/bottom
 * ("letterboxing"), so every phone sees the same layout.
 */
export const DESIGN_WIDTH = 720;
export const DESIGN_HEIGHT = 1280;

export interface Letterbox {
  /** CSS pixels per design pixel. */
  scale: number;
  /** Top-left corner of the game area, in CSS pixels. */
  x: number;
  y: number;
  /** Size of the game area, in CSS pixels. */
  width: number;
  height: number;
}

export function computeLetterbox(screenWidth: number, screenHeight: number): Letterbox {
  const scale = Math.min(screenWidth / DESIGN_WIDTH, screenHeight / DESIGN_HEIGHT);
  const width = DESIGN_WIDTH * scale;
  const height = DESIGN_HEIGHT * scale;
  return {
    scale,
    x: (screenWidth - width) / 2,
    y: (screenHeight - height) / 2,
    width,
    height,
  };
}
