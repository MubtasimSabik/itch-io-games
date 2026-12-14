# Flood This!!

![Flood This!! clouds](docs/cover.png)

A two-player co-op arcade game about two ants keeping their anthill dry.

**[Play it on itch.io](https://mubtasimsabik.itch.io/flood-this)**: a free Windows download.

It's raining, and the anthill is filling up. Each player carries a leaf that catches raindrops, and a full leaf
has to be emptied into one of the flowers inside the anthill. Every drop you miss lands on the floor of the
anthill. Enough of them and puddles form, the puddles join up, and then the water starts to rise. Once it's over
your ant's head, the ant has seven seconds of air. The game ends when both ants have drowned, and your score is
how long you kept going.

I made it in two months for the Bauhaus Summaery 2025 exhibition. I wanted an enjoyable two-player game with an
arcade feel, built for a vertical screen and played with NES controllers. It's played on one keyboard now.

## How a game goes

The weather runs in cycles: a short calm, then a spell of rain, then calm again. The spells get longer and the
drops come faster, from one every 1.3 seconds in the first spell to one every 0.7 seconds in the last. That
leaves less room for mistakes and takes more coordination. The clock only runs while it rains.

The water builds up in stages:

```mermaid
flowchart LR
    A[Missed drops] -->|3 drops| B[Small puddle]
    B -->|5 small puddles| C[One long puddle]
    C -->|every 8 drops| D[Water rises a layer]
    D -->|over an ant's head| E[7 seconds of air]
    E --> F[Ant drowns]
```

Every layer covers more of the platforms, so the area you can stand on shrinks the longer it goes on. Near the
top, the water is above every platform and the game is over for both of you.

A leaf holds eight drops. Once it's full, its counter flashes and drops fall straight through it, so it has to be
poured out, which only works standing at a flower. Each player picks one of four ants and one of six leaves
before the game.

After a game you both enter a four-letter name. The best 15 times are kept on the best-scores board, which you can
also open from the title screen.

```mermaid
flowchart LR
    T[Title] -->|pick ants and leaves| U[Tutorial]
    U -->|hold Space to skip| M[The anthill]
    M -->|both ants drowned| S[Name entry and best scores]
    S -->|hold Space| T
```

## Controls

| Action | Player 1 | Player 2 |
|---|---|---|
| Move | A / D | ← / → |
| Jump | J | Numpad 0 |
| Pour | H | Numpad . |
| Select / continue (hold on the score screen) | Space | Numpad + |

On the title screen, Enter opens the menu and Space shows the best scores. In the ant and leaf selection,
move with your move keys and confirm with jump. Player 1 can hold Space for a couple of seconds to skip the
tutorial.

## How it works

Four scenes run in order: title, tutorial, the anthill and the score screen. One object is kept between scenes to
carry each player's ant, leaf and input from the selection screen to the game. Each ant is spawned from a prefab
and given its player's action map, so both players share the keyboard without reading each other's keys.

The weather manager walks through a list of calm and rain phases and tells the clouds and the rain what to do.
Each drop moves itself: it splashes on the floor or a puddle, and when it hits a leaf it goes into that player's
drop counter instead. The puddle spawner counts the drops that reach the floor and builds the water up in the
stages above. The current water surface is what the music, the air meter and the drowned ants follow. The music
switches between calm, tense and danger tracks as the water passes two heights.

Each ant's air meter compares the ant's head with the water surface. Below it, the ant loses one unit of air a
second; above it, the air refills. The best scores are a small sorted table saved as JSON, which works the same in
a Windows build and in a browser. The table's rules are covered by tests.

## Optimization

- The sprites are packed into three sprite atlases: ants, world and UI. On Windows and in browsers the GPU can only
  compress textures whose sides are multiples of 4, and 46 of the sprites weren't, so Unity was quietly
  keeping them raw. Most of the rest weren't set to compress at all. Now 146 sprites fit in 4 compressed
  pages, about 64 MB instead of about 326 MB.
- Music streams from disk on Windows instead of being unpacked into memory, and stays compressed in memory for
  the web.
- 28 unused assets were removed, found by following every reference from the scenes.
- The web build settings are ready: size limits for web textures and the decompression fallback itch.io needs.

## How it was made

Unity 6.3 LTS (it started on Unity 6.2) with the 2D Universal Render Pipeline and the Input System.

In 2026 I cleaned the project up with an AI coding agent (Claude):
- removed unused assets and fixed the import settings
- fixed the score screen, which couldn't be left
- moved the score save to a format that works in browsers
- made jumping more forgiving
- cleared out leftover code from the exhibition version

The bugs found along the way are written up in [docs/BUGLOG.md](docs/BUGLOG.md), and the code structure in
[docs/architecture-review.md](docs/architecture-review.md).

## Credits

- Concept, gameplay and programming: me.
- Artwork: [Zala Sredensek](https://www.linkedin.com/in/zala-sredensek-776368197/).
- Music: [Psychic Emanation](https://open.spotify.com/artist/6sRwhWHRitHz4oTsl5UXef).
- Special thanks to Gianluca Pandolfo and [Bauhaus Gamesfabrik](https://bauhausgamesfabrik.itch.io/).

Flood This!! is a free, non-commercial project.
