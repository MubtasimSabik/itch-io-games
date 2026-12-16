# Flood This-Online Co-Op

**[Play in the browser](https://mubtasimsabik.github.io/itch-io-games/flood-this-online-coop/)** · two players, each on their own phone (or two browser tabs)

It's raining, and the anthill is filling up. Two ants catch the rain with their items and pour it out at the flowers before the water rises over their heads. This is my Unity arcade game [Flood This!!](https://mubtasimsabik.itch.io/flood-this) rebuilt as an **online co-op** web game: one player hosts, the other joins with a 4-digit room code or an invite link, and the game runs on a server-authoritative Node.js backend.

Built with TypeScript everywhere: **PixiJS** on the client, **Node.js + Colyseus** on the server, and a shared package of pure game rules used by both.

<!-- GIF of two phones playing together: to be added. -->

## Play

1. Open the [game page](https://mubtasimsabik.github.io/itch-io-games/flood-this-online-coop/) and tap **Host Game**.
2. Send your friend the invite link (or read out the 4-digit code). They tap **Join Game**.
3. Pick your ant and item, both tap **Ready**, and catch the rain together.

**Controls:** on phones, ◀ ▶ on the left, Pour and Jump on the right. On a keyboard, A/D or ←/→ to move, Space/W/↑ to jump, E/S/↓ to pour at a flower.

**Testing alone:** open the page in two browser tabs (or a normal and a private window), host in one, join from the other.

> The server runs on a free plan that sleeps after 15 idle minutes. If you're the first player in a while, the page says it's waking the server up: that takes about a minute, once.

## Run locally

Needs Node.js 22.12 or newer (CI uses the version in `.nvmrc`).

```sh
npm install
npm run dev
```

This starts the game server on port 2567 and the page on http://localhost:5173. To play on phones on the same Wi-Fi, open the `Network:` address Vite prints (allow Node through the firewall for private networks if a phone can't connect).

```sh
npm run check   # typecheck, lint, format check, tests (also run by CI on every push)
```

## How it works

- **Server-authoritative.** Phones send inputs only (move, jump, pour), never positions or scores. The server runs the rules at a fixed 20 Hz tick and syncs the state back with Colyseus, which only sends what changed. Nobody can cheat by editing their client, and there are no direct phone-to-phone connections for mobile networks to block.
- **Shared, pure rules.** `shared/src/logic` is plain TypeScript with no network code: `stepGame(state, inputs, dt)` returns the next state. The server runs it, unit tests cover it (63 tests in the project), and the client reuses its movement code for prediction.
- **Client-side prediction.** Your own ant moves the moment you press, using the same movement code as the server. Each input is numbered; when the server reports the last one it applied, the client replays the newer ones on top of the server's position. Corrections are measured at zero in normal play, and any difference fades out instead of snapping.
- **Interpolation.** Your partner's ant is drawn 100 ms in the past, blended between server updates, so 20 updates a second look smooth at 60 fps. Raindrops are drawn ahead to line up with your predicted ant, on a smoothed clock.
- **Rooms without accounts.** The 4-digit room code is the Colyseus room ID; the invite link (`?room=4827`) drops a friend straight into the join screen.
- **Phones lock and switch apps.** A dropped player's seat is held for 20 seconds: the round pauses with a countdown for the partner, and resumes with a 3-2-1. A page the phone reloaded rejoins its seat.

More detail: [architecture diagrams](docs/architecture.md) · [design decisions](docs/DECISIONS.md) · [game design](docs/GAME_DESIGN.md) · [the original plan](docs/PLAN.md)

| Folder              | What's in it                                                                         |
| ------------------- | ------------------------------------------------------------------------------------ |
| `shared/`           | Constants, the synced state schema, input messages, pure game rules with tests       |
| `server/`           | The Colyseus server and `FloodRoom`: rooms, the tick, input queues, the session flow |
| `client/`           | Vite + PixiJS: scenes, prediction and interpolation, rendering, input, audio         |
| `tools/export-art/` | The exporter that brought the original's art, music and font across                  |

## Ported from Flood This!!

The original is a Unity game I made for an exhibition, for two players sharing one keyboard (source in [`Flood This/`](../Flood%20This)). What changed in the port, and why:

- **Two phones instead of one keyboard,** so friends can play from anywhere. That meant a server, room codes, and netcode that hides the delay.
- **Same game:** the level, the rain and flood numbers, the air and drowning rules, and the weather schedule are read from the Unity project and its build, not re-guessed. Two players still share the anthill and the same job.
- **Same art and music:** an exporter reads the Unity project and build, shrinks the 8x pixel art back to real pixels, packs one atlas with each sprite's Unity pivot, and records where every sprite sits in the scene, so the original look carries over exactly.
- **Touch controls,** with the anthill scaled above them so thumbs never cover the play area.
- **New:** sound effects generated in code (the original had music only), screen shake and pour pop-ups, and the lobby's ant and item picker.

## Using AI tools

I built this with Claude (Anthropic's coding agent) as a pair programmer. I set the plan and milestones, made the design calls (game rules, controls, art, what to ship), and tested every milestone on real phones; Claude wrote most of the code to that plan and explained its decisions as it went (they're recorded in [`docs/DECISIONS.md`](docs/DECISIONS.md)). A few things that worked well:

- Asking it to read the original Unity project and build instead of describing the game: it extracted the mechanics, level and art with scripts.
- Making it measure instead of assume: for example, running the prediction against the live server to count corrections, which led to a better input design.
- Reviewing on devices: bugs like ants sinking into platforms on phones (a float32 rounding issue in sync) only showed up in real play.

## Next steps

- A React Native shell, for app-store builds.
- More than two players.
- Quick-play matchmaking with strangers, alongside room codes.
- Predicting your own catches and pours, not just movement.

## Credits

- Game design and programming: me. Port to the web: me, with Claude.
- Art: [Zala Sredensek](https://www.linkedin.com/in/zala-sredensek-776368197/), from the original, used with permission.
- Music: [Psychic Emanation](https://open.spotify.com/artist/6sRwhWHRitHz4oTsl5UXef), from the original, used with permission.
- Font: PixelGame, from the original.
