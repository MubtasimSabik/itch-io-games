import { Application, Container } from 'pixi.js';
import { GameConnection } from './net/GameConnection';
import { readInviteCode } from './net/invite';
import { computeLetterbox } from './render/layout';
import { loadArt } from './render/art/art';
import { COLORS } from './render/palette';
import { TitleBackground } from './render/TitleBackground';
import { sceneForRoom } from './scenes/GameScene';
import { createJoinScene } from './scenes/JoinScene';
import { SceneManager, type SceneContext } from './scenes/scene';
import { createTitleScene } from './scenes/TitleScene';
import './style.css';

function getElement(id: string): HTMLElement {
  const element = document.getElementById(id);
  if (!element) throw new Error(`Missing #${id} in index.html`);
  return element;
}

/**
 * Loads the pixel font before anything draws text: Pixi renders text into a
 * texture once, so a font that arrives later wouldn't show until the text changes.
 */
async function loadFont(): Promise<void> {
  const font = new FontFace('PixelGame', `url(${import.meta.env.BASE_URL}fonts/PixelGame.otf)`);
  document.fonts.add(await font.load());
}

async function start(): Promise<void> {
  const gameElement = getElement('game');
  const uiElement = getElement('ui');

  // The canvas fills the window; the letterboxed game area is drawn inside it.
  const app = new Application();
  await app.init({
    resizeTo: window,
    background: COLORS.soil,
    antialias: true,
    // Render at the screen's real pixel density so it's sharp on phones,
    // capped at 2 because 3x screens cost a lot of fill rate for little gain.
    resolution: Math.min(window.devicePixelRatio, 2),
    autoDensity: true,
  });
  gameElement.appendChild(app.canvas);

  // Everything in `world` is in design pixels (720x1280).
  const world = new Container();
  app.stage.addChild(world);

  // Art, the menu backdrop and the original's pixel font, before the first screen.
  const [background] = await Promise.all([TitleBackground.load(), loadArt(), loadFont()]);
  world.addChild(background);

  // Scale and centre the world, and put the HTML menu layer over the same area.
  function layout(): void {
    const box = computeLetterbox(window.innerWidth, window.innerHeight);
    world.scale.set(box.scale);
    world.position.set(box.x, box.y);

    uiElement.style.left = `${box.x}px`;
    uiElement.style.top = `${box.y}px`;
    uiElement.style.width = `${box.width}px`;
    uiElement.style.height = `${box.height}px`;
    uiElement.style.setProperty('--scale', String(box.scale));
  }
  window.addEventListener('resize', layout);
  layout();

  const scenes = new SceneManager(uiElement);
  const ctx: SceneContext = {
    connection: new GameConnection(),
    stage: { world, background, ticker: app.ticker },
    show: (scene) => {
      scenes.show(scene);
    },
  };

  // Was this tab in a game before the page reloaded (mobile browsers do that
  // to background tabs)? Then rejoin the same seat.
  const restored = await ctx.connection.restore();
  if (restored) {
    ctx.show(sceneForRoom(ctx, restored));
    return;
  }

  // Opened from an invite link? Go straight to Join with the code filled in.
  const inviteCode = readInviteCode();
  ctx.show(inviteCode ? createJoinScene(ctx, inviteCode) : createTitleScene(ctx));
}

start().catch((error: unknown) => {
  console.error(error);
  document.body.textContent = 'Sorry, the game failed to start. Please reload the page.';
});
