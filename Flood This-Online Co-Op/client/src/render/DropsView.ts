import { Container, type Sprite } from 'pixi.js';
import { DROP_RADIUS, DROP_SPEED, LEAF_HALF_WIDTH, type DropView } from '@flood/shared';
import { artSprite, setFrame } from './art/art';
import { ANIMATIONS } from './art/manifest.generated';
import { toScreenX, toScreenY } from './coords';

/** The drop prefab's scale in the original. */
const DROP_SCALE = 0.55;
const CATCH_SPLASH_SCALE = 0.35;

interface ShownDrop {
  sprite: Sprite;
  /** Already splashed (on the floor or a leaf), so hidden until the server removes it. */
  done: boolean;
  x: number;
  lastY: number;
}

interface Splash {
  sprite: Sprite;
  scale: number;
  age: number;
}

export type DropEvent = 'landed' | 'caught';

/**
 * Falling drops and their splashes.
 *
 * Drops are drawn ahead of the last update (see GameScene's tick clock), so
 * they line up with your own predicted ant. When a drawn drop reaches the
 * floor, the water or your leaf, it splashes there and then, instead of
 * waiting for the server's update to remove it. That's only a visual guess:
 * the server still decides what was caught.
 */
export class DropsView extends Container {
  private readonly shown = new Map<string, ShownDrop>();
  private readonly splashes: Splash[] = [];

  constructor(private readonly onEvent: (event: DropEvent) => void = () => undefined) {
    super();
  }

  update(
    drops: ReadonlyMap<string, DropView>,
    leadSeconds: number,
    floorY: number,
    myLeaf: { x: number; y: number } | null,
    deltaSeconds: number,
  ): void {
    for (const [id, drop] of drops) {
      let shown = this.shown.get(id);
      if (!shown) {
        shown = { sprite: artSprite('Drop_1', DROP_SCALE), done: false, x: drop.x, lastY: drop.y };
        this.shown.set(id, shown);
        this.addChild(shown.sprite);
      }
      const y = drop.y - DROP_SPEED * leadSeconds;
      shown.lastY = y;
      shown.sprite.position.set(toScreenX(drop.x), toScreenY(y));
      if (shown.done) continue;

      if (y <= floorY) {
        this.finish(shown, drop.x, floorY, DROP_SCALE);
        this.onEvent('landed');
      } else if (
        myLeaf &&
        Math.abs(drop.x - myLeaf.x) <= LEAF_HALF_WIDTH + DROP_RADIUS &&
        y <= myLeaf.y + DROP_RADIUS &&
        y >= myLeaf.y - 0.3
      ) {
        this.finish(shown, drop.x, myLeaf.y, CATCH_SPLASH_SCALE);
        this.onEvent('caught');
      }
    }

    // Drops the server removed while still visible were caught by a leaf
    // (usually your partner's): splash where they were.
    for (const [id, shown] of this.shown) {
      if (drops.has(id)) continue;
      if (!shown.done) this.addSplash(shown.x, shown.lastY, CATCH_SPLASH_SCALE);
      shown.sprite.destroy();
      this.shown.delete(id);
    }

    this.animateSplashes(deltaSeconds);
  }

  private finish(shown: ShownDrop, x: number, y: number, splashScale: number): void {
    shown.done = true;
    shown.sprite.visible = false;
    this.addSplash(x, y, splashScale);
  }

  private addSplash(x: number, y: number, scale: number): void {
    const sprite = artSprite('splash_1', scale);
    sprite.position.set(toScreenX(x), toScreenY(y));
    this.addChild(sprite);
    this.splashes.push({ sprite, scale, age: 0 });
  }

  private animateSplashes(deltaSeconds: number): void {
    const anim = ANIMATIONS.splash;
    if (!anim) return;
    for (let i = this.splashes.length - 1; i >= 0; i--) {
      const splash = this.splashes[i];
      if (!splash) continue;
      splash.age += deltaSeconds;
      const index = Math.floor(splash.age * anim.fps);
      const frame = anim.frames[index];
      if (frame === undefined) {
        splash.sprite.destroy();
        this.splashes.splice(i, 1);
      } else {
        setFrame(splash.sprite, frame, splash.scale);
      }
    }
  }
}
