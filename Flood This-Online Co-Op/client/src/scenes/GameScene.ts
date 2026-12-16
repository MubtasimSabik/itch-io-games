import {
  MAX_PLAYERS,
  Messages,
  TICK_RATE,
  createWater,
  waterSurface,
  type PlayerState,
} from '@flood/shared';
import { audio, trackForWater } from '../audio/Audio';
import { InputController } from '../input/InputController';
import type { FloodRoomConnection } from '../net/GameConnection';
import { OwnAntPredictor } from '../net/Prediction';
import { INTERPOLATION_DELAY_MS, SnapshotBuffer } from '../net/Snapshots';
import { TickClock } from '../net/TickClock';
import { GameView, formatClock } from '../render/GameView';
import { createLobbyScene } from './LobbyScene';
import { el, isRoundPhase, type Scene, type SceneContext } from './scene';
import { createTitleScene } from './TitleScene';

const STEP_MS = 1000 / TICK_RATE;
/** After a long pause (tab in the background), don't try to catch up more than this. */
const MAX_CATCH_UP_MS = 250;

/**
 * The round, from countdown to game over and Play again. Pixi draws the
 * synced state every frame; inputs go to the server as messages. Nothing here
 * decides game outcomes: the client only shows what the server says happened.
 *
 * Two clocks run here:
 * - a fixed step at the server's tick rate, which samples input, sends it,
 *   and predicts your own ant (see OwnAntPredictor);
 * - the display's frame rate (usually 60 Hz), which draws everything
 *   smoothly in between.
 */
