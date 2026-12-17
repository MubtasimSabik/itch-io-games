import { Container, type Sprite } from 'pixi.js';
import { LEAF_CAPACITY, MAX_AIR } from '@flood/shared';
import { artSprite, frameScale, setFrame, texture } from './art/art';
import { ANIMATIONS, HOLD_POINT, LEAF_HOLDS, POUR_HAND_KEYS } from './art/manifest.generated';
import { toPixels } from './coords';

/** In the original the ant's sprite pivot sits 0.42 above its feet (the feet collider's bottom). */
export const PIVOT_ABOVE_FEET = 0.42;
/** Where the drop counter and air bar sit, relative to the feet, on the side away from the leaf. */
const COUNTER_OFFSET = { x: 0.42, y: 0.62 };
const AIR_OFFSET = { x: 0.68, y: 0.62 };

/** The drop counter and air bar are drawn at 80% of their exported size. */
const HUD_SCALE = 0.8;

// HUD visibility.
/** The drop counter shows for this long after each catch (or a drop falling through a full leaf). */
const COUNTER_SHOWN_FOR = 2;
/** It fades out over the last part of that time. */
const COUNTER_FADE = 0.4;
/** Seconds the red flash lasts after a drop falls through a full leaf. */
const FLASH_TIME = 1;
/** Seconds the air bar stays once air is full again. */
const AIR_SHOWN_AFTER_FULL = 3;

const LANDING_TIME = 0.1; // seconds the landing frame shows
const POUR_TIME = 1; // seconds of the pour animation (3 frames at 3 fps)
const SQUASH_TIME = 0.14;

/** What the ant is doing, for picking its animation. */
export interface AntLook {
  x: number;
  y: number;
  facing: -1 | 1;
  grounded: boolean;
  alive: boolean;
  drops: number;
  air: number;
}

/**
 * One ant, drawn with the original's sprites: idle, walk, jump, pour and
 * death frames, and the leaf it holds. Its drop counter and air bar are in
 * a separate `hud` container, which the game view puts above the water and
 * platforms so they stay readable when the ant is underwater.
 *
 * Everything here is visual; the position comes from prediction or
 * interpolation, and the game state from the server.
 */
export class AntView extends Container {
  /** The drop counter and air bar. Added to a layer above the water by GameView. */
  readonly hud = new Container();

  private readonly body: Sprite;
  private readonly leaf: Sprite;
  private readonly counter: Sprite;
  private readonly airBar: Sprite;
  private readonly prefix: string;
  private readonly hold: { x: number; y: number; scale: number };
  /** The body's current frame name. */
  private bodyFrame: string;

  private time = 0;
  private wasGrounded = true;
  private airborneFor = 0;
  private landedFor = 99;
  private pourFor = 99;
  private squash = 0; // >0 squashed (landing), <0 stretched (take-off)
  private lastX = 0;
  private walkSpeed = 0;
  private airFullFor = 99;
  private lastDrops = 0;
  /** Seconds since the last catch or full-leaf flash. Starts high: nothing to show yet. */
  private counterShownFor = 99;
  private flashFor = 99;

  constructor(
    readonly antSkin: number,
    readonly leafSkin = 1,
  ) {
    super();
    this.prefix = `ant${antSkin}_`;
    this.bodyFrame = `${this.prefix}idle0`;
    this.body = artSprite(this.bodyFrame);
    this.hold = LEAF_HOLDS[leafSkin] ?? { x: 0.054, y: 0.088, scale: 1 };
    this.leaf = artSprite(`leaf${leafSkin}`, this.hold.scale);
    this.counter = artSprite('counter0', HUD_SCALE);
    this.airBar = artSprite('air_full', HUD_SCALE);
    this.counter.visible = false;
    this.airBar.visible = false;
    this.addChild(this.body, this.leaf);
    this.hud.addChild(this.counter, this.airBar);
  }

  /** The ant just poured: play the pour animation. */
  playPour(): void {
    this.pourFor = 0;
  }

  /** A drop fell straight through the full leaf: flash the counter red. */
  flashFull(): void {
    this.flashFor = 0;
    this.counterShownFor = 0;
  }

