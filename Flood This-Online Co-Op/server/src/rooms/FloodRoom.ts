import { Room, type Client } from 'colyseus';
import {
  ANT_COUNT,
  DEFAULT_ANTS,
  DropView,
  FloodState,
  MAX_PLAYERS,
  Messages,
  PlayerState,
  RECONNECT_SECONDS,
  TICK_RATE,
  createGame,
  generateUniqueRoomCode,
  isInputMessage,
  isPickAntMessage,
  isPickLeafMessage,
  isRaining,
  isReadyMessage,
  stepGame,
  type GameState,
} from '@flood/shared';
import { applyFlowEvent, createFlow, type FlowEvent } from './flow';
import { InputQueue } from './InputQueue';

/**
 * Presence set holding every room code in use. Presence is Colyseus's shared
 * key-value store: in-memory for one process, swappable for Redis if the
 * server ever runs on several processes, and this code wouldn't change.
 */
const ROOM_CODES_KEY = 'flood:roomCodes';

/**
 * One game session for two players. Server-authoritative: clients send
 * inputs, the server runs the rules (from @flood/shared) at a fixed tick and
 * Colyseus syncs the resulting state back to both clients.
 *
 * The session's phases (lobby, countdown, playing, paused, over) are a small
 * state machine in flow.ts. This class works out when its events happen and
 * carries out what it decides.
 */
export class FloodRoom extends Room<{ state: FloodState }> {
  override maxClients = MAX_PLAYERS;
  override state = new FloodState();

  private flow = createFlow();
  /** The rules' state for the current round. The synced `state` is a copy of it. */
  private game: GameState | null = null;
  /** Each player's waiting inputs, indexed by slot - 1. */
  private readonly inputQueues = [new InputQueue(), new InputQueue()];

  override async onCreate(): Promise<void> {
    // The 4-character code IS the room ID, so joining by code is just
    // client.joinById(code). Colyseus only allows setting roomId in onCreate.
    const taken = new Set(await this.presence.smembers(ROOM_CODES_KEY));
    this.roomId = generateUniqueRoomCode(taken);
    await this.presence.sadd(ROOM_CODES_KEY, this.roomId);

    this.onMessage(Messages.input, (client, message: unknown) => {
      // Inputs only go into the player's queue. Nothing moves until the next
      // tick, which applies both players' inputs at the same moment.
      if (!isInputMessage(message)) return; // malformed: ignore
      const slot = this.state.players.get(client.sessionId)?.slot;
      if (slot !== undefined) this.inputQueues[slot - 1]?.push(message);
    });

    this.onMessage(Messages.ready, (client, message: unknown) => {
      const player = this.state.players.get(client.sessionId);
      if (!player || !isReadyMessage(message)) return;
      if (this.state.phase !== 'lobby' && this.state.phase !== 'over') return;
      player.ready = message.ready;
      if (this.everyoneReady()) this.handle({ type: 'bothReady' });
    });

    this.onMessage(Messages.pickAnt, (client, message: unknown) => {
      const player = this.state.players.get(client.sessionId);
      if (!player || !isPickAntMessage(message)) return;
      if (this.state.phase !== 'lobby' && this.state.phase !== 'over') return;
      // The two ants must look different: the partner's ant can't be picked.
      if (this.antTakenByOther(message.ant, client.sessionId)) return;
      player.ant = message.ant;
    });

    this.onMessage(Messages.pickLeaf, (client, message: unknown) => {
      const player = this.state.players.get(client.sessionId);
      if (!player || !isPickLeafMessage(message)) return;
      if (this.state.phase !== 'lobby' && this.state.phase !== 'over') return;
      player.leaf = message.leaf;
    });

    // Send state updates at the tick rate (Colyseus's default is also 20 Hz,
    // but this keeps the two tied to one constant).
    this.patchRate = 1000 / TICK_RATE;
    // Fixed timestep: everything advances by exactly 1/TICK_RATE s, however
    // late the timer fires. Colyseus runs extra steps to catch up.
    this.setFixedTimestep((ctx) => {
      this.tick(ctx.dt);
    }, TICK_RATE);

    this.log('room created');
  }

  override onJoin(client: Client): void {
    const player = new PlayerState();
    player.slot = this.firstFreeSlot();
    player.ant = this.freeAnt(DEFAULT_ANTS[player.slot - 1] ?? 1, client.sessionId);
    this.state.players.set(client.sessionId, player);
    // A fresh queue: this client numbers its inputs from 1.
    this.inputQueues[player.slot - 1] = new InputQueue();
    this.log(`player ${player.slot} joined`);
  }

  /** A connection dropped without the player leaving: hold their seat. */
  override onDrop(client: Client): void {
    const player = this.state.players.get(client.sessionId);
    if (!player) return;
    player.connected = false;
    // If they don't come back in time, Colyseus calls onLeave for them.
    // (The returned promise is handled inside Colyseus.)
    void this.allowReconnection(client, RECONNECT_SECONDS);
    this.log(`player ${player.slot} dropped, holding seat for ${RECONNECT_SECONDS} s`);
    this.handle({ type: 'dropped' });
  }

