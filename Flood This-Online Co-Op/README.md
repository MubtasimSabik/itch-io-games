# Flood This!! — Online Co-op

A 2-player online co-op port of my Unity game **Flood This!!**, rebuilt in TypeScript with PixiJS and a server-authoritative NodeJS/Colyseus backend. Each player uses their own phone; one hosts, the other joins with a 4-character room code or an invite link.

> Work in progress. Milestones 1-4 are done: rooms and joining, the core game, the co-op flow with prediction and reconnects, and the original art and music. See [docs/PLAN.md](docs/PLAN.md) and the agreed mechanics in [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).

## Run locally

Needs Node 22.12+ (CI uses the version in `.nvmrc`).

```sh
npm install
npm run dev
```

This starts the game server on port 2567 and the client on http://localhost:5173.

**Test alone:** open http://localhost:5173 in two browser tabs. Host in one, then join from the other with the code, or paste the invite link into the second tab. The round starts when both are in.

**Controls:** A/D or ←/→ to move, Space/W/↑ to jump, E/S/↓ to pour at a flower. On phones, use the on-screen buttons.

**Test on phones:** Vite prints a `Network:` address such as `http://192.168.1.20:5173`. Open it on two phones on the same Wi-Fi. If a phone can't connect, allow Node through your computer's firewall for private networks (ports 5173 and 2567).

## Checks

```sh
npm run check   # typecheck, lint, format check, tests
```

CI runs the same checks, plus a production build, on every push.

## Layout

| Folder    | What's in it                                                    |
| --------- | --------------------------------------------------------------- |
| `shared/` | Constants, synced state schema, pure game logic with unit tests |
| `server/` | Colyseus server and the `FloodRoom`                             |
| `client/` | Vite + PixiJS client: network wrapper, scenes, rendering        |
| `docs/`   | Plan, design decisions, architecture diagrams                   |

More: [architecture](docs/architecture.md) · [decisions](docs/DECISIONS.md)

## Credits

- Game design and programming: me. Port to TypeScript, PixiJS and Colyseus: me, with Claude (an AI coding agent).
- Art: [Zala Sredensek](https://www.linkedin.com/in/zala-sredensek-776368197/), from the original Flood This!!, used with permission.
- Music: [Psychic Emanation](https://open.spotify.com/artist/6sRwhWHRitHz4oTsl5UXef), from the original, used with permission.
- Font: PixelGame, from the original.
