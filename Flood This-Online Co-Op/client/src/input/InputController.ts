import type { AntInput, MoveDirection } from '@flood/shared';
import { el } from '../scenes/scene';

const LEFT_KEYS = new Set(['ArrowLeft', 'KeyA']);
const RIGHT_KEYS = new Set(['ArrowRight', 'KeyD']);
const JUMP_KEYS = new Set(['Space', 'ArrowUp', 'KeyW']);
const POUR_KEYS = new Set(['KeyE', 'ArrowDown', 'KeyS', 'Enter']);

/**
 * Turns keyboard and touch into the input the game understands: a held
 * direction, plus jump and pour presses.
 *
 * Left/right are "held" inputs. Several things can hold the same direction
 * at once (the A key, the left arrow, a finger on the pad), so each direction
 * keeps a set of what's holding it. The direction only counts as released
 * when the set is empty.
 *
 * The game scene calls sample() once per fixed step. Presses are remembered
 * until then, so a quick tap between two steps is never lost.
 */
export class InputController {
  /** The on-screen buttons, to put in the page. */
  readonly controls: HTMLElement;

  private readonly leftHolders = new Set<string>();
  private readonly rightHolders = new Set<string>();
  private jumpPressed = false;
  private pourPressed = false;

  constructor() {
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
    else if (JUMP_KEYS.has(event.code) && !event.repeat) this.jumpPressed = true;
    else if (POUR_KEYS.has(event.code) && !event.repeat) this.pourPressed = true;
    else return;
    event.preventDefault(); // stop Space from scrolling or clicking a focused button
  };

  private readonly onKeyUp = (event: KeyboardEvent): void => {
    const source = `key:${event.code}`;
    this.release(this.leftHolders, source);
    this.release(this.rightHolders, source);
  };

  /** The input for this step. Clears the presses, so each one is used once. */
  sample(): AntInput {
    const left = this.leftHolders.size > 0 ? 1 : 0;
    const right = this.rightHolders.size > 0 ? 1 : 0;
    const input: AntInput = {
      move: (right - left) as MoveDirection,
      jump: this.jumpPressed,
      pour: this.pourPressed,
    };
    this.jumpPressed = false;
    this.pourPressed = false;
    return input;
  }

  private readonly releaseAll = (): void => {
    this.leftHolders.clear();
    this.rightHolders.clear();
  };

  private hold(holders: Set<string>, source: string): void {
    holders.add(source);
  }

  private release(holders: Set<string>, source: string): void {
    holders.delete(source);
  }

  /** Left thumb: left/right pads. Right thumb: Jump and Pour. */
  private createControls(): HTMLElement {
    const leftPad = this.holdButton('◀', 'Move left', this.leftHolders);
    const rightPad = this.holdButton('▶', 'Move right', this.rightHolders);
    const jump = this.pressButton('Jump', () => {
      this.jumpPressed = true;
    });
    const pour = this.pressButton('Pour', () => {
      this.pourPressed = true;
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
