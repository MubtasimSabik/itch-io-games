import type { MoveDirection } from '@flood/shared';
import { el } from '../scenes/scene';

/** Where inputs go. The game scene wires these to room.send(). */
export interface InputSink {
  move: (dir: MoveDirection) => void;
  jump: () => void;
  pour: () => void;
}

const LEFT_KEYS = new Set(['ArrowLeft', 'KeyA']);
const RIGHT_KEYS = new Set(['ArrowRight', 'KeyD']);
const JUMP_KEYS = new Set(['Space', 'ArrowUp', 'KeyW']);
const POUR_KEYS = new Set(['KeyE', 'ArrowDown', 'KeyS', 'Enter']);

/**
 * Turns keyboard and touch into the three inputs the server understands.
 *
 * Left/right are "held" inputs. Several things can hold the same direction
 * at once (the A key, the left arrow, a finger on the pad), so each direction
 * keeps a set of what's holding it. The direction only counts as released
 * when the set is empty. `move` is sent only when the overall direction
 * changes, not on every key event.
 */
export class InputController {
  /** The on-screen buttons, to put in the page. */
  readonly controls: HTMLElement;

  private readonly leftHolders = new Set<string>();
  private readonly rightHolders = new Set<string>();
  private lastDirection: MoveDirection = 0;

  constructor(private readonly sink: InputSink) {
    this.controls = this.createControls();
    window.addEventListener('keydown', this.onKeyDown);
    window.addEventListener('keyup', this.onKeyUp);
    // Switching tabs or apps swallows the key-up, so let go of everything.
    window.addEventListener('blur', this.releaseAll);
  }

  dispose(): void {
    window.removeEventListener('keydown', this.onKeyDown);
    window.removeEventListener('keyup', this.onKeyUp);
    window.removeEventListener('blur', this.releaseAll);
    this.releaseAll();
  }

  private readonly onKeyDown = (event: KeyboardEvent): void => {
    const source = `key:${event.code}`;
    if (LEFT_KEYS.has(event.code)) this.hold(this.leftHolders, source);
    else if (RIGHT_KEYS.has(event.code)) this.hold(this.rightHolders, source);
    // Holding a key repeats keydown; a jump or pour should happen once per press.
    else if (JUMP_KEYS.has(event.code) && !event.repeat) this.sink.jump();
    else if (POUR_KEYS.has(event.code) && !event.repeat) this.sink.pour();
    else return;
    event.preventDefault(); // stop Space from scrolling or clicking a focused button
  };

  private readonly onKeyUp = (event: KeyboardEvent): void => {
    const source = `key:${event.code}`;
    this.release(this.leftHolders, source);
    this.release(this.rightHolders, source);
  };

  private readonly releaseAll = (): void => {
    this.leftHolders.clear();
    this.rightHolders.clear();
    this.sendDirection();
  };

  private hold(holders: Set<string>, source: string): void {
    holders.add(source);
    this.sendDirection();
  }

  private release(holders: Set<string>, source: string): void {
    if (holders.delete(source)) this.sendDirection();
  }

  private sendDirection(): void {
    const left = this.leftHolders.size > 0 ? 1 : 0;
    const right = this.rightHolders.size > 0 ? 1 : 0;
    const direction = (right - left) as MoveDirection;
    if (direction === this.lastDirection) return;
    this.lastDirection = direction;
    this.sink.move(direction);
  }

  /** Left thumb: left/right pads. Right thumb: Jump and Pour. */
  private createControls(): HTMLElement {
    const leftPad = this.holdButton('◀', 'Move left', this.leftHolders);
    const rightPad = this.holdButton('▶', 'Move right', this.rightHolders);
    const jump = this.pressButton('Jump', () => {
      this.sink.jump();
    });
    const pour = this.pressButton('Pour', () => {
      this.sink.pour();
    });
    return el(
      'div',
      { className: 'controls' },
      el('div', { className: 'control-group' }, leftPad, rightPad),
      el('div', { className: 'control-group' }, pour, jump),
    );
  }

  /**
   * A button that holds a direction while a finger is on it. Pointer events
   * cover touch, mouse and pen, and each finger has its own pointerId, so
   * one thumb can hold Left while the other taps Jump.
   */
  private holdButton(label: string, ariaLabel: string, holders: Set<string>): HTMLButtonElement {
    const button = el('button', { type: 'button', className: 'pad', ariaLabel }, label);
    button.addEventListener('pointerdown', (event) => {
      event.preventDefault();
      this.hold(holders, `pointer:${event.pointerId}`);
    });
    const up = (event: PointerEvent): void => {
      this.release(holders, `pointer:${event.pointerId}`);
    };
    button.addEventListener('pointerup', up);
    button.addEventListener('pointercancel', up);
    // Sliding the thumb off the pad lets go, so a direction can't get stuck.
    button.addEventListener('pointerleave', up);
    return button;
  }

  /** A button that fires once per press, on touch down (not on release, which feels late). */
  private pressButton(label: string, onPress: () => void): HTMLButtonElement {
    const button = el('button', { type: 'button', className: 'pad action' }, label);
    button.addEventListener('pointerdown', (event) => {
      event.preventDefault();
      onPress();
    });
    return button;
  }
}
