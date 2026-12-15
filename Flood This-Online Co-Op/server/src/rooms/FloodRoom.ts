import { Room, type Client } from 'colyseus';
import {
  DropView,
  FloodState,
  MAX_PLAYERS,
  Messages,
  NO_INPUT,
  PlayerState,
  TICK_RATE,
  createGame,
  generateUniqueRoomCode,
  isMoveMessage,
  isRaining,
  stepGame,
  type AntInput,
  type GameState,
} from '@flood/shared';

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
 */
export class FloodRoom extends Room<{ state: FloodState }> {
  override maxClients = MAX_PLAYERS;
  override state = new FloodState();

  /** The rules' state while a round is running. The synced `state` is a copy of it. */
  private game: GameState | null = null;
  /** Latest input per player, indexed by slot - 1. */
  private playerInputs: AntInput[] = [{ ...NO_INPUT }, { ...NO_INPUT }];

  override async onCreate(): Promise<void> {
    // The 4-character code IS the room ID, so joining by code is just
    // client.joinById(code). Colyseus only allows setting roomId in onCreate.
    const taken = new Set(await this.presence.smembers(ROOM_CODES_KEY));
    this.roomId = generateUniqueRoomCode(taken);
    await this.presence.sadd(ROOM_CODES_KEY, this.roomId);

    this.registerInputHandlers();

    // Send state updates at the tick rate (Colyseus's default is also 20 Hz,
    // but this keeps the two tied to one constant).
    this.patchRate = 1000 / TICK_RATE;
    // Fixed timestep: the rules always advance by exactly 1/TICK_RATE s,
    // however late the timer fires. Colyseus runs extra steps to catch up.
    this.setFixedTimestep((ctx) => {
      this.tick(ctx.dt);
    }, TICK_RATE);

    console.log(`[${this.roomId}] room created`);
  }

  override onJoin(client: Client): void {
    const player = new PlayerState();
    player.slot = this.firstFreeSlot();
    this.state.players.set(client.sessionId, player);
    console.log(`[${this.roomId}] player ${player.slot} joined (${client.sessionId})`);

    // M2: start as soon as both are here. M3 adds Ready buttons and a countdown.
    if (this.state.players.size === MAX_PLAYERS && this.state.phase === 'waiting') {
      this.startRound();
    }
  }

  override onLeave(client: Client): void {
    const player = this.state.players.get(client.sessionId);
    this.state.players.delete(client.sessionId);
    console.log(`[${this.roomId}] player ${player?.slot ?? '?'} left`);

    // M2: a round can't go on without both players, so it ends. M3 replaces
    // this with a pause and a 20-second reconnect window.
    if (this.state.phase === 'playing') this.state.phase = 'over';
  }

  override async onDispose(): Promise<void> {
    // Free the code so a future room can reuse it.
    await this.presence.srem(ROOM_CODES_KEY, this.roomId);
    console.log(`[${this.roomId}] room disposed`);
  }

  private startRound(): void {
    // The seed only decides where drops fall. Math.random is fine for that;
    // the rules themselves stay pure and replayable from the seed.
    this.game = createGame(Math.floor(Math.random() * 2 ** 31));
    this.playerInputs = [{ ...NO_INPUT }, { ...NO_INPUT }];
    this.state.phase = 'playing';
    this.syncState();
    console.log(`[${this.roomId}] round started`);
  }

  /**
   * Input messages only update `this.playerInputs`. Nothing moves until the next
   * tick, so both players' inputs are applied at the same moment, in order.
   */
  private registerInputHandlers(): void {
    this.onMessage(Messages.move, (client, message: unknown) => {
      const input = this.inputFor(client);
      if (input && isMoveMessage(message)) input.move = message.dir;
    });
    this.onMessage(Messages.jump, (client) => {
      const input = this.inputFor(client);
      if (input) input.jump = true;
    });
    this.onMessage(Messages.pour, (client) => {
      const input = this.inputFor(client);
      if (input) input.pour = true;
    });
  }

  private inputFor(client: Client): AntInput | undefined {
    const slot = this.state.players.get(client.sessionId)?.slot;
    return slot === undefined ? undefined : this.playerInputs[slot - 1];
  }

  private tick(dt: number): void {
    if (this.state.phase !== 'playing' || this.game === null) return;

    this.game = stepGame(this.game, this.playerInputs, dt);

    // Presses are used once. The held direction stays until the client changes it.
    for (const input of this.playerInputs) {
      input.jump = false;
      input.pour = false;
    }

    if (this.game.over) {
      this.state.phase = 'over';
      console.log(`[${this.roomId}] round over: ${this.game.clock.toFixed(1)} s`);
    }
    this.syncState();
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
}