export function createGameScene(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const view = new GameView((event) => {
    if (event === 'caught') {
      const me = room.state.players.get(room.sessionId);
      audio.play('caught', 1 + (me?.drops ?? 0) * 0.08); // higher as the leaf fills
    } else {
      audio.play(event);
    }
  });
  ctx.stage.world.addChild(view);
  ctx.stage.background.visible = false;

  const input = new InputController();
  const predictor = new OwnAntPredictor((message) => {
    room.send(Messages.input, message);
  }, STEP_MS / 1000);
  const snapshots = new SnapshotBuffer();
  const tickClock = new TickClock();
  let lastUpdateTime = performance.now();

  /** Set when the player leaves on purpose, so it isn't shown as a lost connection. */
  let leaving = false;
  /** True while this phone's own connection is down and the SDK is reconnecting. */
  let reconnecting = false;

  // --- Overlays ---
  const message = el('div', { className: 'overlay-message' });
  const overPanel = el('div', { className: 'scene over-panel' });
  overPanel.hidden = true;
  const element = el('div', { className: 'game-ui' }, message, overPanel, input.controls);

  const playAgainButton = el('button', { type: 'button' }, 'Play again');
  playAgainButton.addEventListener('click', () => {
    const me = room.state.players.get(room.sessionId);
    room.send(Messages.ready, { ready: !me?.ready });
  });
  const newPartnerButton = el('button', { type: 'button' }, 'Find a new partner');
  newPartnerButton.addEventListener('click', () => {
    ctx.show(createLobbyScene(ctx, room));
  });
  const leaveButton = el('button', { type: 'button', className: 'secondary' }, 'Leave');
  leaveButton.addEventListener('click', () => {
    leaving = true;
    void ctx.connection.leave(room).finally(() => {
      ctx.show(createTitleScene(ctx));
    });
  });
  const againStatus = el('p', { className: 'hint' });

  function showGameOver(): void {
    const me = room.state.players.get(room.sessionId);
    const partner = [...room.state.players.values()].find((p) => p !== me);
    overPanel.replaceChildren(
      el('img', {
        className: 'pixel-art flooded',
        src: `${import.meta.env.BASE_URL}art/ui/flooded.png`,
        alt: 'You got flooded!',
      }),
      el('p', { className: 'hint' }, 'You survived'),
      el('p', { className: 'room-code' }, formatClock(room.state.clock)),
      el('p', { className: 'status' }, me ? describeStats('You', me) : ''),
      el(
        'p',
        { className: 'status' },
        partner ? describeStats('Your partner', partner) : 'Your partner left the game.',
      ),
      partner ? playAgainButton : newPartnerButton,
      againStatus,
      leaveButton,
    );
    overPanel.hidden = false;
  }

  /** Updates the overlays for the current phase. Runs on every state update. */
  function renderOverlays(): void {
    const phase = room.state.phase;
    const me = room.state.players.get(room.sessionId);
    const partner = [...room.state.players.values()].find((p) => p !== me);

    if (reconnecting) message.textContent = 'Reconnecting…';
    else if (phase === 'countdown') message.textContent = String(room.state.countdown);
    else if (phase === 'paused')
      message.textContent = `Waiting for your partner… ${room.state.pauseSecondsLeft}`;
    else message.textContent = '';
    message.hidden = message.textContent === '';

    if (phase === 'over') {
      if (overPanel.hidden) showGameOver();
      playAgainButton.textContent = me?.ready ? 'Cancel' : 'Play again';
      if (room.state.players.size < MAX_PLAYERS) againStatus.textContent = '';
      else if (me?.ready) againStatus.textContent = 'Waiting for your partner…';
      else if (partner?.ready) againStatus.textContent = 'Your partner wants to play again!';
      else againStatus.textContent = '';
    } else {
      overPanel.hidden = true;
    }
  }

  // --- Server updates ---
  let lastPhase = room.state.phase;
  let lastCountdown = room.state.countdown;
  const onStateChange = (): void => {
    lastUpdateTime = performance.now();
    snapshots.record(room.state, lastUpdateTime);

    const phase = room.state.phase;
    if (phase === 'lobby') {
      // A countdown was cancelled (partner left before it ended).
      ctx.show(createLobbyScene(ctx, room));
      return;
    }
    if (phase !== lastPhase && phase !== 'playing') {
      // Paused, counting down or over: stop predicting. Inputs the server
      // didn't apply are dropped, and prediction restarts from its state.
      predictor.reset();
    }
    // Countdown beeps: one per number, a higher one for "go".
    if (
      phase === 'countdown' &&
      room.state.countdown !== lastCountdown &&
      room.state.countdown > 0
    ) {
      audio.play('countdown');
    }
    if (phase === 'playing' && lastPhase === 'countdown') audio.play('go');
    lastCountdown = room.state.countdown;
    lastPhase = phase;

    // The music follows the water, as in the original.
    audio.playMusic(
      trackForWater(waterSurface({ ...createWater(), layers: room.state.waterLayers })),
    );

    const me = room.state.players.get(room.sessionId);
    if (me && phase === 'playing') predictor.reconcile(me);
    renderOverlays();
  };
  room.onStateChange(onStateChange);
  onStateChange();

  // The SDK reconnects by itself; show that it's happening.
  const onDrop = (): void => {
    reconnecting = true;
    predictor.reset();
    renderOverlays();
  };
  const onReconnect = (): void => {
    reconnecting = false;
    renderOverlays();
  };
  room.onDrop(onDrop);
  room.onReconnect(onReconnect);

  // Reconnecting gave up, or the server closed the room.
  const onLeave = (): void => {
    if (!leaving) ctx.show(createTitleScene(ctx, 'Lost connection to the game.'));
  };
  room.onLeave(onLeave);

  // --- Every frame ---
  let stepClock = 0;
  const onFrame = (ticker: { deltaMS: number }): void => {
    const now = performance.now();

    // Fixed steps: as many as the time since the last frame covers.
    if (room.state.phase === 'playing' && !reconnecting) {
      stepClock = Math.min(stepClock + ticker.deltaMS, MAX_CATCH_UP_MS);
      while (stepClock >= STEP_MS) {
        predictor.step(input.sample());
        stepClock -= STEP_MS;
      }
    } else {
      input.sample(); // throw away presses made while not playing
    }

    const alpha = stepClock / STEP_MS;

    // Drops line up with the predicted ant: they're drawn at the step this
    // phone is on, which is ahead of the last update by the time since it
    // arrived plus the inputs the server hasn't applied yet. Smoothed by
    // TickClock so drops fall evenly. Frozen while not playing.
    let dropLeadSeconds = 0;
    if (room.state.phase === 'playing') {
      const target = room.state.tick + (now - lastUpdateTime) / STEP_MS + predictor.stepsAhead;
      const renderTick = tickClock.advance(target, ticker.deltaMS, STEP_MS);
      dropLeadSeconds = Math.max(0, renderTick - room.state.tick) * (STEP_MS / 1000);
    } else {
      tickClock.reset();
    }

    view.update(room.state, room.sessionId, now, {
      antPose: (sessionId) =>
        sessionId === room.sessionId
          ? predictor.pose(alpha, ticker.deltaMS / 1000)
          : snapshots.pose(sessionId, now - INTERPOLATION_DELAY_MS),
      dropLeadSeconds,
    });
  };
  ctx.stage.ticker.add(onFrame);

  return {
    element,
    dispose: () => {
      room.onStateChange.remove(onStateChange);
      room.onDrop.remove(onDrop);
      room.onReconnect.remove(onReconnect);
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

/** Which scene a room belongs in right now. Used when a reloaded tab rejoins. */
export function sceneForRoom(ctx: SceneContext, room: FloodRoomConnection): Scene {
  const phase = room.state.phase;
  return isRoundPhase(phase) || phase === 'over'
    ? createGameScene(ctx, room)
    : createLobbyScene(ctx, room);
}
