import { Container, type Sprite } from 'pixi.js';
import { LEAF_CAPACITY, LEAF_HEIGHT, LEAF_OFFSET_X, MAX_AIR } from '@flood/shared';
import { artSprite, frameScale, setFrame, texture } from './art/art';
import { ANIMATIONS } from './art/manifest.generated';
import { toPixels } from './coords';

/** In the original the ant's sprite pivot sits 0.42 above its feet (the feet collider's bottom). */
const PIVOT_ABOVE_FEET = 0.42;
/** Where the drop counter and air bar sit, relative to the feet, on the side away from the leaf. */
const COUNTER_OFFSET = { x: 0.42, y: 0.62 };
const AIR_OFFSET = { x: 0.68, y: 0.62 };
/** The HUD pieces get their size in world units from the exporter; no extra scale. */
const COUNTER_SCALE = 1;
const AIR_SCALE = 1;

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
 * death frames, the leaf it holds, its drop counter and its air bar.
 * Everything here is visual; the position comes from prediction or
 * interpolation, and the game state from the server.
 */
export class AntView extends Container {
  private readonly body: Sprite;
  private readonly leaf: Sprite;
  private readonly counter: Sprite;
  private readonly airBar: Sprite;
  private readonly prefix: string;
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
  private airShownFor = 0;

  constructor(
    readonly antSkin: number,
    readonly leafSkin = 1,
  ) {
    super();
    this.prefix = `ant${antSkin}_`;
    this.bodyFrame = `${this.prefix}idle0`;
    this.body = artSprite(this.bodyFrame);
    this.leaf = artSprite(`leaf${leafSkin}`);
    this.counter = artSprite('counter0', COUNTER_SCALE);
    this.airBar = artSprite('air_full', AIR_SCALE);
    this.addChild(this.body, this.leaf, this.counter, this.airBar);
  }

  /** The ant just poured: play the pour animation. */
  playPour(): void {
    this.pourFor = 0;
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

    if (!look.alive) {
      this.showFrame('death');
      this.body.y = -toPixels(PIVOT_ABOVE_FEET);
      this.leaf.visible = false;
      this.counter.visible = false;
      this.airBar.visible = false;
      return;
    }
    this.leaf.visible = true;
    this.counter.visible = true;

    this.trackMovement(look, deltaSeconds);
    this.showFrame(this.pickFrame(look));

    // Facing: the original art faces left, so facing right mirrors it.
    const mirror = look.facing === 1 ? -1 : 1;
    const squashY = 1 - this.squash * 0.12;
    const squashX = 1 + this.squash * 0.08;
    const bodyScale = frameScale(this.bodyFrame);
    this.body.scale.set(bodyScale * mirror * squashX, bodyScale * squashY);
    this.body.y = -toPixels(PIVOT_ABOVE_FEET) * squashY;

    // The leaf is held where the rules say it is (that's where it catches),
    // and tips over while pouring.
    const leafScale = Math.abs(this.leaf.scale.y);
    this.leaf.scale.set(leafScale * mirror, leafScale);
    this.leaf.position.set(toPixels(look.facing * LEAF_OFFSET_X), -toPixels(LEAF_HEIGHT) * squashY);
    this.leaf.rotation = this.pourFor < POUR_TIME ? look.facing * 0.6 : 0;

    // Drop counter: a ring that fills with each drop, red and flashing when full.
    const full = look.drops >= LEAF_CAPACITY;
    const flashOn = Math.floor(timeMs / 150) % 2 === 0;
    setFrame(
      this.counter,
      full ? (flashOn ? 'counter_full' : 'counter8') : `counter${look.drops}`,
      COUNTER_SCALE,
    );
    this.counter.position.set(
      toPixels(-look.facing * COUNTER_OFFSET.x),
      -toPixels(COUNTER_OFFSET.y),
    );

    // Air bar: shown while air is below full, and for 2 s after it refills (as in the original).
    this.airShownFor = look.air < MAX_AIR ? 0 : this.airShownFor + deltaSeconds;
    this.airBar.visible = this.airShownFor < 2;
    setFrame(
      this.airBar,
      look.air >= MAX_AIR ? 'air_full' : look.air <= 0 ? 'air_empty' : `air${look.air}`,
      AIR_SCALE,
    );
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
