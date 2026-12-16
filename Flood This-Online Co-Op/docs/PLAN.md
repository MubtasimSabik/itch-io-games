# Flood This!! — Online Co-op Port (PixiJS + Node)

Build brief for an AI coding agent. Read the whole file before writing code.

## 1. Why this exists

This is a portfolio piece for a **Game Developer** application at **PlayPack**, a seed-funded startup making casual free-to-play mobile games. Their stack is "TypeScript for everything":

- NodeJS backend
- HTML5 and React Native frontends
- PixiJS + React

Their stated mission is bringing **social play** back to casual games.

The project ports my existing Unity game **Flood This!!** to their stack as a **2-player online co-op game with room codes**. Each player uses their own phone. The point is to show I can work in TypeScript, PixiJS and NodeJS, and that I can think about multiplayer and social design.

**Ship target:** a playable link on itch.io that two people can open on two phones, plus a clean GitHub repo. About 4–5 working days.

## 2. Rules for the agent

- **I need to understand every line.** I will explain this project in an interview. Prefer simple, readable code over clever code. When you make a non-obvious decision, explain it in a short comment or in `docs/DECISIONS.md`.
- **Work in milestones (section 9).** Finish one, make sure it runs, commit, and stop so I can review before the next one.
- **Commit often**, with clear messages. Use one feature branch per milestone and merge to `main`. The history is part of the portfolio.
- **TypeScript strict mode everywhere.** No `any` unless it's justified in a comment.
- **Don't add features** beyond this brief without asking. Section 10 lists what's out of scope.
- **Check library docs before using an API.** Use the latest stable versions, and don't rely on memory for Colyseus or PixiJS APIs. Both have changed between major versions.

## 3. Game mechanics: ASK ME FIRST

> **Before Milestone 2, stop and get the mechanics from me.** If the original Unity project is in this workspace or linked to it, read its scripts first and draft a summary for me to confirm.

What I know so far:
- A short, chaotic arcade game made for public exhibitions. Tagline: *"Working together for survival."*
- Built-in **no-win condition**: rounds end when you lose, which keeps sessions short.
- **Score system** to keep players engaged.
- Tagged as a rhythm game on itch.io.

What you need to confirm with me:
1. The core loop: what is flooding, and what does the player do about it?
2. Controls in the original, and how they map to touch (tap, hold, swipe, drag).
3. The lose condition, and how difficulty ramps over time.
4. How scoring works.
5. The rhythm element: is there a beat that actions sync to? If so, the server tick and the beat need a shared clock (see 6.4).
6. **The co-op split:** both players doing the same job, or **different roles** (e.g. one plugs leaks, one pumps water out)? I lean towards different roles, because it makes players talk to each other.

Write the agreed mechanics into `docs/GAME_DESIGN.md` before implementing gameplay.

## 4. Tech stack

| Part | Choice |
|---|---|
| Language | TypeScript (strict) everywhere |
| Client rendering | PixiJS (current major version) |
| Client build | Vite |
| Server | NodeJS + **Colyseus** (rooms, state sync, reconnects) |
| Shared code | `shared/` package: message types, constants, state schema |
| Monorepo | npm workspaces (or pnpm, if simpler) |
| Tests | Vitest for shared game logic |
| Lint/format | ESLint + Prettier |
| CI | GitHub Actions: typecheck, lint, test on every push |
| Client hosting | itch.io (HTML5 upload) |
| Server hosting | A small Node host that supports WebSockets. Recommend one and tell me about any free-tier limits (e.g. cold starts). |

**Why Colyseus:** it has rooms, state syncing and reconnection built in, so the time goes into the game. The game logic still runs **on the server** (server-authoritative), and that's the architecture I want to be able to explain.

**Don't use** peer-to-peer (WebRTC/PeerJS). Mobile networks often block direct connections, so it would fail when a reviewer tests it.

## 5. Repo layout

