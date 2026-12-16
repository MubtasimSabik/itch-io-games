import { Container, Graphics, Text } from 'pixi.js';
import {
  DROP_RADIUS,
  DROP_SPEED,
  FLOOR_Y,
  FLOWERS,
  HEAD_HEIGHT,
  LEAF_CAPACITY,
  LEAF_HALF_WIDTH,
  LEAF_HEIGHT,
  LEAF_OFFSET_X,
  MAX_AIR,
  PLATFORMS,
  VIEW_BOTTOM,
  VIEW_LEFT,
  VIEW_RIGHT,
  VIEW_TOP,
  WALL_LEFT,
  WALL_RIGHT,
  createWater,
  waterSurface,
  type FloodState,
  type PlayerState,
} from '@flood/shared';
import type { AntPose } from '../net/Prediction';
import { COLORS, playerColor } from './palette';
import { PX_PER_UNIT, toPixels, toScreenX, toScreenY } from './coords';

/** Small puddles appear at these x positions, in order (from the original's spawn points). */
const PUDDLE_XS = [-1.3, 1.13, -0.08, 2.15, -2.29];

/**
 * Draws the synced room state with placeholder graphics. It only reads the
 * state; it never decides anything about the game.
 *
 * Where things are drawn comes from the smoothing layer (see `RenderTiming`),
 * not straight from the 20 Hz updates.
 */
export class GameView extends Container {
  private readonly sky = new Graphics();
  private readonly water = new Graphics();
  private readonly dropLayer = new Container();
  private readonly antLayer = new Container();
  private readonly drops = new Map<string, Graphics>();
  private readonly ants = new Map<string, AntSprite>();
  private readonly clockText: Text;
  private readonly weatherText: Text;
  /** What the water was last drawn for, so it's only redrawn when it changes. */
  private waterKey = '';

  constructor() {
    super();
    this.sky.rect(0, 0, 1, 1).fill(0xffffff);
    this.sky.position.set(toScreenX(VIEW_LEFT), toScreenY(VIEW_TOP));
    this.sky.scale.set(toPixels(VIEW_RIGHT - VIEW_LEFT), toPixels(VIEW_TOP - VIEW_BOTTOM));

    this.clockText = new Text({
      text: '00:00',
      style: { fill: COLORS.text, fontSize: 56, fontWeight: '800', fontFamily: 'system-ui' },
    });
    this.clockText.anchor.set(0.5, 0);
    this.clockText.position.set(toScreenX(0), toScreenY(4.85));

    this.weatherText = new Text({
      text: '',
      style: { fill: COLORS.text, fontSize: 26, fontFamily: 'system-ui' },
    });
    this.weatherText.anchor.set(0.5, 0);
    this.weatherText.position.set(toScreenX(0), toScreenY(4.25));

    this.addChild(
      this.sky,
      createLevelGraphics(),
      this.dropLayer,
      this.antLayer,
      this.water,
      this.clockText,
      this.weatherText,
    );
  }

  /** Called every frame with the latest synced state and where to draw things. */
  update(state: FloodState, mySessionId: string, timeMs: number, timing: RenderTiming): void {
    this.sky.tint = state.raining ? COLORS.skyRain : COLORS.skyCalm;
    this.clockText.text = formatClock(state.clock);
    this.weatherText.text = state.raining ? 'Rain' : 'Calm';

    this.updateWater(state);
    const poses = this.updateAnts(state, mySessionId, timeMs, timing);
    const me = state.players.get(mySessionId);
    const myPose = poses.get(mySessionId);
    const myLeaf =
      me?.alive && myPose && me.drops < LEAF_CAPACITY
        ? { x: myPose.x + myPose.facing * LEAF_OFFSET_X, y: myPose.y + LEAF_HEIGHT }
        : null;
    this.updateDrops(state, timing.dropLeadSeconds, myLeaf);
  }

