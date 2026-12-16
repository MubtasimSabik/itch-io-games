import { FRAME_BOXES, FRAME_PPU, HOLD_POINT, LEAF_HOLDS } from '../render/art/manifest.generated';
import { PIVOT_ABOVE_FEET } from '../render/AntView';
import { el } from './scene';

/** Picture size, in em per world unit (the ant is about 0.74 units tall). */
const EM_PER_UNIT = 4.4;
/** The picture's box, in world units: room for the ant and the tallest leaf. */
const BOX_WIDTH = 1.4;
const BOX_HEIGHT = 1.45;

/**
 * An ant holding its leaf, in HTML (for the lobby). It's put together with
 * the same numbers the game uses: each frame's size, pivot and pixels per
 * unit, and the leaf's offset and size in the hand from the original's
 * prefabs. So the leaf sits in the ant's hands, as it does in the game.
 */
export function createHeldPreview(label: string): {
  element: HTMLElement;
  show: (ant: number, leaf: number) => void;
} {
  const antImage = el('img', { className: 'pixel-art', alt: `${label} ant` });
  const leafImage = el('img', { className: 'pixel-art', alt: `${label} item` });
  const element = el('div', { className: 'held' }, antImage, leafImage);
  element.style.width = `${BOX_WIDTH * EM_PER_UNIT}em`;
  element.style.height = `${BOX_HEIGHT * EM_PER_UNIT}em`;
  let shown = '';

  function show(ant: number, leaf: number): void {
    const key = `${ant}/${leaf}`;
    if (key === shown) return; // runs on every state update; only touch the DOM on change
    shown = key;
    const hold = LEAF_HOLDS[leaf] ?? { x: 0.054, y: 0.088, scale: 1 };
    // The ant's pivot, measured from the box's bottom-left, in world units.
    const pivot = { x: BOX_WIDTH / 2 + 0.1, y: PIVOT_ABOVE_FEET };
    place(antImage, `ant${ant}_idle0`, `ant${ant}`, pivot.x, pivot.y, 1);
    // The item: the ant's hand point, plus the item's own offset in the hand.
    const itemX = pivot.x + HOLD_POINT.x + hold.x;
    const itemY = pivot.y + HOLD_POINT.y + hold.y;
    place(leafImage, `leaf${leaf}`, `leaf${leaf}`, itemX, itemY, hold.scale);
  }

  /** Puts an image's anchor (its Unity pivot) at (x, y) world units from the box's bottom-left. */
  function place(
    img: HTMLImageElement,
    frame: string,
    file: string,
    x: number,
    y: number,
    scale: number,
  ): void {
    const box = FRAME_BOXES[frame];
    const ppu = FRAME_PPU[frame];
    if (!box || !ppu) return;
    const width = (box.w / ppu) * scale;
    const height = (box.h / ppu) * scale;
    img.src = `${import.meta.env.BASE_URL}art/ui/${file}.png`;
    img.style.width = `${width * EM_PER_UNIT}em`;
    img.style.height = `${height * EM_PER_UNIT}em`;
    img.style.left = `${(x - box.ax * width) * EM_PER_UNIT}em`;
    img.style.top = `${(BOX_HEIGHT - y - box.ay * height) * EM_PER_UNIT}em`;
  }

  return { element, show };
}
