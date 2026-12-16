import { audio } from '../audio/Audio';
import { el } from './scene';

/**
 * Mute and fullscreen, in the top-right corner on every screen.
 * The fullscreen button only appears where the browser supports it
 * (iPhone Safari doesn't; Android Chrome and desktop browsers do).
 */
export function createCornerButtons(): HTMLElement {
  const mute = el('button', { type: 'button', className: 'corner-button' });
  const renderMute = (): void => {
    mute.textContent = audio.muted ? '🔇' : '🔊';
    mute.ariaLabel = audio.muted ? 'Sound off. Turn sound on' : 'Sound on. Turn sound off';
  };
  mute.addEventListener('click', () => {
    audio.setMuted(!audio.muted);
    renderMute();
  });
  renderMute();

  const corner = el('div', { className: 'corner' }, mute);

  if (document.fullscreenEnabled) {
    const fullscreen = el(
      'button',
      { type: 'button', className: 'corner-button', ariaLabel: 'Fullscreen' },
      '⛶',
    );
    fullscreen.addEventListener('click', () => {
      if (document.fullscreenElement) void document.exitFullscreen();
      else void document.documentElement.requestFullscreen();
    });
    corner.prepend(fullscreen);
  }
  return corner;
}
