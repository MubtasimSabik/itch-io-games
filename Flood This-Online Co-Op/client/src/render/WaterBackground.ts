import { Container, Graphics } from 'pixi.js';
import { DESIGN_HEIGHT, DESIGN_WIDTH } from './layout';

/**
 * Placeholder backdrop for the menus: sky plus a few layers of gently moving
 * water. Drawn with Graphics, so there are no image assets to load.
 */
export class WaterBackground extends Container {
  private readonly waves: { shape: Graphics; color: number }[] = [];
  private time = 0;

  constructor() {
    super();
    const sky = new Graphics().rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT).fill(0x123a5e);
    this.addChild(sky);

    const colors = [0x1d6fa3, 0x1a5f8f, 0x154d75];
    for (const color of colors) {
      const shape = new Graphics();
      this.waves.push({ shape, color });
      this.addChild(shape);
    }
  }

  /** Called every frame. `deltaMs` is the time since the last frame. */
  update(deltaMs: number): void {
    this.time += deltaMs / 1000;
    this.waves.forEach(({ shape, color }, i) => {
      // Each layer sits lower, moves at its own speed and has its own wavelength.
      const baseY = DESIGN_HEIGHT * (0.62 + i * 0.1);
      const amplitude = 14 + i * 6;
      const speed = 0.8 + i * 0.35;
      const wavelength = 260 + i * 90;

      const points: number[] = [0, DESIGN_HEIGHT];
      for (let x = 0; x <= DESIGN_WIDTH; x += 24) {
        const y = baseY + Math.sin((x / wavelength) * Math.PI * 2 + this.time * speed) * amplitude;
        points.push(x, y);
      }
      points.push(DESIGN_WIDTH, DESIGN_HEIGHT);

      // Redrawn each frame. Cheap for 3 shapes of ~30 points; the real game
      // art in M4 will revisit this.
      shape.clear().poly(points).fill(color);
    });
  }
}
