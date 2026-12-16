import { INVITE_QUERY_KEY, isValidRoomCode, normalizeRoomCode } from '@flood/shared';

/** The room code from an invite link (`?room=4827`), or null if there isn't a valid one. */
export function readInviteCode(): string | null {
  const raw = new URLSearchParams(window.location.search).get(INVITE_QUERY_KEY);
  if (!raw) return null;
  const code = normalizeRoomCode(raw);
  return isValidRoomCode(code) ? code : null;
}

/** This page's URL with `?room=CODE`, to send to a friend. */
export function buildInviteLink(code: string): string {
  const url = new URL(window.location.href);
  url.search = '';
  url.hash = '';
  url.searchParams.set(INVITE_QUERY_KEY, code);
  return url.toString();
}

/**
 * Copies text to the clipboard. Returns false if the browser wouldn't allow it.
 *
 * navigator.clipboard only exists on secure (https) pages, so it's missing when
 * a phone opens the dev server at http://192.168.x.x. In that case we fall back
 * to the old execCommand('copy') trick, which still works on plain http.
 */
export async function copyText(text: string): Promise<boolean> {
  if (window.isSecureContext && 'clipboard' in navigator) {
    try {
      await navigator.clipboard.writeText(text);
      return true;
    } catch {
      // Permission denied: try the fallback below.
    }
  }

  const textarea = document.createElement('textarea');
  textarea.value = text;
  textarea.setAttribute('readonly', '');
  textarea.style.position = 'fixed';
  textarea.style.opacity = '0';
  document.body.appendChild(textarea);
  textarea.select();
  // execCommand is deprecated, but it's the only copy method on http pages.
  // eslint-disable-next-line @typescript-eslint/no-deprecated
  const copied = document.execCommand('copy');
  textarea.remove();
  return copied;
}