  override onReconnect(client: Client): void {
    const player = this.state.players.get(client.sessionId);
    if (!player) return;
    player.connected = true;
    // A fresh queue: inputs sent while offline are stale, and a reloaded page
    // numbers its inputs from 1 again.
    this.inputQueues[player.slot - 1] = new InputQueue();
    this.log(`player ${player.slot} reconnected`);
    if (this.everyoneConnected()) this.handle({ type: 'reconnected' });
  }

  /** Left for good: on purpose, or the reconnect window ran out. */
  override onLeave(client: Client): void {
    const player = this.state.players.get(client.sessionId);
    this.state.players.delete(client.sessionId);
    // Whoever stays has to tap Ready again for the next partner.
    this.state.players.forEach((p) => {
      p.ready = false;
    });
    this.log(`player ${player?.slot ?? '?'} left`);
    this.handle({ type: 'left' });
  }

  override async onDispose(): Promise<void> {
    // Free the code so a future room can reuse it.
    await this.presence.srem(ROOM_CODES_KEY, this.roomId);
    this.log('room disposed');
  }

  /** Feeds an event to the flow state machine and carries out the result. */
  private handle(event: FlowEvent): void {
    const before = this.flow.phase;
    const result = applyFlowEvent(this.flow, event);
    this.flow = result.flow;

    if (result.startNewGame) {
      // The seed only decides where drops fall. Math.random is fine for that;
      // the rules themselves stay pure and replayable from the seed.
      this.game = createGame(Math.floor(Math.random() * 2 ** 31));
      this.state.tick = 0;
    }

    const phase = this.flow.phase;
    if (phase !== before) {
      this.log(`${before} -> ${phase}`);
      // A new phase starts with clean inputs, so nothing pressed during the
      // countdown or a pause is applied late.
      for (const queue of this.inputQueues) queue.clear();
      if (phase === 'playing') {
        this.state.players.forEach((p) => {
          p.ready = false;
        });
      }
    }

    this.state.phase = phase;
    this.state.countdown = Math.ceil(this.flow.countdownLeft);
    this.state.pauseSecondsLeft = Math.ceil(this.flow.pauseLeft);
    this.syncState();
  }

  private tick(dt: number): void {
    if (this.flow.phase === 'playing' && this.game !== null) {
      const inputs = this.inputQueues.map((queue) => queue.takeForTick());
      this.game = stepGame(this.game, inputs, dt);
      this.state.tick++;
    }
    this.handle({ type: 'tick', dt, gameOver: this.game?.over ?? false });
  }

  private antTakenByOther(ant: number, sessionId: string): boolean {
    for (const [id, other] of this.state.players) {
      if (id !== sessionId && other.ant === ant) return true;
    }
    return false;
  }

  /** `preferred` if nobody else has it, otherwise the next free ant. */
  private freeAnt(preferred: number, sessionId: string): number {
    for (let i = 0; i < ANT_COUNT; i++) {
      const ant = ((preferred - 1 + i) % ANT_COUNT) + 1;
      if (!this.antTakenByOther(ant, sessionId)) return ant;
    }
    return preferred;
  }

  private everyoneReady(): boolean {
    const players = [...this.state.players.values()];
    return players.length === MAX_PLAYERS && players.every((p) => p.ready && p.connected);
  }

  private everyoneConnected(): boolean {
    const players = [...this.state.players.values()];
    return players.length === MAX_PLAYERS && players.every((p) => p.connected);
  }

  /** Copies the rules' state into the synced schema. Colyseus sends only what changed. */
  private syncState(): void {
    const game = this.game;
    if (game === null) return;

    this.state.players.forEach((player) => {
      const ant = game.ants[player.slot - 1];
      if (!ant) return;
      player.x = ant.x;
      player.y = ant.y;
      player.facing = ant.facing;
      player.grounded = ant.grounded;
      player.vy = ant.vy;
      player.coyoteTimer = ant.coyoteTimer;
      player.jumpBufferTimer = ant.jumpBufferTimer;
      player.ackSeq = this.inputQueues[player.slot - 1]?.ackSeq ?? 0;
      player.drops = ant.drops;
      player.air = ant.air;
      player.alive = ant.alive;
      player.caught = ant.caught;
      player.poured = ant.poured;
    });

    // Drops: add new ones, move existing ones, remove the ones that are gone.
    const liveIds = new Set<string>();
    for (const drop of game.drops) {
      const id = String(drop.id);
      liveIds.add(id);
      let view = this.state.drops.get(id);
      if (!view) {
        view = new DropView();
        this.state.drops.set(id, view);
      }
      view.x = drop.x;
      view.y = drop.y;
    }
    for (const id of [...this.state.drops.keys()]) {
      if (!liveIds.has(id)) this.state.drops.delete(id);
    }

    this.state.smallPuddles = game.water.smallPuddles;
    this.state.longPuddle = game.water.longPuddle;
    this.state.waterLayers = game.water.layers;
    this.state.raining = isRaining(game.weather);
    this.state.clock = game.clock;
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

  private log(message: string): void {
    console.log(`[${this.roomId}] ${message}`);
  }
}