```
flood-this-coop/
├─ README.md
├─ docs/
│  ├─ PLAN.md            # this file
│  ├─ GAME_DESIGN.md     # agreed mechanics (section 3)
│  ├─ DECISIONS.md       # short notes on design/tech decisions
│  └─ architecture.md    # diagram (Mermaid) of the client/server flow
├─ package.json          # workspaces root
├─ .github/workflows/ci.yml
├─ shared/
│  └─ src/
│     ├─ constants.ts    # tick rate, room size, code alphabet, tuning values
│     ├─ messages.ts     # typed client → server input messages
│     ├─ schema.ts       # room state schema (or types it mirrors)
│     └─ logic/          # pure game rules, no network code, unit-tested
├─ server/
│  └─ src/
│     ├─ index.ts        # Colyseus server bootstrap
│     └─ rooms/FloodRoom.ts
└─ client/
   ├─ index.html
   └─ src/
      ├─ main.ts
      ├─ net/            # Colyseus client wrapper, connection state
      ├─ scenes/         # Title, Lobby, Game, GameOver
      ├─ render/         # Pixi display objects, interpolation
      └─ input/          # touch + keyboard → input messages
```

**Key rule:** game rules live in `shared/src/logic/` as **pure functions** (state + input + dt → new state). The server calls them. Tests cover them. That keeps the logic testable and separate from networking.

## 6. Architecture

### 6.1 Room flow

1. **Host:** Player 1 taps *Host Game*. The client asks the server to create a `FloodRoom`. The server generates a **4-character room code** and uses it as the room's ID.
   - Use an unambiguous alphabet: no `0/O`, `1/I/L`.
   - Make sure the code isn't already in use.
   - Check the Colyseus docs for the right way to set a custom room ID.
2. **Lobby:** Player 1 sees the code in large text, plus a *Copy invite link* button (`?room=K7QF`). The link is the social hook: sending it in a chat app should drop the friend straight into the join screen.
3. **Join:** Player 2 taps *Join Game* and types the code, or opens the link. The server adds them as player 2.
4. **Start:** when both are connected, both see "Ready?" Each taps *Ready*. After both have, the server runs a 3-2-1 countdown and starts the round.
5. **Max 2 players per room.** A third player gets a clear "Room is full" message.
6. Show readable errors for a wrong code, a full room, or a dead server, not a silent failure.

### 6.2 Networking model

- **Server-authoritative.** Clients send **inputs only**, never positions or scores.
- The server runs a **fixed tick** (start at 20 Hz; the value lives in `constants.ts`), applies inputs, steps the shared logic, and syncs state through the Colyseus schema.
- Clients **render** the synced state and **interpolate** between updates for smooth movement.
- Optional, only if input feels laggy: local prediction for the player's own immediate visual feedback (e.g. a tap ripple), never for game outcomes.

### 6.3 Disconnects

- If a player drops mid-round, **pause the round** and show "Waiting for partner…" to the other player.
- Allow reconnection within ~20 seconds (Colyseus supports this). Phones lock screens and switch apps all the time, so this matters.
- After the timeout, end the round and show the score.

### 6.4 Rhythm / timing (only if section 3 confirms a beat)

- Each phone plays music locally, so the client clocks have to align to the server.
- Do a simple **clock sync** on join (a few ping round-trips, then estimate the offset), and schedule the beat from **server time**.
- Browser audio needs a user gesture to start. Unlock it on the *Ready* tap.

## 7. Mobile requirements

- Runs in **mobile Safari and Chrome**. Test on two real phones.
- **Portrait** layout, scaled to fit any screen size. Pick a fixed design resolution and letterbox.
- Disable pinch-zoom, double-tap zoom, scroll bounce and text selection on the game canvas (`touch-action: none`, viewport meta).
- Touch targets at least ~48px. One-thumb play if the mechanics allow it.
- Offer a fullscreen button (where the browser supports it).
- Keyboard controls on desktop too, so a reviewer on a laptop can test with two browser tabs.
- Aim for a steady 60 fps on a mid-range phone. Keep draw calls low and use sprite sheets or generated graphics.

