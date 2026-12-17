import { Container, type Sprite } from 'pixi.js';
import { DROP_RADIUS, DROP_SPEED, LEAF_HALF_WIDTH, type DropView } from '@flood/shared';
import { artSprite, setFrame } from './art/art';
import { ANIMATIONS } from './art/manifest.generated';
import { toScreenX, toScreenY } from './coords';

/** The drop prefab's scale in the original. */
const DROP_SCALE = 0.55;
const CATCH_SPLASH_SCALE = 0.35;
/**
 * How far below your leaf the server's copy of a drop must be before an
 * early-drawn catch counts as wrong. The server's drop trails the drawn one,
 * so this leaves room for that delay.
 */
const MISSED_CATCH_MARGIN = 0.4;

interface ShownDrop {
  sprite: Sprite;
  /** Already splashed (on the floor or a leaf), so hidden until the server removes it. */
  done: boolean;
  /**
   * Where your leaf was when this drop looked caught on screen. That's only a
   * guess: if the server still has the drop falling well below that height,
   * it wasn't caught, and the drop is shown again.
   */
  caughtAtY: number | null;
  /** The server said this drop wasn't caught: don't guess a catch again. */
  missed: boolean;
  /** Full leaves this drop has already fallen through (so each flashes once). */
  passed: Set<string>;
  x: number;
  lastY: number;
}

interface Splash {
  sprite: Sprite;
  scale: number;
  age: number;
}

export type DropEvent = 'landed' | 'caught' | 'passedFull';

/** A leaf, for drawing catches and full-leaf flashes. */
export interface LeafSpot {
  /** The ant's session id. */
  id: string;
  x: number;
  y: number;
  full: boolean;
  /** Your own leaf: its catches are drawn straight away (they're predicted). */
  mine: boolean;
}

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

  constructor(
    private readonly onEvent: (event: DropEvent, leafId?: string) => void = () => undefined,
  ) {
    super();
  }

  update(
    drops: ReadonlyMap<string, DropView>,
    leadSeconds: number,
    floorY: number,
    leaves: readonly LeafSpot[],
    deltaSeconds: number,
  ): void {
    for (const [id, drop] of drops) {
      let shown = this.shown.get(id);
      if (!shown) {
        shown = {
          sprite: artSprite('Drop_1', DROP_SCALE),
          done: false,
          caughtAtY: null,
          missed: false,
          passed: new Set(),
          x: drop.x,
          lastY: drop.y,
        };
        this.shown.set(id, shown);
        this.addChild(shown.sprite);
      }
      const y = drop.y - DROP_SPEED * leadSeconds;
      shown.lastY = y;
      shown.sprite.position.set(toScreenX(drop.x), toScreenY(y));

      // A catch drawn early that the server didn't count: show the drop again,
      // so what you see matches your counter.
      if (shown.caughtAtY !== null && drop.y < shown.caughtAtY - MISSED_CATCH_MARGIN) {
        shown.caughtAtY = null;
        shown.done = false;
        shown.missed = true;
        shown.sprite.visible = true;
      }
      if (shown.done) continue;

      if (y <= floorY) {
        this.finish(shown, drop.x, floorY, DROP_SCALE);
        this.onEvent('landed');
        continue;
      }
      for (const leaf of leaves) {
        const atLeaf =
          Math.abs(drop.x - leaf.x) <= LEAF_HALF_WIDTH + DROP_RADIUS &&
          y <= leaf.y + DROP_RADIUS &&
          y >= leaf.y - 0.3;
        if (!atLeaf) continue;
        if (leaf.full) {
          // Falls straight through a full leaf: tell that ant's counter to flash.
          if (!shown.passed.has(leaf.id)) {
            shown.passed.add(leaf.id);
            this.onEvent('passedFull', leaf.id);
          }
        } else if (leaf.mine && !shown.missed) {
          this.finish(shown, drop.x, leaf.y, CATCH_SPLASH_SCALE);
          shown.caughtAtY = leaf.y;
          this.onEvent('caught');
          break;
        }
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
