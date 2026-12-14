# No..Kitty..No!

![No..Kitty..No! starfield](docs/cover.png)

A short 2D adventure about an alien space kitty having a very bad day.

**[Play it on itch.io](https://mubtasimsabik.itch.io/nokittyno)**: a free Windows download.

You're a space kitty on an ordinary day aboard the mothership, right up until you play with the wrong toy and end
up falling to Earth. From there you have to find your way back. Along the way you break things, paw at things
and scratch at things, because that's what cats do.

I made it in about 30 hours for [Bauhaus Game Jam Vol. 3](https://bauhausgamejam.itch.io/), whose theme was
"Fuck around and find out!". The kitty does exactly that, in every scene.

## How it plays

Seven short scenes, each with its own little game:

```mermaid
flowchart LR
    A[Spaceship] -->|swat the duck toy| B[Street]
    B -->|paw the door lever| C[Dark room]
    C -->|sit still for the fireflies| D[Rooftop]
    D -->|kite battle| E[Blimp]
    E -->|scratch it| F[Credits]
```

- On the ship, the kitty swats a duck toy until the window gives way.
- On the street, it paws at a door lever until the lever breaks off, then uses the piece to get the door open.
- In the dark room, fireflies scatter whenever you move. Sit still and they settle on the candle and light the
  room.
- On the rooftop, a kite battle in the sky goes wrong when a drone shows up.
- On the blimp, a few scratches is all it takes.
- Even the credits have to be swatted out of the way.

## Controls

| Action | Key |
|---|---|
| Move | WASD or arrow keys |
| Interact, start a minigame, scratch | E |
| Swat with the paw | Mouse |
| Fly the kite | WASD or arrow keys |

On the title screen, click to start.

## How it works

Every scene is its own sequence: scripts in the scene show and hide objects on timers and trigger zones, the kitty
talks through one speech bubble, and a fader takes you to the next scene. Nothing carries over between scenes
except the music.

The game is square. It was made for a 1080×1080 window, and the minigames are drawn on that square. The UI now
scales from that size, so it fits any window, with black around the square on wider screens. The browser
version keeps the page square in the same way.

## Optimization

- Every drawing in the game is a 1536×1536 canvas, and 45 of the 47 were stored uncompressed: 9 MB each, about
  415 MB together. They're compressed now. The kitty, props and UI are packed into three sprite atlases that cut
  away the empty space around each drawing, and the backgrounds use the cheaper format for images without
  transparency. In total about 46 MB.
- The music streams from disk on Windows and stays compressed in the browser.
- A few unused assets were removed: two Unity scene templates, an unused animation frame and three scripts no
  scene used.

## How it was made

Unity 6.3 LTS (it started on Unity 6.2) with the 2D Universal Render Pipeline.

In 2026 I cleaned the project up with an AI coding agent (Claude):
- removed unused assets and fixed the import settings
- reworked the UI scaling so the game fits any window
- fixed the minigames that broke when you mashed the keys
- prepared a browser version

The bugs found along the way are written up in [docs/BUGLOG.md](docs/BUGLOG.md), and the code structure in
[docs/architecture-review.md](docs/architecture-review.md).

## Credits

- Story and development: me.
- Artwork: [Zala Sredensek](https://www.linkedin.com/in/zala-sredensek-776368197/).
- Background music: [alienmindbenders](https://pixabay.com/users/alienmindbenders-45852377/) on Pixabay.

No..Kitty..No! is a free, non-commercial game jam project.
