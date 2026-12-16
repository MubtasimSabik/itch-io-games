# itch.io games

Source code for the games I've put up on [itch.io](https://mubtasimsabik.itch.io). Each game lives in its own folder with its own README.

| Game | What it is | Play | Source |
|------|------------|------|--------|
| **Mechs on Beats** | 2.5D neon rhythm beat-'em-up: hits on the beat land harder, and every enemy attacks on the beat. Unity 6, C#, WebGL (desktop and phones). | [itch.io](https://mubtasimsabik.itch.io/mechs-on-beats) | [`Mechs on Beats/`](Mechs%20on%20Beats) |
| **Surface** | 2D puzzle platformer about not fighting: build your way through with a handful of barriers, and nobody gets hurt. Unity 6, C#, Windows and WebGL. | [itch.io](https://mubtasimsabik.itch.io/surface) | [`Surface/`](Surface) |
| **Flood This!!** | Two-player co-op arcade game: two ants catch the rain on their leaves and pour it out before the anthill floods. Unity 6, C#, Windows and WebGL. | [itch.io](https://mubtasimsabik.itch.io/flood-this) | [`Flood This/`](Flood%20This) |
| **Flood This-Online Co-Op** | Online co-op port of Flood This!!: each player on their own phone, joined by a 4-digit room code. Server-authoritative, with client-side prediction. TypeScript, PixiJS, Node.js and Colyseus. | [Play in the browser](https://mubtasimsabik.github.io/itch-io-games/flood-this-online-coop/) | [`Flood This-Online Co-Op/`](Flood%20This-Online%20Co-Op) |
| **No..Kitty..No!** | Short 2D adventure made in 30 hours for a game jam: an alien space kitty falls to Earth and paws, swats and scratches its way back to the mothership. Unity 6, C#, Windows and WebGL. | [itch.io](https://mubtasimsabik.itch.io/nokittyno) | [`No Kitty No/`](No%20Kitty%20No) |

## Notes

- The Unity projects use Git LFS for audio, models and textures. Install [Git LFS](https://git-lfs.com) before cloning, or the assets come down as small pointer files.
- To open a game, add its folder (for example `Mechs on Beats/`) in Unity Hub, not the repository root.
- Flood This-Online Co-Op isn't a Unity project: see its README to run it with Node.js. Its game page is published to GitHub Pages and its server runs on Render (`render.yaml`).
