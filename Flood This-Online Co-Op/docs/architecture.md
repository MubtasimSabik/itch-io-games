# Architecture

Server-authoritative: phones send inputs, the server owns the game state and syncs it back. This page grows with each milestone; right now it covers rooms and joining (M1), the game tick (M2), and prediction and the session flow (M3).

## Packages

```mermaid
flowchart LR
  subgraph shared["shared/ (pure TS)"]
    C[constants.ts]
    S[schema.ts<br/>room state]
    L[logic/<br/>pure rules + tests]
  end
  subgraph server["server/ (Node + Colyseus)"]
    R[FloodRoom]
  end
  subgraph client["client/ (Vite + PixiJS)"]
    N[net/<br/>GameConnection]
    SC[scenes/<br/>Title, Join, Lobby]
    RE[render/<br/>Pixi]
  end
  shared --> server
  shared --> client
  N <-- WebSocket --> R
```

## Hosting and joining a room

```mermaid
sequenceDiagram
  actor P1 as Player 1 (host)
  participant S as Server (FloodRoom)
  actor P2 as Player 2

  P1->>S: create("flood")
  Note over S: onCreate: pick unused 4-char code,<br/>roomId = code
  S-->>P1: joined room 4827 (slot 1)
  P1-->>P2: invite link ?room=4827<br/>(chat app, or read the code aloud)
  P2->>S: joinById("4827")
  Note over S: onJoin: slot 2,<br/>room now full, so locked
  S-->>P1: state patch: 2 players
  S-->>P2: full state: 2 players
  Note over P1,P2: Lobby shows "2 players connected"
```

A third player calling `joinById("4827")` gets error 522 ("is locked") and sees _"That room is full"_. A code that doesn't exist gets 522 ("not found") and sees _"No game found with code …"_.

## The game tick

```mermaid
sequenceDiagram
  participant C as Client (each phone)
  participant R as FloodRoom (server)
  participant L as shared/logic

  C->>R: move {dir} (on change) · jump · pour (on press)
  Note over R: stores inputs until the next tick
  loop every 50 ms (TICK_RATE = 20)
    R->>L: stepGame(game, inputs, 1/20)
    L-->>R: new game state
    Note over R: clear jump/pour presses,<br/>copy state into the schema
    R-->>C: patch: only the fields that changed
  end
  Note over C: Pixi draws the latest state every frame
```

The client never decides anything: it draws what the server sends. Catching a drop, the water rising, drowning and the score all happen in `shared/logic`, run by the server.

## Prediction and smoothing

```mermaid
sequenceDiagram
  participant P as Your phone
  participant S as Server

  Note over P: step n: sample input,<br/>move own ant now (moveAnt)
  P->>S: input {seq: n, move, jump, pour}
  Note over P: keeps n in "pending"
  Note over S: tick: apply waiting inputs<br/>(token bucket: ~1 per tick)
  S-->>P: patch: ant state, ackSeq = n
  Note over P: restart from server ant,<br/>replay pending inputs > n,<br/>fade any difference
```

- **Your ant:** predicted (above). Each input is one movement step on both sides, so the prediction matches the server exactly in normal play.
- **Your partner's ant:** drawn 100 ms in the past, blended between the two updates around that time.
- **Drops:** moved forward to "now" from your phone's point of view, so they line up with your predicted leaf.

## Session flow

```mermaid
stateDiagram-v2
  [*] --> lobby
  lobby --> countdown: both ready
  countdown --> playing: 3 s
  playing --> over: both ants drowned
  over --> countdown: both tap Play again
  playing --> paused: a phone drops
  paused --> countdown: it reconnects (resume)
  paused --> over: 20 s pass
  countdown --> lobby: drop or leave before a new round
```
