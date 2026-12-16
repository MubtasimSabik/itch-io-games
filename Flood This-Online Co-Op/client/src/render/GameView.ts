import { Container, Graphics, Text } from 'pixi.js';
import {
  FLOOR_Y,
  LEAF_CAPACITY,
  LEAF_HEIGHT,
  LEAF_OFFSET_X,
  createWater,
  waterSurface,
  type FloodState,
} from '@flood/shared';
import type { AntPose } from '../net/Prediction';
import { AntView } from './AntView';
import { Clouds } from './Clouds';
import { DESIGN_HEIGHT, DESIGN_WIDTH } from './layout';
import { toScreenX, toScreenY } from './coords';
import { DropsView, type LeafSpot } from './DropsView';
import { createLevel } from './LevelView';
import { COLORS, PIXEL_FONT, antColor } from './palette';
import { WaterView } from './WaterView';

/** Where to draw moving things this frame. Built by the game scene from prediction and interpolation. */
export interface RenderTiming {
  /** Smoothed position for an ant, or null to use the latest update as-is. */
  antPose: (sessionId: string) => AntPose | null;
  /** How far ahead of the last update to draw drops, in seconds. */
  dropLeadSeconds: number;
}

/** Things worth a sound or a bigger effect. GameScene passes these on to the audio. */
export type GameViewEvent =
  'landed' | 'caught' | 'pour' | 'partnerPour' | 'waterRose' | 'drowned' | 'fullLeaf' | 'jump';

/**
 * Draws the synced room state with the original game's art. It only reads
 * the state; it never decides anything about the game.
 *
 * Draw order follows the original's sorting layers, back to front:
 * background (sky, clouds, wall, roof), platforms, walls and flowers, drops,
 * ants, water (in front, so ants look submerged), the ants' counters and air
 * bars (above the water, so they're readable underwater), then text and flashes.
 */
export class GameView extends Container {
  /** Everything that shakes. */
  private readonly world = new Container();
  private readonly clouds = new Clouds();
  private readonly drops: DropsView;
  private readonly antLayer = new Container();
  private readonly water = new WaterView();
  /** Drop counters and air bars: above the water and platforms, so they're readable underwater. */
  private readonly hudLayer = new Container();
  private readonly ants = new Map<string, AntView>();
  private readonly clockText: Text;
  private readonly popups = new Container();
  private readonly flash = new Graphics();

  private shakeAmount = 0;
  private lastTimeMs = 0;
  private readonly lastSeen = new Map<string, { poured: number; drops: number; alive: boolean }>();
  private lastLayers = 0;
  /** Your own ant's last drawn pose, to hear it jump the moment it leaves the ground. */
  private myLastPose: AntPose | null = null;
  private mySessionId = '';

  constructor(private readonly onEvent: (event: GameViewEvent) => void = () => undefined) {
    super();
    this.drops = new DropsView((event, leafId) => {
      if (event !== 'passedFull') {
        onEvent(event);
        return;
      }
      // A drop fell through a full leaf: that ant's counter flashes red.
      const ant = leafId === undefined ? undefined : this.ants.get(leafId);
      ant?.flashFull();
      if (leafId === this.mySessionId) onEvent('fullLeaf');
    });

    const level = createLevel();
    this.world.addChild(
      level.background,
      this.clouds,
      level.midground,
      level.foreground,
      this.drops,
      this.antLayer,
      this.water,
      this.hudLayer,
      this.popups,
    );

    this.clockText = new Text({
      text: '00:00',
      style: {
        fill: COLORS.text,
        fontSize: 64,
        fontFamily: PIXEL_FONT,
        stroke: { color: COLORS.textShadow, width: 8 },
      },
    });
    this.clockText.anchor.set(0.5, 0);
    this.clockText.position.set(DESIGN_WIDTH / 2, 18);

    this.flash.rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT).fill(0xffffff);
    this.flash.alpha = 0;

