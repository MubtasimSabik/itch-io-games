/** Placeholder colours for M2. The final palette comes in M4. */
export const COLORS = {
  skyCalm: 0x7ec8e3,
  skyRain: 0x4a6378,
  dirt: 0x6b4a2f,
  dirtDark: 0x4e3420,
  platform: 0x9c6b3f,
  flower: 0xff6fb5,
  flowerCentre: 0xffd23f,
  water: 0x2f80c8,
  drop: 0x9fd8ff,
  leaf: 0x55b84a,
  leafFull: 0xd6f35a,
  dead: 0x8a8a8a,
  text: 0xffffff,
} as const;

/** Each player's colour identity, indexed by slot - 1. */
export const PLAYER_COLORS = [0xff9f1c, 0x2ec4b6] as const;

export function playerColor(slot: number): number {
  return PLAYER_COLORS[slot - 1] ?? 0xffffff;
}
