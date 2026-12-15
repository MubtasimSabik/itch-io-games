import type { GameConnection } from '../net/GameConnection';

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
  show: (scene: Scene) => void;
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
