import { Room, type Client } from 'colyseus';
import { FloodState, MAX_PLAYERS, PlayerState, generateUniqueRoomCode } from '@flood/shared';

/**
 * Presence set holding every room code in use. Presence is Colyseus's shared
 * key-value store: in-memory for one process, swappable for Redis if the
 * server ever runs on several processes, and this code wouldn't change.
 */
const ROOM_CODES_KEY = 'flood:roomCodes';

export class FloodRoom extends Room<{ state: FloodState }> {
  override maxClients = MAX_PLAYERS;
  override state = new FloodState();

  override async onCreate(): Promise<void> {
    // The 4-character code IS the room ID, so joining by code is just
    // client.joinById(code). Colyseus only allows setting roomId in onCreate.
    const taken = new Set(await this.presence.smembers(ROOM_CODES_KEY));
    this.roomId = generateUniqueRoomCode(taken);
    await this.presence.sadd(ROOM_CODES_KEY, this.roomId);
    console.log(`[${this.roomId}] room created`);
  }

  override onJoin(client: Client): void {
    const player = new PlayerState();
    player.slot = this.firstFreeSlot();
    this.state.players.set(client.sessionId, player);
    console.log(`[${this.roomId}] player ${player.slot} joined (${client.sessionId})`);
  }

  override onLeave(client: Client): void {
    // M1: a leaving player is simply removed. Pausing and holding their seat
    // for a reconnect comes in M3 (onDrop + allowReconnection).
    const player = this.state.players.get(client.sessionId);
    this.state.players.delete(client.sessionId);
    console.log(`[${this.roomId}] player ${player?.slot ?? '?'} left`);
  }

  override async onDispose(): Promise<void> {
    // Free the code so a future room can reuse it.
    await this.presence.srem(ROOM_CODES_KEY, this.roomId);
    console.log(`[${this.roomId}] room disposed`);
  }

  /** Slot 1 is the host. If player 1 leaves and someone joins, they get slot 1 back. */
  private firstFreeSlot(): number {
    const used = new Set([...this.state.players.values()].map((p) => p.slot));
    for (let slot = 1; slot <= MAX_PLAYERS; slot++) {
      if (!used.has(slot)) return slot;
    }
    // Unreachable: maxClients stops a third player before onJoin.
    throw new Error('Room is full');
  }
}
