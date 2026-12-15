import { Callbacks } from '@colyseus/sdk';
import { MAX_PLAYERS } from '@flood/shared';
import type { FloodRoomConnection } from '../net/GameConnection';
import { buildInviteLink, copyText } from '../net/invite';
import { createGameScene } from './GameScene';
import { el, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

/**
 * Waiting room. Shows the room code big enough to read across a table, an
 * invite link to send in a chat app, and who's connected.
 */
export function createLobbyScene(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const code = room.roomId;
  const status = el('p', { className: 'status' });
  const you = el('p', { className: 'hint' });
  const copyButton = el('button', { type: 'button' }, 'Copy invite link');
  const leaveButton = el('button', { type: 'button', className: 'secondary' }, 'Leave');

  function render(): void {
    const count = room.state.players.size;
    status.textContent =
      count >= MAX_PLAYERS ? `${count} players connected` : 'Waiting for your partner…';
    const me = room.state.players.get(room.sessionId);
    you.textContent = me ? `You are Player ${me.slot}` : '';
  }

  // Re-render whenever a player joins or leaves. `true` = also run for
  // players already in the room, so the joiner sees the host straight away.
  const callbacks = Callbacks.get(room);
  const unsubscribers = [
    callbacks.onAdd('players', render, true),
    callbacks.onRemove('players', render),
    // The server starts the round when both players are in.
    callbacks.listen('phase', (phase) => {
      if (phase === 'playing') ctx.show(createGameScene(ctx, room));
    }),
  ];
  render();

  copyButton.addEventListener('click', () => {
    void copyText(buildInviteLink(code)).then((copied) => {
      copyButton.textContent = copied ? 'Link copied!' : 'Copy failed: share the code';
      setTimeout(() => (copyButton.textContent = 'Copy invite link'), 2000);
    });
  });

  // The server or network ended the connection (after the SDK's own
  // automatic reconnect attempts gave up).
  let leaving = false;
  const onLeave = (): void => {
    if (!leaving) ctx.show(createTitleScene(ctx, 'Lost connection to the game.'));
  };
  room.onLeave(onLeave);

  leaveButton.addEventListener('click', () => {
    leaving = true;
    leaveButton.disabled = true;
    void room.leave().finally(() => {
      ctx.show(createTitleScene(ctx));
    });
  });

  const element = el(
    'div',
    { className: 'scene' },
    el('p', { className: 'hint' }, 'Room code'),
    el('p', { className: 'room-code' }, code),
    copyButton,
    status,
    you,
    el(
      'p',
      { className: 'hint' },
      'Catch the rain on your leaf and pour it out at a flower. Every missed drop floods the anthill.',
    ),
    leaveButton,
  );

  return {
    element,
    dispose: () => {
      unsubscribers.forEach((unsubscribe) => {
        unsubscribe();
      });
      room.onLeave.remove(onLeave);
    },
  };
}
