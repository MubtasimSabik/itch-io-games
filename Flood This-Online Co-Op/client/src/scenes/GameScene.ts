import { Callbacks } from '@colyseus/sdk';
import { Messages, type PlayerState } from '@flood/shared';
import { InputController } from '../input/InputController';
import type { FloodRoomConnection } from '../net/GameConnection';
import { GameView, formatClock } from '../render/GameView';
import { el, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

/**
 * The round. Pixi draws the synced state every frame; inputs go to the
 * server as messages. Nothing here decides game outcomes: the client only
 * shows what the server says happened.
 */
export function createGameScene(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const view = new GameView();
  ctx.stage.world.addChild(view);
  ctx.stage.background.visible = false;

  const onFrame = (): void => {
    view.update(room.state, room.sessionId, performance.now());
  };
  ctx.stage.ticker.add(onFrame);

  const input = new InputController({
    move: (dir) => {
      room.send(Messages.move, { dir });
    },
    jump: () => {
      room.send(Messages.jump);
    },
    pour: () => {
      room.send(Messages.pour);
    },
  });

  /** Set when the player leaves on purpose, so it isn't shown as a lost connection. */
  let leaving = false;

  const overPanel = el('div', { className: 'scene over-panel' });
  overPanel.hidden = true;
  const element = el('div', { className: 'game-ui' }, overPanel, input.controls);

  function showGameOver(): void {
    const me = room.state.players.get(room.sessionId);
    const partner = [...room.state.players.values()].find((p) => p !== me);
    const leaveButton = el('button', { type: 'button' }, 'Leave');
    leaveButton.addEventListener('click', () => {
      leaving = true;
      void room.leave().finally(() => {
        ctx.show(createTitleScene(ctx));
      });
    });

    overPanel.replaceChildren(
      el('h1', {}, 'Flooded!'),
      el('p', { className: 'hint' }, 'You survived'),
      el('p', { className: 'room-code' }, formatClock(room.state.clock)),
      el('p', { className: 'status' }, me ? describeStats('You', me) : ''),
      el(
        'p',
        { className: 'status' },
        partner ? describeStats('Your partner', partner) : 'Your partner left the game.',
      ),
      leaveButton,
    );
    overPanel.hidden = false;
  }

  const callbacks = Callbacks.get(room);
  const unsubscribe = callbacks.listen(
    'phase',
    (phase) => {
      if (phase === 'over') showGameOver();
    },
    true,
  );

  const onLeave = (): void => {
    if (!leaving) ctx.show(createTitleScene(ctx, 'Lost connection to the game.'));
  };
  room.onLeave(onLeave);

  return {
    element,
    dispose: () => {
      unsubscribe();
      room.onLeave.remove(onLeave);
      input.dispose();
      ctx.stage.ticker.remove(onFrame);
      view.destroy({ children: true });
      ctx.stage.background.visible = true;
    },
  };
}

function describeStats(who: string, player: PlayerState): string {
  const drops = player.caught === 1 ? 'drop' : 'drops';
  const leaves = player.poured === 1 ? 'leaf' : 'leaves';
  return `${who}: caught ${player.caught} ${drops}, poured ${player.poured} ${leaves}`;
}
