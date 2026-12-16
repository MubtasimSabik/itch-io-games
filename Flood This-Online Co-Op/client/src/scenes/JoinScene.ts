import { ROOM_CODE_LENGTH, isValidRoomCode, normalizeRoomCode } from '@flood/shared';
import { describeConnectionError } from '../net/errors';
import { createLobbyScene } from './LobbyScene';
import { WAKING_UP, el, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

/** Type a room code (or arrive with one from an invite link) and join. */
export function createJoinScene(ctx: SceneContext, prefilledCode = ''): Scene {
  const input = el('input', {
    type: 'text',
    value: prefilledCode,
    maxLength: ROOM_CODE_LENGTH,
    className: 'readable',
    placeholder: '0000',
    autocomplete: 'off',
    spellcheck: false,
    // Phones show the number pad.
    inputMode: 'numeric',
    pattern: '[0-9]*',
    ariaLabel: 'Room code',
  });
  const joinButton = el('button', { type: 'submit' }, 'Join');
  const backButton = el('button', { type: 'button', className: 'secondary' }, 'Back');
  const error = el('p', { className: 'error', role: 'alert' });
  const waiting = el('p', { className: 'hint', role: 'status' });

  // A <form>, so the keyboard's Enter/Go key submits.
  const form = el(
    'form',
    { className: 'scene' },
    el('h1', {}, 'Join Game'),
    el('p', { className: 'hint' }, 'Enter the 4-character code from your partner.'),
    input,
    joinButton,
    backButton,
    waiting,
    error,
  );

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    const code = normalizeRoomCode(input.value);
    if (!isValidRoomCode(code)) {
      error.textContent = `Room codes are ${ROOM_CODE_LENGTH} digits.`;
      return;
    }

    joinButton.disabled = true;
    joinButton.textContent = 'Joining…';
    error.textContent = '';
    if (!ctx.connection.awake) waiting.textContent = WAKING_UP;

    ctx.connection.join(code).then(
      (room) => {
        ctx.show(createLobbyScene(ctx, room));
      },
      (err: unknown) => {
        waiting.textContent = '';
        error.textContent = describeConnectionError(err, code);
        joinButton.disabled = false;
        joinButton.textContent = 'Join';
      },
    );
  });

  backButton.addEventListener('click', () => {
    ctx.show(createTitleScene(ctx));
  });

  // Invite links arrive with the code filled in, so Join is the next tap.
  // Otherwise focus the input, which opens the keyboard on most phones.
  requestAnimationFrame(() => {
    if (prefilledCode) joinButton.focus();
    else input.focus();
  });

  return { element: form };
}
