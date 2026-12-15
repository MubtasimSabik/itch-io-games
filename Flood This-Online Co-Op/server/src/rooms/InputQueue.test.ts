import { describe, expect, it } from 'vitest';
import type { InputMessage } from '@flood/shared';
import { InputQueue } from './InputQueue';

function input(seq: number, move: -1 | 0 | 1 = 0, jump = false): InputMessage {
  return { seq, move, jump, pour: false };
}

describe('InputQueue', () => {
  it('applies one input per tick, in order, and acks it', () => {
    const queue = new InputQueue();
    queue.push(input(1, 1));
    queue.push(input(2, -1));
    expect(queue.takeForTick()).toEqual([{ move: 1, jump: false, pour: false }]);
    expect(queue.ackSeq).toBe(1);
    expect(queue.takeForTick()).toEqual([{ move: -1, jump: false, pour: false }]);
    expect(queue.ackSeq).toBe(2);
  });

  it('catches up after a late tick, but no faster than the budget allows', () => {
    const queue = new InputQueue();
    queue.takeForTick(); // nothing arrived: budget builds up
    queue.takeForTick();
    for (let seq = 1; seq <= 10; seq++) queue.push(input(seq, 1));
    // 3 ticks of budget (capped at 4): 3 steps now, then 1 per tick.
    expect(queue.takeForTick()).toHaveLength(3);
    expect(queue.takeForTick()).toHaveLength(1);
    expect(queue.takeForTick()).toHaveLength(1);
  });

  it("can't be sped up by sending inputs faster", () => {
    const queue = new InputQueue();
    let applied = 0;
    for (let tick = 0; tick < 100; tick++) {
      for (let i = 0; i < 3; i++) queue.push(input(tick * 3 + i + 1, 1));
      applied += queue.takeForTick().length;
    }
    expect(applied).toBe(100);
  });

  it('waits briefly for a late input, then stops the ant', () => {
    const queue = new InputQueue();
    queue.push(input(1, 1));
    queue.takeForTick();
    for (let i = 0; i < 5; i++) expect(queue.takeForTick()).toEqual([]);
    expect(queue.takeForTick()).toEqual([{ move: 0, jump: false, pour: false }]);
    expect(queue.ackSeq).toBe(1);
  });

  it('ignores inputs it has already seen', () => {
    const queue = new InputQueue();
    queue.push(input(1));
    queue.push(input(1));
    expect(queue.takeForTick()).toHaveLength(1);
    queue.push(input(1));
    expect(queue.takeForTick()).toEqual([]);
    expect(queue.ackSeq).toBe(1);
  });
});
