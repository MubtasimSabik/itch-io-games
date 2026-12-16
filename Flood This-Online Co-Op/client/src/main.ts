import { Application, Container, Graphics } from 'pixi.js';
import { audio } from './audio/Audio';
import { createCornerButtons } from './scenes/cornerButtons';
import { GameConnection } from './net/GameConnection';
import { readInviteCode } from './net/invite';
import { DESIGN_HEIGHT, DESIGN_WIDTH, computeLetterbox } from './render/layout';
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
  // Clip to the game area, so nothing (like a drifting cloud) shows in the
  // letterbox bars. An axis-aligned rectangle mask is cheap: the GPU just
  // limits drawing to that rectangle.
  const frame = new Graphics().rect(0, 0, DESIGN_WIDTH, DESIGN_HEIGHT).fill(0xffffff);
  world.addChild(frame);
  world.mask = frame;

  // Art, the menu backdrop and the original's pixel font, before the first screen.
  const [background] = await Promise.all([TitleBackground.load(), loadArt(), loadFont()]);
  world.addChild(background);

  // Music downloads in the background; it starts on the first tap.
  void audio.load();
  // Browsers only allow sound after a user gesture. Any tap or key counts,
  // including the plan's "unlock on the Ready tap".
  for (const type of ['pointerup', 'touchend', 'keydown']) {
    window.addEventListener(type, () => {
      audio.unlock();
    });
  }
  const corner = createCornerButtons();
  document.body.appendChild(corner);

  // Scale and centre the world, and put the HTML menu layer over the same area.
  // Phones with notches and rounded corners report "safe area" insets in CSS.
  // A hidden probe element turns them into pixels we can read.
  const safeArea = document.createElement('div');
  safeArea.style.cssText =
    'position:fixed;visibility:hidden;pointer-events:none;padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)';
  document.body.appendChild(safeArea);

  // No long-press menus: a thumb resting on a control would otherwise open one.
  window.addEventListener('contextmenu', (event) => {
    event.preventDefault();
  });

  function layout(): void {
    const inset = getComputedStyle(safeArea);
    const top = parseFloat(inset.paddingTop) || 0;
    const right = parseFloat(inset.paddingRight) || 0;
    const bottom = parseFloat(inset.paddingBottom) || 0;
    const left = parseFloat(inset.paddingLeft) || 0;
    // Fit the game inside the safe area, then shift it there.
    const box = computeLetterbox(
      window.innerWidth - left - right,
      window.innerHeight - top - bottom,
    );
    box.x += left;
    box.y += top;
    world.scale.set(box.scale);
    world.position.set(box.x, box.y);

    uiElement.style.left = `${box.x}px`;
    uiElement.style.top = `${box.y}px`;
    uiElement.style.width = `${box.width}px`;
    uiElement.style.height = `${box.height}px`;
    uiElement.style.setProperty('--scale', String(box.scale));
    // Mute and fullscreen sit in the game area's top-right corner.
    corner.style.left = `${box.x + box.width}px`;
    corner.style.top = `${box.y}px`;
    corner.style.setProperty('--scale', String(box.scale));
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

  // Start waking the game server now (free hosting sleeps when idle), so it's
  // usually awake by the time someone taps Host or Join.
  ctx.connection.wake().catch(() => undefined);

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