  private updateWater(state: FloodState): void {
    const key = `${state.smallPuddles}/${state.longPuddle}/${state.waterLayers}`;
    if (key === this.waterKey) return;
    this.waterKey = key;

    const g = this.water.clear();
    const surface = waterSurface({ ...createWater(), layers: state.waterLayers });
    if (surface !== null) {
      // Deep water: one translucent block from the floor up to the surface.
      // Drawn in front of the ants so they look submerged.
      const top = toScreenY(surface);
      g.rect(
        toScreenX(WALL_LEFT),
        top,
        toPixels(WALL_RIGHT - WALL_LEFT),
        toScreenY(FLOOR_Y) - top,
      ).fill({ color: COLORS.water, alpha: 0.55 });
    } else if (state.longPuddle) {
      g.rect(
        toScreenX(WALL_LEFT),
        toScreenY(FLOOR_Y + 0.08),
        toPixels(WALL_RIGHT - WALL_LEFT),
        toPixels(0.08),
      ).fill({ color: COLORS.water, alpha: 0.8 });
    } else {
      for (const x of PUDDLE_XS.slice(0, state.smallPuddles)) {
        g.ellipse(toScreenX(x), toScreenY(FLOOR_Y), toPixels(0.35), toPixels(0.05)).fill({
          color: COLORS.water,
          alpha: 0.8,
        });
      }
    }
  }

  /**
   * Keeps one circle per synced drop: creates new ones, moves them, removes old ones.
   *
   * Drops fall at a constant speed, so they can be moved forward exactly to
   * line up with your own (predicted) ant: `leadSeconds` ahead of the last
   * update. A drop that reaches your leaf is hidden straight away. That's only
   * a visual guess; the server still decides the catch, and its update
   * arrives a moment later.
   */
  private updateDrops(
    state: FloodState,
    leadSeconds: number,
    myLeaf: { x: number; y: number } | null,
  ): void {
    for (const [id, drop] of state.drops) {
      let sprite = this.drops.get(id);
      if (!sprite) {
        sprite = new Graphics().circle(0, 0, toPixels(0.07)).fill(COLORS.drop);
        this.drops.set(id, sprite);
        this.dropLayer.addChild(sprite);
      }
      const y = drop.y - DROP_SPEED * leadSeconds;
      sprite.position.set(toScreenX(drop.x), toScreenY(y));
      if (
        myLeaf &&
        Math.abs(drop.x - myLeaf.x) <= LEAF_HALF_WIDTH + DROP_RADIUS &&
        y <= myLeaf.y + DROP_RADIUS &&
        y >= myLeaf.y - 0.3
      ) {
        sprite.visible = false;
      }
    }
    for (const [id, sprite] of this.drops) {
      if (!state.drops.has(id)) {
        sprite.destroy();
        this.drops.delete(id);
      }
    }
  }

  /** Draws each ant where the smoothing layer says. Returns those positions. */
  private updateAnts(
    state: FloodState,
    mySessionId: string,
    timeMs: number,
    timing: RenderTiming,
  ): Map<string, AntPose> {
    const poses = new Map<string, AntPose>();
    for (const [sessionId, player] of state.players) {
      let sprite = this.ants.get(sessionId);
      if (!sprite) {
        sprite = new AntSprite(player.slot, sessionId === mySessionId);
        this.ants.set(sessionId, sprite);
        this.antLayer.addChild(sprite);
      }
      const pose = timing.antPose(sessionId) ?? {
        x: player.x,
        y: player.y,
        facing: player.facing < 0 ? -1 : 1,
      };
      poses.set(sessionId, pose);
      sprite.update(player, pose, timeMs);
    }
    for (const [sessionId, sprite] of this.ants) {
      if (!state.players.has(sessionId)) {
        sprite.destroy({ children: true });
        this.ants.delete(sessionId);
      }
    }
    return poses;
  }
}

/** Where to draw moving things this frame. Built by the game scene from prediction and interpolation. */
export interface RenderTiming {
  /** Smoothed position for an ant, or null to use the latest update as-is. */
  antPose: (sessionId: string) => AntPose | null;
  /** How far ahead of the last update to draw drops, in seconds. */
  dropLeadSeconds: number;
}

/** One ant: body, leaf with drop counter, and an air meter when it's running low. */
class AntSprite extends Container {
  private readonly body = new Graphics();
  private readonly leaf = new Graphics();
  private readonly dropCount: Text;
  private readonly airText: Text;
  private readonly color: number;

