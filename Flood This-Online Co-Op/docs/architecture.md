# Architecture

Server-authoritative: phones send inputs, the server owns the game state and syncs it back. This page grows with each milestone; right now it covers rooms and joining (M1).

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
  S-->>P1: joined room K7QF (slot 1)
  P1-->>P2: invite link ?room=K7QF<br/>(chat app, or read the code aloud)
  P2->>S: joinById("K7QF")
  Note over S: onJoin: slot 2,<br/>room now full, so locked
  S-->>P1: state patch: 2 players
  S-->>P2: full state: 2 players
  Note over P1,P2: Lobby shows "2 players connected"
```

A third player calling `joinById("K7QF")` gets error 522 ("is locked") and sees _"That room is full"_. A code that doesn't exist gets 522 ("not found") and sees _"No game found with code …"_.