## 8. Art and feel

- **Stylized vector look** made with Pixi `Graphics`, or a small sprite sheet. No mismatched free assets.
- Each player gets a clear **colour identity**, used for their cursor/character, their actions and their score line.
- **Juice:** screen shake on big events, particle splashes, squash/stretch on taps, a short flash when your partner saves you.
- Basic sound effects, plus a mute toggle.
- **Game-over screen:** shared team score, and each player's contribution ("You plugged 14 leaks · Sam bailed 9 buckets"), and *Play again* (same room, same partner).

## 9. Milestones

Stop after each milestone so I can review it.

### M1 — Skeleton and connection (Day 1)
- Monorepo, TypeScript strict, ESLint, Prettier, Vitest, CI.
- Colyseus server with `FloodRoom`; Vite + Pixi client.
- Host → get code → join with code → both clients show "2 players connected".
- Invite link (`?room=CODE`) works.
- **Done when:** two browser tabs on my machine, and two phones on the same Wi-Fi via my local IP, can join one room.

### M2 — Mechanics agreed and core loop (Day 2)
- **First:** section 3 questions answered and `docs/GAME_DESIGN.md` written.
- Pure game logic in `shared/logic/`, with unit tests.
- Server runs the tick; clients send inputs and render state with placeholder graphics.
- **Done when:** both players can play a full round to the lose condition, on two devices.

### M3 — Co-op feel and game flow (Day 3)
- The two roles/abilities, difficulty ramp, team score and per-player stats.
- Scenes: Title → Lobby → Countdown → Game → Game Over → Play Again.
- Interpolation, touch controls tuned on real phones.
- Disconnect / reconnect handling (6.3).
- **Done when:** a full session works with no reloads, including one player locking their phone and coming back.

### M4 — Juice, art and audio (Day 4)
- Final palette, effects, sounds, mute.
- Mobile polish (section 7), performance pass.
- Rhythm sync (6.4) if the game needs it.

### M5 — Ship (Day 5)
- Deploy the server; use secure WebSockets (`wss://`), because itch.io serves over HTTPS.
- Upload the client to itch.io as HTML5, embedded and playable on mobile.
- README (section 11), architecture diagram, gameplay GIF of two phones side by side.
- **Done when:** a friend on another network can join me from their phone using only the itch.io link and a code.

## 10. Out of scope (don't build unless I ask)

- Accounts, login, persistence, leaderboards.
- Matchmaking with strangers (code/invite-link only).
- More than 2 players.
- React Native app builds (mention as a "next step" in the README).
- Monetization, ads, analytics SDKs.
- A React UI layer. Plain Pixi or DOM overlays are fine for menus. If React makes the lobby noticeably simpler, ask first.

## 11. README must include

- One-paragraph pitch and a GIF of two phones playing together.
- **Play link** (itch.io) and how to test alone (two browser tabs).
- How to run locally: one command for server + client.
- Architecture summary: server-authoritative tick, input-only messages, shared logic package, interpolation, reconnect handling. Link the Mermaid diagram.
- "Ported from my original Unity game Flood This!!", with a link and a short note on what changed and why.
- Notes on using AI tooling in development (PlayPack lists AI-tool proficiency as a requirement).
- **Next steps:** React Native shell, more players, client-side prediction, quick-play matchmaking.

## 12. Interview talking points to keep in mind while building

- Why server-authoritative instead of peer-to-peer (cheating, mobile network reliability).
- Why inputs-only messages, and the tick-rate vs. bandwidth trade-off.
- How interpolation hides a 20 Hz update rate.
- How the room code and invite link make the game social without accounts.
- How the shared `logic/` package keeps rules testable and in one place.
