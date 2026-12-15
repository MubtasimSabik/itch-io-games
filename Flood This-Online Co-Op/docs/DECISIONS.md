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
- **Code uniqueness via Presence.** In-use codes are kept in a Presence set (`flood:roomCodes`) and removed in `onDispose`. Presence is in-memory for one process and can be swapped for Redis if the server is ever scaled out, without changing the room code. With 31^4 ≈ 923k codes and a handful of live rooms, collisions are rare anyway; the retry loop is capped so a bug can't hang the server.
- **Code alphabet** drops `0/O` and `1/I/L`, so codes survive being read aloud or squinted at on a phone. 4 characters is short enough to type with a thumb.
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
- **One flower moved.** In the build, the lower right flower's trigger is behind the wall (x 3.96) and can't be reached; the port puts it just inside. A test checks every flower and platform is reachable.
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
