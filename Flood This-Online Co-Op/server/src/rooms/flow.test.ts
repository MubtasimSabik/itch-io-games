import { describe, expect, it } from 'vitest';
import { applyFlowEvent, createFlow, type Flow, type FlowEvent } from './flow';

/** Applies events in order and returns the final flow. */
function run(...events: FlowEvent[]): Flow {
  return events.reduce((flow, event) => applyFlowEvent(flow, event).flow, createFlow());
}

const tick = (dt: number, gameOver = false): FlowEvent => ({ type: 'tick', dt, gameOver });
const ready: FlowEvent = { type: 'bothReady' };
const dropped: FlowEvent = { type: 'dropped' };
const reconnected: FlowEvent = { type: 'reconnected' };
const left: FlowEvent = { type: 'left' };

describe('room flow', () => {
  it('starts in the lobby', () => {
    expect(createFlow().phase).toBe('lobby');
  });

  it('counts down for 3 s once both are ready, then plays', () => {
    const result = applyFlowEvent(createFlow(), ready);
    expect(result.flow.phase).toBe('countdown');
    expect(result.startNewGame).toBe(true);
    expect(run(ready, tick(2.9)).phase).toBe('countdown');
    expect(run(ready, tick(3)).phase).toBe('playing');
  });

  it('ends the round when everyone has drowned, and Play again starts a new one', () => {
    const over = run(ready, tick(3), tick(0.05, true));
    expect(over.phase).toBe('over');
    const again = applyFlowEvent(over, ready);
    expect(again.flow.phase).toBe('countdown');
    expect(again.startNewGame).toBe(true);
  });

  it('pauses when a player drops mid-round', () => {
    const paused = run(ready, tick(3), dropped);
    expect(paused.phase).toBe('paused');
    expect(paused.pauseLeft).toBe(20);
    expect(run(ready, tick(3), dropped, tick(5)).pauseLeft).toBe(15);
  });

  it('resumes the same round with a countdown when they come back', () => {
    const result = applyFlowEvent(run(ready, tick(3), dropped), reconnected);
    expect(result.flow.phase).toBe('countdown');
    expect(result.flow.resuming).toBe(true);
    expect(result.startNewGame).toBe(false);
    expect(run(ready, tick(3), dropped, reconnected, tick(3)).phase).toBe('playing');
  });

  it('ends the round if the dropped player never comes back', () => {
    expect(run(ready, tick(3), dropped, left).phase).toBe('over');
  });

  it('pauses again if a player drops during the resume countdown', () => {
    expect(run(ready, tick(3), dropped, reconnected, dropped).phase).toBe('paused');
  });

  it('ends the round if a player leaves during the resume countdown', () => {
    expect(run(ready, tick(3), dropped, reconnected, left).phase).toBe('over');
  });

  it('cancels a new-round countdown if a player drops or leaves', () => {
    expect(run(ready, dropped).phase).toBe('lobby');
    expect(run(ready, left).phase).toBe('lobby');
  });

  it('ignores drops in the lobby and after game over', () => {
    expect(run(dropped).phase).toBe('lobby');
    expect(run(ready, tick(3), tick(0.05, true), dropped).phase).toBe('over');
  });

  it('ignores Ready while a round is running', () => {
    const result = applyFlowEvent(run(ready, tick(3)), ready);
    expect(result.flow.phase).toBe('playing');
    expect(result.startNewGame).toBe(false);
  });
});
