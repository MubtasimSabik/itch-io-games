import { Assets, Container, Graphics, Sprite, type Texture } from 'pixi.js';
import { DESIGN_HEIGHT, DESIGN_WIDTH } from './layout';

/**
 * The menus' backdrop: the original's title poster, covering the screen,
 * with a soft dark gradient at the bottom so the menu panels stay readable.
 */
export class TitleBackground extends Container {
  static async load(): Promise<TitleBackground> {
    const texture = await Assets.load<Texture>(`${import.meta.env.BASE_URL}art/title.jpg`);
    return new TitleBackground(texture);
  }

  private constructor(texture: Texture) {
    super();
    const poster = new Sprite(texture);
    // "Cover": fill the whole design area, cropping whichever side overflows.
    const scale = Math.max(DESIGN_WIDTH / texture.width, DESIGN_HEIGHT / texture.height);
    poster.scale.set(scale);
    poster.anchor.set(0.5, 0);
    poster.position.set(DESIGN_WIDTH / 2, 0);

    const shade = new Graphics();
    const steps = 12;
    for (let i = 0; i < steps; i++) {
      // A banded gradient from clear (40% down) to dark (bottom).
      const top = DESIGN_HEIGHT * (0.4 + (0.6 * i) / steps);
      shade.rect(0, top, DESIGN_WIDTH, DESIGN_HEIGHT * (0.6 / steps) + 1).fill({
        color: 0x000000,
        alpha: (0.55 * (i + 1)) / steps,
      });
    }
    this.addChild(poster, shade);
  }
}
