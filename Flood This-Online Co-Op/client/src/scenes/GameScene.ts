import { Callbacks } from '@colyseus/sdk';
import { Messages, TICK_RATE, type PlayerState } from '@flood/shared';
import { InputController } from '../input/InputController';
import type { FloodRoomConnection } from '../net/GameConnection';
import { OwnAntPredictor } from '../net/Prediction';
import { INTERPOLATION_DELAY_MS, SnapshotBuffer } from '../net/Snapshots';
import { GameView, formatClock } from '../render/GameView';
import { el, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

const STEP_MS = 1000 / TICK_RATE;
/** After a long pause (tab in the background), don't try to catch up more than this. */
const MAX_CATCH_UP_MS = 250;

/**
 * The round. Pixi draws the synced state every frame; inputs go to the
 * server as messages. Nothing here decides game outcomes: the client only
 * shows what the server says happened.
 *
 * Two clocks run here:
 * - a fixed step at the server's tick rate, which samples input, sends it,
 *   and predicts your own ant (see OwnAntPredictor);
 * - the display's frame rate (usually 60 Hz), which draws everything
 *   smoothly in between.
 */
export function createGameScene(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const view = new GameView();
  ctx.stage.world.addChild(view);
  ctx.stage.background.visible = false;

  const input = new InputController();
  const predictor = new OwnAntPredictor((message) => {
    room.send(Messages.input, message);
  }, STEP_MS / 1000);
  const snapshots = new SnapshotBuffer();
  let lastUpdateTime = performance.now();

  // Every server update: correct the prediction and remember positions.
  const onStateChange = (): void => {
    lastUpdateTime = performance.now();
    snapshots.record(room.state, lastUpdateTime);
    const me = room.state.players.get(room.sessionId);
    if (me) predictor.reconcile(me);
  };
  room.onStateChange(onStateChange);
  onStateChange();

  let stepClock = 0;
  const onFrame = (ticker: { deltaMS: number }): void => {
    const now = performance.now();

    // Fixed steps: as many as the time since the last frame covers.
    if (room.state.phase === 'playing') {
      stepClock = Math.min(stepClock + ticker.deltaMS, MAX_CATCH_UP_MS);
      while (stepClock >= STEP_MS) {
        predictor.step(input.sample());
        stepClock -= STEP_MS;
      }
    }

    const alpha = stepClock / STEP_MS;
    view.update(room.state, room.sessionId, now, {
      antPose: (sessionId) =>
        sessionId === room.sessionId
          ? predictor.pose(alpha, ticker.deltaMS / 1000)
          : snapshots.pose(sessionId, now - INTERPOLATION_DELAY_MS),
      // Line drops up with the predicted ant: the time since the last update,
      // plus how many steps the prediction is ahead of the server.
      dropLeadSeconds: (now - lastUpdateTime + predictor.stepsAhead * STEP_MS) / 1000,
    });
  };
  ctx.stage.ticker.add(onFrame);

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
      room.onStateChange.remove(onStateChange);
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