  constructor(slot: number, isMe: boolean) {
    super();
    this.color = playerColor(slot);

    // Drawn around the feet at (0, 0), y up being negative in screen space.
    const w = toPixels(0.5);
    const h = toPixels(HEAD_HEIGHT);
    this.body.roundRect(-w / 2, -h, w, h, toPixels(0.12)).fill(0xffffff);
    if (isMe) this.body.stroke({ color: 0xffffff, width: 4 });
    this.body.tint = this.color;

    this.leaf.ellipse(0, 0, toPixels(LEAF_HALF_WIDTH), toPixels(0.06)).fill(0xffffff);
    this.leaf.y = -toPixels(LEAF_HEIGHT);

    this.dropCount = new Text({
      text: '',
      style: { fill: COLORS.text, fontSize: 22, fontWeight: '700', fontFamily: 'system-ui' },
    });
    this.dropCount.anchor.set(0.5, 1);
    this.dropCount.y = -toPixels(LEAF_HEIGHT + 0.1);

    this.airText = new Text({
      text: '',
      style: { fill: 0xbfe9ff, fontSize: 22, fontWeight: '700', fontFamily: 'system-ui' },
    });
    this.airText.anchor.set(0.5, 0);
    this.airText.y = 4;

    this.addChild(this.body, this.leaf, this.dropCount, this.airText);
  }

  update(player: PlayerState, pose: AntPose, timeMs: number): void {
    this.position.set(toScreenX(pose.x), toScreenY(pose.y));

    if (!player.alive) {
      this.body.tint = COLORS.dead;
      this.leaf.visible = false;
      this.dropCount.text = '';
      this.airText.text = '';
      return;
    }

    // Alive: undo the drowned look. The same sprite carries on into the next
    // round after Play again, so this has to be set every time, not once.
    this.body.tint = this.color;
    this.leaf.visible = true;

    const full = player.drops >= LEAF_CAPACITY;
    this.leaf.x = pose.facing * LEAF_OFFSET_X * PX_PER_UNIT;
    // A full leaf flashes, like the original's counter.
    const flashOn = Math.floor(timeMs / 150) % 2 === 0;
    this.leaf.tint = full && flashOn ? COLORS.leafFull : COLORS.leaf;
    this.dropCount.x = this.leaf.x;
    this.dropCount.text = `${player.drops}/${LEAF_CAPACITY}`;
    this.airText.text = player.air < MAX_AIR ? `Air ${player.air}` : '';
  }
}

/** The anthill itself: walls, floor, platforms and flowers. Drawn once. */
function createLevelGraphics(): Graphics {
  const g = new Graphics();
  const top = toScreenY(VIEW_TOP);
  const bottom = toScreenY(VIEW_BOTTOM);

  // Walls, from the screen edge to each wall's inner face.
  g.rect(
    toScreenX(VIEW_LEFT) - 200,
    top,
    toScreenX(WALL_LEFT) - toScreenX(VIEW_LEFT) + 200,
    bottom - top,
  ).fill(COLORS.dirtDark);
  g.rect(
    toScreenX(WALL_RIGHT),
    top,
    toScreenX(VIEW_RIGHT) - toScreenX(WALL_RIGHT) + 200,
    bottom - top,
  ).fill(COLORS.dirtDark);
  // Floor.
  g.rect(
    toScreenX(VIEW_LEFT),
    toScreenY(FLOOR_Y),
    toPixels(VIEW_RIGHT - VIEW_LEFT),
    bottom - toScreenY(FLOOR_Y),
  ).fill(COLORS.dirt);

  for (const p of PLATFORMS) {
    g.roundRect(
      toScreenX(p.x - p.width / 2),
      toScreenY(p.top),
      toPixels(p.width),
      toPixels(0.1),
      4,
    ).fill(COLORS.platform);
  }

  for (const f of FLOWERS) {
    const cx = toScreenX(f.x);
    const cy = toScreenY(f.y);
    const petal = toPixels(0.12);
    for (let i = 0; i < 5; i++) {
      const angle = (i / 5) * Math.PI * 2;
      g.circle(cx + Math.cos(angle) * petal, cy + Math.sin(angle) * petal, petal).fill(
        COLORS.flower,
      );
    }
    g.circle(cx, cy, petal * 0.8).fill(COLORS.flowerCentre);
  }
  return g;
}

export function formatClock(seconds: number): string {
  const whole = Math.floor(seconds);
  const minutes = Math.floor(whole / 60);
  return `${String(minutes).padStart(2, '0')}:${String(whole % 60).padStart(2, '0')}`;
}
