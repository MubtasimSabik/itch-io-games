import { ANT_COUNT, MAX_PLAYERS, Messages } from '@flood/shared';
import type { FloodRoomConnection } from '../net/GameConnection';
import { buildInviteLink, copyText } from '../net/invite';
import { createGameScene } from './GameScene';
import { el, isRoundPhase, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

/**
 * Waiting room. Shows the room code big enough to read across a table, an
 * invite link to send in a chat app, who's connected, and the Ready button.
 * When both players are ready, the server starts the countdown and this
 * switches to the game screen.
 */
export function createLobbyScene(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const code = room.roomId;
  const status = el('p', { className: 'status' });
  const players = el('p', { className: 'hint' });
  const copyButton = el('button', { type: 'button', className: 'secondary' }, 'Copy invite link');
  const readyButton = el('button', { type: 'button' }, 'Ready');
  const leaveButton = el('button', { type: 'button', className: 'secondary' }, 'Leave');

  // Ant picker: yours with arrows, your partner's next to it.
  const myAnt = el('img', { className: 'pixel-art', alt: 'Your ant' });
  const partnerAnt = el('img', { className: 'pixel-art', alt: "Your partner's ant" });
  const partnerLabel = el('span', {}, 'Partner');
  const previousAnt = el(
    'button',
    { type: 'button', className: 'secondary', ariaLabel: 'Previous ant' },
    '◀',
  );
  const nextAnt = el(
    'button',
    { type: 'button', className: 'secondary', ariaLabel: 'Next ant' },
    '▶',
  );
  const picker = el(
    'div',
    { className: 'ant-picker' },
    el(
      'div',
      { className: 'ant-card' },
      myAnt,
      el('span', {}, 'You'),
      el('div', { className: 'arrows' }, previousAnt, nextAnt),
    ),
    el('div', { className: 'ant-card' }, partnerAnt, partnerLabel),
  );

  /** Asks the server for the next ant in `direction`, skipping your partner's. */
  function cycleAnt(direction: 1 | -1): void {
    const me = room.state.players.get(room.sessionId);
    const partner = [...room.state.players.values()].find((p) => p !== me);
    if (!me) return;
    let ant = me.ant;
    for (let i = 0; i < ANT_COUNT; i++) {
      ant = ((ant - 1 + direction + ANT_COUNT) % ANT_COUNT) + 1;
      if (ant !== partner?.ant) break;
    }
    room.send(Messages.pickAnt, { ant });
  }
  previousAnt.addEventListener('click', () => {
    cycleAnt(-1);
  });
  nextAnt.addEventListener('click', () => {
    cycleAnt(1);
  });

  function render(): void {
    const me = room.state.players.get(room.sessionId);
    const partner = [...room.state.players.values()].find((p) => p !== me);
    const full = room.state.players.size >= MAX_PLAYERS;

    if (!full) status.textContent = 'Waiting for your partner…';
    else if (partner && !partner.connected) status.textContent = 'Your partner is reconnecting…';
    else if (me?.ready && partner?.ready) status.textContent = 'Starting…';
    else status.textContent = '2 players connected';

    const describe = (label: string, ready: boolean | undefined): string =>
      `${label}: ${ready ? 'ready ✓' : 'not ready'}`;
    players.textContent = full
      ? `${describe(`You (Player ${me?.slot ?? '?'})`, me?.ready)} · ${describe('Partner', partner?.ready)}`
      : `You are Player ${me?.slot ?? '?'}`;

    readyButton.disabled = !full;
    readyButton.textContent = me?.ready ? 'Not ready' : 'Ready';

    if (me?.ant) setImage(myAnt, antImage(me.ant));
    partnerAnt.style.visibility = partner?.ant ? 'visible' : 'hidden';
    if (partner?.ant) setImage(partnerAnt, antImage(partner.ant));
    partnerLabel.textContent = partner ? 'Partner' : 'Waiting…';
  }

  // Re-render on every state update (20 a second): it only sets a few texts.
  const onStateChange = (): void => {
    if (isRoundPhase(room.state.phase)) {
      ctx.show(createGameScene(ctx, room));
      return;
    }
    render();
  };
  room.onStateChange(onStateChange);
  render();

  readyButton.addEventListener('click', () => {
    const me = room.state.players.get(room.sessionId);
    room.send(Messages.ready, { ready: !me?.ready });
  });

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
    void ctx.connection.leave(room).finally(() => {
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
    picker,
    players,
    readyButton,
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
      room.onStateChange.remove(onStateChange);
      room.onLeave.remove(onLeave);
    },
  };
}

function antImage(ant: number): string {
  return `${import.meta.env.BASE_URL}art/ui/ant${ant}.png`;
}

/** Only touches the DOM when the picture changes (render runs 20 times a second). */
function setImage(img: HTMLImageElement, src: string): void {
  if (img.getAttribute('src') !== src) img.setAttribute('src', src);
}
