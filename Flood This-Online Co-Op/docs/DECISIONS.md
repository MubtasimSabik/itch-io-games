# Decisions

Short notes on choices that aren't obvious from the code. Newest at the bottom of each section.

## Tooling

- **npm workspaces, not pnpm.** Three packages, no exotic needs; npm ships with Node, so there's one less tool to install locally and in CI.
- **Node 26 (current LTS).** Colyseus 0.18 and Vitest 5 need Node 22+. `.nvmrc` pins CI to the same major as local.
- **TypeScript 6.0, not 7.0.** TypeScript 7 (the native rewrite) is out, but `typescript-eslint` only supports `<6.1` so far. Type-aware lint rules (e.g. catching promises nobody awaits, which matters a lot in network code) are worth more than the faster compiler. Revisit when typescript-eslint supports 7.
- **`shared/` is consumed as TypeScript source, not built.** Its `package.json` points straight at `src/index.ts`. Vite (client), tsx (server) and Vitest all compile TS on the fly, so there's no build step to forget and no stale `dist/`.
- **Server runs with `tsx`, in dev and production.** No separate compile step for the server. It costs a little startup time, which doesn't matter for a long-running game server.
- **Line endings forced to LF** (`.gitattributes`), so Prettier gives the same answer on Windows and in CI.
- **npm 11 blocks package install scripts by default.** The ones it blocked (esbuild's binary check, msgpackr's optional native speed-up) aren't needed: esbuild ships its binary as a platform package, and msgpackr falls back to pure JS.

## Networking

- **Colyseus 0.18, schema v5 with the `schema()` builder.** The builder avoids decorators, so neither tsx nor Vite needs `experimentalDecorators` / `useDefineForClassFields: false`. The client imports the same schema classes from `shared/`, so the synced state is fully typed on both sides.
- **The room code _is_ the Colyseus room ID.** Joining by code is then just `client.joinById(code)`, with no lookup table. The code is set in `onCreate` (the only place Colyseus allows it).
- **Code uniqueness via Presence.** In-use codes are kept in a Presence set (`flood:roomCodes`) and removed in `onDispose`. Presence is in-memory for one process and can be swapped for Redis if the server is ever scaled out, without changing the room code. With 10,000 codes and a handful of live rooms, a free one is found in a try or two; the retry loop is capped so a bug can't hang the server.
- **Room codes are 4 digits** (changed from letters and digits during M4 testing). Digits are quicker to read out and type on a phone's number pad, and with no letters nothing can be confused (0/O, 1/I/L). 10,000 codes is plenty for a handful of live rooms; the server picks one that's free, and the join box opens the number pad.
- **"Room full" vs "wrong code".** Colyseus returns error 522 (`MATCHMAKE_INVALID_ROOM_ID`) for both: a full room is _locked_, and locked rooms can't be joined by ID. The only difference is the message text (`is locked` vs `not found`), so `client/src/net/errors.ts` checks it. Verified against `@colyseus/core` 0.18's `MatchMaker.joinById`; re-check on a Colyseus upgrade.
- **Server URL in development** is the page's own hostname on port 2567. A phone that opens `http://192.168.x.x:5173` then talks to `http://192.168.x.x:2567` without any config. Production builds set `VITE_SERVER_URL`.

## Client

- **Menus are HTML over the canvas; the game will be Pixi.** Typing a room code needs a real `<input>` to get the phone keyboard, paste and autocorrect handling right. Buttons and text are also simpler and more accessible in HTML. No React: plain DOM is enough for four screens.
- **One design resolution, 720×1280 portrait, letterboxed.** Pixi content lives in a `world` container scaled to fit. The HTML menu layer is positioned over exactly the same box, and its font size is set in design pixels (`1em` = 40 design px), so menus and game scale together.
- **Render resolution capped at 2× device pixels.** 3× phone screens cost a lot of fill rate for little visible gain.
- **Invite link copy has an `execCommand` fallback.** `navigator.clipboard` only exists on https pages, so it's missing when testing on phones over the LAN (`http://192.168...`). itch.io is https, so production uses the modern API.

## Game rules (M2)

