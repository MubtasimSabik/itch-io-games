# Game design

The agreed mechanics for the online port. Numbers come from the original Unity project (scripts, the `Main` scene and the ant prefabs) and were checked against the Windows build (`Build 2.5`), so the port plays like the original.

## Pitch

It's raining, and the anthill is filling up. Two ants, one per phone, catch raindrops on leaves and pour them out at flowers. Every drop they miss lands on the floor. Missed drops become puddles, the puddles join up, and then the water starts to rise. Once the water is over an ant's head, it has 7 seconds of air. The round ends when both ants have drowned. The team's score is how long they kept going.

_Working together for survival._

## Decisions for the port

| Question          | Decision                                                                                                                                                        |
| ----------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Co-op split       | **Same jobs, like the original.** Both ants catch and pour. Teamwork comes from covering different parts of the anthill.                                        |
| Controls          | **On-screen buttons.** Left thumb: left/right pads. Right thumb: Jump and Pour. Keyboard on desktop.                                                            |
| Rhythm            | **None.** The original has no beat sync: the music only switches tracks as the water rises. So no client/server clock sync is needed.                           |
| Ant/leaf choice   | Kept, in the lobby: each player picks one of the 4 ants (always different from the partner's) and one of the 6 leaves. The ant's colour is the player's colour. |
| Tutorial          | Dropped for now; a one-line "how to play" in the lobby instead.                                                                                                 |
| Best-scores table | Out of scope (no persistence).                                                                                                                                  |

## Core loop

1. **Rain** falls from random x positions across the anthill.
2. **Catch:** a drop that hits an ant's leaf goes into that ant's counter. A leaf holds **8**. A full leaf flashes and drops fall straight through it.
3. **Pour:** standing at one of the **4 flowers**, press Pour to empty the leaf.
4. **Miss:** every drop that isn't caught reaches the floor (or the water) and counts towards the flood. Drops pass through platforms and ants' bodies; only leaves catch them.

## The flood

```mermaid
flowchart LR
    A[Missed drops] -->|every 3| B[Small puddle]
    B -->|5 small puddles| C[One long puddle]
    C -->|8 more drops| D[Water layer 1<br/>surface y = -4.50]
    D -->|every 8 drops| E[+1 layer, +0.42 high]
```

- 15 missed drops make the long puddle; 8 more make the first water layer.
- Each layer raises the surface **0.42**. By layer 15 (surface 1.38) the water is over the head of an ant on the highest platform. At layer 17 (surface 2.22) the surface passes 1.88 and the rain stops for good; the clock stops with it.
- Rising water covers the low platforms, so there's less and less room to stand above it.

## Air and drowning

- An ant is **underwater** when its head (0.55 above its feet) is below the water surface.
- Underwater: lose **1 air per second**, from **7**. Above water: gain **1 air per 0.8 s** back to 7.
- At 0 air the ant **drowns**: it floats on the surface and can't move, pour or catch drops. The other ant plays on alone.
- **Game over** when both ants have drowned.

## Weather and difficulty

The weather walks through a fixed list of phases. The clouds turn grey when a rain phase starts and the first drops come **8 s later**.

| Phase | Type | Duration | Time between drops |
| ----- | ---- | -------- | ------------------ |
| 1     | Calm | 7 s      | —                  |
| 2     | Rain | 60 s     | 1.30 s             |
| 3     | Calm | 10 s     | —                  |
| 4     | Rain | 78 s     | 1.20 s             |
| 5     | Calm | 15 s     | —                  |
| 6     | Rain | 120 s    | 1.00 s             |
| 7     | Calm | 15 s     | —                  |
| 8     | Rain | 150 s    | 0.80 s             |
| 9     | Calm | 15 s     | —                  |
| 10    | Rain | 150 s    | 0.75 s             |
| 11    | Calm | 15 s     | —                  |
| 12    | Rain | forever  | 0.70 s             |

The last phase is 150 s in the original's list, but the list then ends with the rain still on, so in practice it rains forever.

## Scoring

- **Team score = survival time**: a clock that only runs during rain phases (including the 8 s before the first drops) and stops at game over. Shown as `mm:ss`.
- **Per-player stats** for the game-over screen: drops caught, and leaves poured (pours with at least one drop).

## Movement

| Value       | Original                                       |
| ----------- | ---------------------------------------------- |
| Walk speed  | 3 units/s                                      |
| Jump        | upward velocity 4.5, gravity 9.81 (~1.03 high) |
| Coyote time | 0.1 s (jump still works just after an edge)    |
| Jump buffer | 0.12 s (jump pressed just before landing)      |
| Platforms   | One-way: jump up through, land on top          |
| Walls       | x = ±2.89 (inner faces)                        |

## Level (world units, y up, from the build)

The camera shows x −2.81…2.81 and y −5…5. In the port, **1 unit = 128 design px** on the 720×1280 canvas.

| Thing    | Position (x, top y) | Width |
| -------- | ------------------- | ----- |
| Floor    | top y = −4.70       | full  |
| Platform | (1.91, −3.75)       | 1.48  |
| Platform | (0.00, −3.45)       | 0.91  |
| Platform | (−1.50, −2.77)      | 1.48  |
| Platform | (1.22, −2.07)       | 1.48  |
| Platform | (−0.84, −1.34)      | 0.91  |
| Platform | (0.65, −0.55)       | 0.91  |
| Platform | (−1.44, 0.11)       | 2.44  |
| Platform | (1.60, 0.41)        | 1.48  |

Flowers (pour zones, circles): (−2.05, −4.08) r 0.58 · (−2.23, 0.56) r 0.46 · (2.91, 0.97) r 0.43 · **(2.55, −1.66) r 0.46**.

> The last flower's trigger sits behind the right wall in the build (x ≈ 3.96, out of reach), so the port moves it just inside the wall, reachable from the platform at (1.22, −2.07).

Spawns: player 1 on the floor at x −1.35; player 2 on the platform at (1.22, −2.07). Rain spawns at y 3.5, x between −2.7 and 2.7, falling at 3 units/s.

## Out of scope for the port

Ant and leaf selection, the tutorial scene, name entry and the best-scores table, cloud visuals beyond a calm/rain tint, the original art and music (the port uses its own vector look; see the plan, section 8).