    this.addChild(this.world, this.clockText, this.flash);
  }

  /** Called every frame with the latest synced state and where to draw things. */
  update(state: FloodState, mySessionId: string, timeMs: number, timing: RenderTiming): void {
    const deltaSeconds =
      this.lastTimeMs === 0 ? 0 : Math.min(0.1, (timeMs - this.lastTimeMs) / 1000);
    this.lastTimeMs = timeMs;

    this.clockText.text = formatClock(state.clock);
    this.clouds.update(deltaSeconds, state.raining);
    this.water.update(state, timeMs);

    if (state.waterLayers > this.lastLayers && this.lastLayers > 0) {
      this.shake(10);
      this.onEvent('waterRose');
    }
    this.lastLayers = state.waterLayers;

    this.mySessionId = mySessionId;
    const leaves = this.updateAnts(state, mySessionId, timing, deltaSeconds, timeMs);
    const surface = waterSurface({ ...createWater(), layers: state.waterLayers });
    this.drops.update(
      state.drops,
      timing.dropLeadSeconds,
      Math.max(FLOOR_Y, surface ?? FLOOR_Y),
      leaves,
      deltaSeconds,
    );

    this.updateEffects(deltaSeconds);
  }

  /** Draws the ants; returns where their leaves are (for drawing catches and full-leaf flashes). */
  private updateAnts(
    state: FloodState,
    mySessionId: string,
    timing: RenderTiming,
    deltaSeconds: number,
    timeMs: number,
  ): LeafSpot[] {
    const leaves: LeafSpot[] = [];

    for (const [sessionId, player] of state.players) {
      const isMe = sessionId === mySessionId;
      let view = this.ants.get(sessionId);
      const skin = player.ant || 1;
      if (view && (view.antSkin !== skin || view.leafSkin !== player.leaf)) {
        // The player picked another ant or leaf between rounds.
        view.destroy();
        view = undefined;
      }
      if (!view) {
        view = new AntView(skin, player.leaf || 1);
        this.ants.set(sessionId, view);
        this.antLayer.addChild(view);
        this.hudLayer.addChild(view.hud);
      }
      // Your own ant is drawn on top of your partner's.
      if (isMe) this.antLayer.setChildIndex(view, this.antLayer.children.length - 1);

      const pose = timing.antPose(sessionId) ?? {
        x: player.x,
        y: player.y,
        facing: player.facing < 0 ? -1 : 1,
        grounded: player.grounded,
      };
      view.update(
        { ...pose, alive: player.alive, drops: player.drops, air: player.air },
        toScreenX(pose.x),
        toScreenY(pose.y),
        deltaSeconds,
        timeMs,
      );

      this.noticeChanges(sessionId, isMe, player, view, pose);
      if (isMe) {
        // Left the ground going up: a jump (walking off a ledge goes down).
        const last = this.myLastPose;
        if (last && last.grounded && !pose.grounded && pose.y > last.y) this.onEvent('jump');
        this.myLastPose = pose;
      }
      if (player.alive) {
        leaves.push({
          id: sessionId,
          x: pose.x + pose.facing * LEAF_OFFSET_X,
          y: pose.y + LEAF_HEIGHT,
          full: player.drops >= LEAF_CAPACITY,
          mine: isMe,
        });
      }
    }

    for (const [sessionId, view] of this.ants) {
      if (!state.players.has(sessionId)) {
        view.destroy();
        this.ants.delete(sessionId);
        this.lastSeen.delete(sessionId);
      }
    }
    return leaves;
  }

  /** Pours, drownings and a full leaf: the moments worth an animation, a flash or a sound. */
  private noticeChanges(
    sessionId: string,
    isMe: boolean,
    player: { poured: number; drops: number; alive: boolean; ant: number },
    view: AntView,
    pose: AntPose,
  ): void {
    const before = this.lastSeen.get(sessionId);
    this.lastSeen.set(sessionId, {
      poured: player.poured,
      drops: player.drops,
      alive: player.alive,
    });
    if (!before) return;

    if (player.poured > before.poured) {
      view.playPour();
      this.popup(`+${before.drops}`, pose.x, pose.y + 1.2, antColor(player.ant));
      if (isMe) {
        this.onEvent('pour');
      } else {
        // Your partner just saved some water: a short flash in their colour.
        this.flashScreen(antColor(player.ant), 0.25);
        this.onEvent('partnerPour');
      }
    }
    if (before.alive && !player.alive) {
      this.shake(16);
      this.flashScreen(0x2050a0, 0.35);
      this.onEvent('drowned');
    }
  }

  /** Shakes the anthill. Stronger shakes win over weaker ones. */
  shake(pixels: number): void {
    this.shakeAmount = Math.max(this.shakeAmount, pixels);
  }

  private flashScreen(color: number, alpha: number): void {
    this.flash.tint = color;
    this.flash.alpha = alpha;
  }

  /** A short text that floats up and fades, e.g. "+6" after a pour. */
  private popup(text: string, x: number, y: number, color: number): void {
    const label = new Text({
      text,
      style: {
        fill: color,
        fontSize: 44,
        fontFamily: PIXEL_FONT,
        stroke: { color: COLORS.textShadow, width: 6 },
      },
    });
    label.anchor.set(0.5);
    label.position.set(toScreenX(x), toScreenY(y));
    this.popups.addChild(label);
  }

  private updateEffects(deltaSeconds: number): void {
    // Shake: a random offset that dies away over about a quarter of a second.
    this.shakeAmount *= Math.max(0, 1 - deltaSeconds * 8);
    const shake = this.shakeAmount < 0.5 ? 0 : this.shakeAmount;
    this.world.position.set((Math.random() - 0.5) * shake, (Math.random() - 0.5) * shake);

    this.flash.alpha = Math.max(0, this.flash.alpha - deltaSeconds * 1.5);

    for (const label of [...this.popups.children]) {
      label.y -= 60 * deltaSeconds;
      label.alpha -= deltaSeconds * 1.2;
      if (label.alpha <= 0) label.destroy();
    }
  }
}

export function formatClock(seconds: number): string {
  const whole = Math.floor(seconds);
  const minutes = Math.floor(whole / 60);
  return `${String(minutes).padStart(2, '0')}:${String(whole % 60).padStart(2, '0')}`;
}
