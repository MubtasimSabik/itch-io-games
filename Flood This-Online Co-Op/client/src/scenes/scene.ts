import type { Container, Ticker } from 'pixi.js';
import type { GameConnection } from '../net/GameConnection';

/** The Pixi side, for scenes that draw (the game). */
export interface Stage {
  /** Container in design pixels (720x1280), already letterboxed. */
  world: Container;
  /** The menus' animated backdrop; the game hides it. */
  background: Container;
  ticker: Ticker;
}

/**
 * A scene is one screen of the game (Title, Join, Lobby, and later Game and
 * Game Over). In M1 every scene is an HTML panel shown over the Pixi canvas.
 */
export interface Scene {
  /** The panel to show. */
  element: HTMLElement;
  /** Called when the scene is replaced: remove listeners, timers, etc. */
  dispose?: () => void;
}

/** What every scene gets: the connection, and a way to switch scenes. */
export interface SceneContext {
  connection: GameConnection;
  stage: Stage;
  show: (scene: Scene) => void;
}

/**
 * Shown while the server wakes up. On the free hosting plan it sleeps after
 * 15 idle minutes, and the first player then waits about a minute.
 */
export const WAKING_UP = 'Waking up the game server. This can take up to a minute…';

/** Phases where the game screen is shown; otherwise it's the lobby (or the game-over panel). */
export function isRoundPhase(phase: string): boolean {
  return phase === 'countdown' || phase === 'playing' || phase === 'paused';
}

/** Shows one scene at a time inside a container element. */
export class SceneManager {
  private current: Scene | null = null;

  constructor(private readonly container: HTMLElement) {}

  show(scene: Scene): void {
    this.current?.dispose?.();
    this.container.replaceChildren(scene.element);
    this.current = scene;
  }
}

/**
 * Tiny helper for building HTML: el('button', { className: 'secondary' }, 'Back').
 * Avoids innerHTML, so text from the network can never be injected as HTML.
 */
export function el<K extends keyof HTMLElementTagNameMap>(
  tag: K,
  props: Partial<HTMLElementTagNameMap[K]> = {},
  ...children: (Node | string)[]
): HTMLElementTagNameMap[K] {
  const element = document.createElement(tag);
  Object.assign(element, props);
  element.append(...children);
  return element;
}
