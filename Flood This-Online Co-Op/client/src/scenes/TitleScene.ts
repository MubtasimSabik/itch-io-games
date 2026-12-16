import { describeConnectionError } from '../net/errors';
import { createJoinScene } from './JoinScene';
import { createLobbyScene } from './LobbyScene';
import { WAKING_UP, el, type Scene, type SceneContext } from './scene';

/** First screen: Host Game or Join Game. `message` shows an error from a previous screen. */
export function createTitleScene(ctx: SceneContext, message = ''): Scene {
  const hostButton = el('button', { type: 'button' }, 'Host Game');
  const joinButton = el('button', { type: 'button', className: 'secondary' }, 'Join Game');
  const error = el('p', { className: 'error', role: 'alert' }, message);
  const waiting = el('p', { className: 'hint', role: 'status' });

  hostButton.addEventListener('click', () => {
    hostButton.disabled = true;
    joinButton.disabled = true;
    hostButton.textContent = 'Creating room…';
    error.textContent = '';
    if (!ctx.connection.awake) waiting.textContent = WAKING_UP;

    ctx.connection.host().then(
      (room) => {
        ctx.show(createLobbyScene(ctx, room));
      },
      (err: unknown) => {
        waiting.textContent = '';
        error.textContent = describeConnectionError(err);
        hostButton.disabled = false;
        joinButton.disabled = false;
        hostButton.textContent = 'Host Game';
      },
    );
  });

  joinButton.addEventListener('click', () => {
    ctx.show(createJoinScene(ctx));
  });

  const element = el(
    'div',
    { className: 'scene' },
    // The poster behind shows the title; the panel only needs the tagline.
    el('p', { className: 'tagline' }, 'Working together for survival.'),
    hostButton,
    joinButton,
    waiting,
    error,
  );

  return { element };
}