- **Numbers come from the Unity original,** read from its scripts, scene and prefabs and checked against the Windows build (the scene file alone gave wrong platform heights: they sit under an offset parent). See `docs/GAME_DESIGN.md`.
- **Rules are pure: `stepGame(state, inputs, dt)` returns a new state.** It copies the state and the helpers mutate the copy, which keeps the step code short without giving up purity. Randomness (where drops fall) comes from a seed stored in the state, so a round is reproducible in tests.
- **The rules use their own plain state, not the Colyseus schema.** `shared/logic` has no network code at all. After each tick the server copies the result into the schema, leaving out what clients don't draw (timers, the seed). Colyseus then sends only the fields that changed.
- **No physics engine.** The ant only needs walking, gravity, one-way platforms and walls; about 60 lines of `ant.ts` that are easy to test and explain.
- **Exact jump arc.** Gravity uses `y += vy*dt - g*dt²/2` instead of `y += vy*dt`. At 20 Hz the simple version loses ~0.1 units of jump height, and the hardest jump in the level (0.95, floor to the first platform) became impossible.
- **Swept drop catching.** At 20 Hz a drop falls 0.15 units per tick and a leaf is 0.07 thick, so drops could skip past it. A drop is caught if the stretch it fell through this tick overlaps the stretch the leaf covered.
- **Mirrored objects need full 3D transforms.** The original mirrors right-hand pieces (walls, flowers, a roof edge) by rotating them 180° around the y axis, which also mirrors their children's offsets. Reading only the z angle placed two flowers' pour zones wrongly, one of them apparently behind the wall; an earlier version of the port "moved" it to compensate. Both the exporter and the flower positions now use full quaternion maths, and a test checks every flower can be reached.
- **Drowned ants don't catch drops.** In the original, a dead ant's leaf may still catch; the port keeps it simple.

## Networking (M2)

- **Fixed timestep via `setFixedTimestep(step, TICK_RATE)`.** The rules always advance by exactly 1/20 s; Colyseus runs catch-up steps if the timer is late. The patch rate is tied to the same constant.
- **Inputs are events, applied on the next tick.** `move` carries the held direction and is sent only when it changes; `jump` and `pour` are one-off presses the server remembers until its next tick, then clears. This mirrors the original's input events, and both players' inputs land at the same moment.
- **Input messages are validated on the server** (`isMoveMessage`): anything malformed is ignored. Clients can't send positions or scores at all.
- **M2 round flow is temporary:** the round starts as soon as both players are in, and a player leaving ends it. M3 replaces this with Ready buttons, a countdown, and pausing for reconnects.

## Client (M2)

- **The bottom 220 design px are reserved for the touch controls,** and the anthill is scaled into the space above (106 px per unit instead of 128). Thumbs never cover the floor, where player 1 starts.
- **Controls are HTML buttons using pointer events.** Each finger has its own `pointerId`, so one thumb can hold Left while the other taps Jump. A direction is held while any key or finger holds it, and released when the window loses focus, so it can't get stuck.
- **The renderer draws the latest state with no smoothing yet,** so movement steps at 20 Hz. Interpolation is M3.

## Netcode (M3)

- **Own ant: client-side prediction with server reconciliation.** Without it, a press had to reach the server and come back before anything moved (50-150 ms). Now the client numbers each input, sends it, and applies it straight away with the same shared `moveAnt()`. Each update tells it the last input the server applied (`ackSeq`); it restarts from the server's ant and replays the newer inputs. Only movement is predicted; catching, pouring, air and drowning stay server decisions (`client/src/net/Prediction.ts`).
- **One input = one movement step, on both sides.** The first version applied one input per server tick and repeated the last move when an input was late. Measured against the live server, 5% of updates then needed a correction of 0.17 units or more (up to 0.55). Applying exactly the inputs that arrived, each as one step, made the prediction exact: corrections are 0 after the first update.
- **A token bucket stops speed hacks.** The server may apply several waiting inputs in one tick (to catch up after jitter), but only as many as its budget allows: one step per tick on average, at most 4 banked. Sending inputs faster doesn't move the ant faster (tested).
- **If inputs stop, the server takes over after 250 ms:** the ant stops walking and falls normally. Before that it just waits, so a late packet doesn't cause a misprediction.
- **Corrections fade instead of snapping.** Any difference is kept as an offset that decays (~63% every 0.1 s), so the ant never visibly jumps. Differences over 1 unit snap.
- **Movement fields sync as `float64`, not `number`.** The client replays movement from them, and a `y` of -3.4500000477 instead of -3.45 is just below the platform, so the replayed ant falls through it. The first attempt used `t.number()`, which turned out to send float32 whenever the rounding error is under 0.0001 (found from ants visibly sinking on phones, which run more steps ahead). `schema.test.ts` sends every platform height through the real encoder to guard this.
- **Drops are drawn from a smoothed tick clock** (`TickClock.ts`). The server syncs its step count; the client's estimate of "the step it is now" (last update + time since it arrived + the prediction's lead) jumps with uneven arrivals and whole-tick lead changes, which made drops stutter by up to 16 px. The clock runs at real-time speed and is only nudged towards that estimate.
- **Partner's ant: interpolated 100 ms in the past.** With updates every 50 ms there are almost always two to blend between, even when one arrives late.
- **Drops: moved forward to line up with your own ant.** They fall at a constant speed, so they can be drawn exactly where they are "now" from your predicted point of view: the time since the last update plus the number of unacknowledged inputs × 50 ms. A drop that reaches your leaf is hidden straight away; the server's catch confirms it a moment later.
- **Two clocks on the client:** a fixed 20 Hz step (sample input, send, predict) and the display frame rate (draw, blending between the last two predicted steps).

## Session flow (M3)