  /** Called every frame. Position is in design pixels; `look` drives the animation. */
  update(
    look: AntLook,
    screenX: number,
    screenY: number,
    deltaSeconds: number,
    timeMs: number,
  ): void {
    this.time += deltaSeconds;
    this.position.set(screenX, screenY);
    this.hud.position.set(screenX, screenY);

    if (!look.alive) {
      this.showFrame('death');
      this.body.y = -toPixels(PIVOT_ABOVE_FEET);
      this.leaf.visible = false;
      this.hud.visible = false;
      return;
    }
    this.leaf.visible = true;
    this.hud.visible = true;

    this.trackMovement(look, deltaSeconds);
    this.showFrame(this.pickFrame(look));

    // Facing: the original art faces left, so facing right mirrors it.
    const mirror = look.facing === 1 ? -1 : 1;
    const squashY = 1 - this.squash * 0.12;
    const squashX = 1 + this.squash * 0.08;
    const bodyScale = frameScale(this.bodyFrame);
    this.body.scale.set(bodyScale * mirror * squashX, bodyScale * squashY);
    this.body.y = -toPixels(PIVOT_ABOVE_FEET) * squashY;

    // The item sits in the ant's hand, as in the original: the hand point,
    // plus the item's own offset and size from its prefab. While pouring, the
    // hand moves and turns with the bending body (keyframes from the
    // original's pour clip), and the item turns with it.
    const hand = this.pourFor < POUR_TIME ? pourHand(this.pourFor) : { ...HOLD_POINT, angle: 0 };
    const radians = (hand.angle * Math.PI) / 180;
    // Item position: the hand, plus the item's offset turned by the hand's angle.
    const itemX = hand.x + this.hold.x * Math.cos(radians) - this.hold.y * Math.sin(radians);
    const itemY = hand.y + this.hold.x * Math.sin(radians) + this.hold.y * Math.cos(radians);
    const leafScale = Math.abs(this.leaf.scale.y);
    this.leaf.scale.set(leafScale * mirror, leafScale);
    this.leaf.position.set(toPixels(itemX * mirror), -toPixels(PIVOT_ABOVE_FEET + itemY) * squashY);
    // Unity angles are counter-clockwise with y up; on screen y points down.
    this.leaf.rotation = -radians * mirror;

    this.updateCounter(look, deltaSeconds, timeMs);
    this.updateAirBar(look, deltaSeconds);
  }

  /**
   * The drop counter: shown for 2 s after each catch, then it fades away. A
   * drop falling through a full leaf flashes it red and shows it again.
   * Pouring (back to 0 drops) hides it straight away.
   */
  private updateCounter(look: AntLook, deltaSeconds: number, timeMs: number): void {
    if (look.drops > this.lastDrops) this.counterShownFor = 0;
    if (look.drops === 0) this.counterShownFor = 99;
    this.lastDrops = look.drops;
    this.counterShownFor += deltaSeconds;
    this.flashFor += deltaSeconds;

    this.counter.visible = this.counterShownFor < COUNTER_SHOWN_FOR;
    // Fully visible, then fading to nothing over the last COUNTER_FADE seconds.
    const timeLeft = COUNTER_SHOWN_FOR - this.counterShownFor;
    this.counter.alpha = Math.min(1, Math.max(0, timeLeft / COUNTER_FADE));

    const full = look.drops >= LEAF_CAPACITY;
    const flashing = full && this.flashFor < FLASH_TIME && Math.floor(timeMs / 120) % 2 === 0;
    setFrame(
      this.counter,
      flashing ? 'counter_full' : `counter${Math.min(look.drops, LEAF_CAPACITY)}`,
      HUD_SCALE,
    );
    this.counter.position.set(
      toPixels(-look.facing * COUNTER_OFFSET.x),
      -toPixels(COUNTER_OFFSET.y),
    );
  }

  /**
   * The air bar: shown while air goes down or comes back, and for 3 s after
   * it's full again. (`airFullFor` starts high, so an ant that never lost air
   * never shows it.)
   */
  private updateAirBar(look: AntLook, deltaSeconds: number): void {
    if (look.air < MAX_AIR) this.airFullFor = 0;
    else this.airFullFor += deltaSeconds;

    this.airBar.visible = look.air < MAX_AIR || this.airFullFor < AIR_SHOWN_AFTER_FULL;
    setFrame(this.airBar, airFrame(look.air), HUD_SCALE);
    this.airBar.position.set(toPixels(-look.facing * AIR_OFFSET.x), -toPixels(AIR_OFFSET.y));
  }

  private trackMovement(look: AntLook, deltaSeconds: number): void {
    if (deltaSeconds > 0) {
      const speed = Math.abs(look.x - this.lastX) / deltaSeconds;
      // Smooth it: positions arrive in small uneven steps.
      this.walkSpeed += (speed - this.walkSpeed) * Math.min(1, deltaSeconds * 15);
    }
    this.lastX = look.x;

    if (look.grounded && !this.wasGrounded) {
      this.landedFor = 0;
      this.squash = 1;
    } else if (!look.grounded && this.wasGrounded) {
      this.airborneFor = 0;
      this.squash = -1;
    }
    this.wasGrounded = look.grounded;
    this.airborneFor += deltaSeconds;
    this.landedFor += deltaSeconds;
    this.pourFor += deltaSeconds;
    // Ease the squash or stretch back to normal.
    this.squash *= Math.max(0, 1 - deltaSeconds / SQUASH_TIME);
  }

  private pickFrame(look: AntLook): string {
    if (this.pourFor < POUR_TIME) return frameAt('pour', this.pourFor);
    if (!look.grounded) return frameAt('jump', this.airborneFor);
    if (this.landedFor < LANDING_TIME) return 'land2';
    if (this.walkSpeed > 0.5) return frameAt('walk', this.time);
    return frameAt('idle', this.time);
  }

  private showFrame(name: string): void {
    const frame = this.prefix + name;
    if (frame === this.bodyFrame) return;
    this.bodyFrame = frame;
    this.body.texture = texture(frame);
    // Scale (and mirroring) is set every frame in update(); the death frame
    // returns early, so give it its size here.
    const size = frameScale(frame);
    this.body.scale.set(Math.sign(this.body.scale.x || 1) * size, size);
  }

  override destroy(): void {
    this.hud.destroy({ children: true });
    super.destroy({ children: true });
  }
}

/**
 * The air bar's frame. The art's numbers count white (used-up) stripes, not
 * air left: the original shows bar_6 at 1 air and bar_1 at 6 air.
 */
function airFrame(air: number): string {
  if (air >= MAX_AIR) return 'air_full';
  if (air <= 0) return 'air_empty';
  return `air${MAX_AIR - air}`;
}

/** Where the hand is `seconds` into the pour: between the clip's keyframes, holding the last. */
function pourHand(seconds: number): { x: number; y: number; angle: number } {
  const last = POUR_HAND_KEYS[POUR_HAND_KEYS.length - 1];
  for (let i = 1; i < POUR_HAND_KEYS.length; i++) {
    const a = POUR_HAND_KEYS[i - 1];
    const b = POUR_HAND_KEYS[i];
    if (!a || !b || seconds > b.t) continue;
    const t = Math.max(0, (seconds - a.t) / (b.t - a.t));
    return {
      x: a.x + (b.x - a.x) * t,
      y: a.y + (b.y - a.y) * t,
      angle: a.angle + (b.angle - a.angle) * t,
    };
  }
  return last ? { x: last.x, y: last.y, angle: last.angle } : { ...HOLD_POINT, angle: 0 };
}

/** The frame of an animation at `seconds` in. Non-looping animations hold their last frame. */
function frameAt(animation: string, seconds: number): string {
  const anim = ANIMATIONS[animation];
  if (!anim) return 'idle0';
  const index = Math.floor(seconds * anim.fps);
  const frame = anim.loop
    ? anim.frames[index % anim.frames.length]
    : anim.frames[Math.min(index, anim.frames.length - 1)];
  return frame ?? 'idle0';
}