- **The room's phases are a pure state machine** (`server/src/rooms/flow.ts`): `lobby → countdown → playing → over`, with `paused` for drops. `applyFlowEvent(flow, event)` returns the new flow; the room only works out when events happen (both ready, a drop, a reconnect, a leave, a tick) and carries out the result. That keeps the rules for edge cases (a drop during the countdown, a leave during the resume countdown) in one tested place.
- **All phase timing runs in the fixed server tick,** not in separate timers: the countdown and the pause tick down by `dt`, like the game. One clock, so nothing can drift out of order.
- **Drops pause the round; the seat is held for 20 s** (`allowReconnection` in `onDrop`). If the player comes back, a 3-2-1 resumes the same round, so nobody is thrown back in mid-jump. If not, Colyseus calls `onLeave` and the round ends with the score.
- **Two levels of reconnecting.** The SDK reconnects by itself while the page is alive (retry delay capped at 2 s, since the player is looking at the screen). Mobile browsers also reload background tabs, so the reconnection token is kept in `sessionStorage` and used on start-up. A reloaded page numbers its inputs from 1 again, so a reconnect gets a fresh input queue on the server.
- **Phase changes clear inputs on both sides:** the server's queues and the client's prediction. Nothing pressed during a countdown or while offline is applied late.
- **Play again reuses the Ready flag,** so the lobby and the game-over screen share one rule: both players ready → countdown → a new round in the same room. If a partner leaves after a round, "Find a new partner" goes back to the lobby with the same code.

## Art and audio (M4)

- **The original's own art, music and font,** used with the artists' permission, instead of new vector art. The port should look like Flood This!!, and the pixel art suits Pixi well.
- **An exporter instead of hand-placing sprites** (`tools/export-art/`). It reads the Unity project and its build, shrinks the originals' 8x pixel art back to real pixels (detected per sprite, allowing 2% soft edges), trims it, and packs one atlas with each sprite's Unity pivot as its Pixi anchor. It also writes every sprite placed in the built scene (position, rotation, scale, layer) and the animation timings. Re-running it reproduces the art exactly; the output is committed, so building the game doesn't need Unity.
- **Each frame keeps its own pixels-per-unit.** The originals were imported at different scales (from 12.5 to 187 pixels per unit after shrinking), so `artSprite()` sizes each sprite from its frame's value, like Unity does.
- **Bilinear filtering, as in the original** (its sprites use Unity's bilinear mode). At ~1.2 screen pixels per art pixel, nearest-neighbour would make some art pixels double and others not.
- **The view is wider than before:** x ±3.4 instead of the walls' inner faces, so the side walls show fully, as the original's camera did. It fits the same height (106 px per unit).
- **Draw order follows Unity's sorting layers:** background (sky, clouds, wall, roof), platforms, walls and flowers, drops, ants, then water in front (85% opaque, so a drowning ant stays visible).
- **Players pick one of the four ants in the lobby,** like the original's selection screen. The server keeps the two different. They also pick one of the six leaves (any; both may have the same).
- **Music follows the water,** at the original's two thresholds, crossfading. All three tracks loop together, silent except the current one, so a switch never restarts a track.
- **Sound effects are synthesized** with the Web Audio API (a few lines each: oscillators and filtered noise). The original had none, and this needs no files or licences.
- **Audio unlocks on the first tap or key,** anywhere (browsers block sound until a user gesture). Music downloads in the background meanwhile.
- **Splashes are drawn early, like catches:** a drop that reaches the floor or water on screen splashes there and then. The server's update confirms it a moment later.
- **Fits inside phones' safe areas** (notches, rounded corners), read from CSS `env(safe-area-inset-*)`.
- **Each leaf is held where the original's prefab put it,** with its own offset and size in the hand (the cup at 0.59x, for example), exported from the prefabs. The rules' catch point uses the same hold point. The lobby composes its ant-and-leaf picture from the same numbers.
- **Deep water and the long puddle are almost clear (30%),** so platforms and ants behind them stay visible. Small puddles and drops keep the original look.
- **Counters and air bars have their own layer above the water,** so a submerged ant's air is still readable.
- **HUD visibility (changed after playtesting):** the drop counter shows for 2 s after each catch and fades out; a drop falling through a full leaf flashes it red and shows it again; pouring hides it. The air bar shows while air drops or refills and for 3 s after it's full. Both are drawn at 80% size.
- **Early-drawn catches correct themselves.** Your phone hides a drop the moment it touches your leaf on screen, before the server confirms it. While walking, your predicted ant can be a fraction of a tick off the server's, so an edge catch could look caught but be missed, and you'd count a drop your counter never got. Now, if the server's copy of a hidden drop falls 0.4 units below where your leaf was, the drop reappears and keeps falling.
- **Sprite pivots follow Unity's alignment setting.** Unity only uses a sprite's stored pivot when its alignment is Custom; otherwise it's ignored and can be stale. The brown ant's idle frames had such a stale pivot, which shifted it in the lobby and made it twitch between idle and walk.
