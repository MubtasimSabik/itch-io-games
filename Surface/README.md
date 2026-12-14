# Surface

![Surface title art](docs/cover.png)

A 2D puzzle platformer about not fighting. You build your way through with a handful of barriers, and
nobody gets hurt.

**[Play it on itch.io](https://mubtasimsabik.itch.io/surface)**: a Windows download, or play it in the browser.

Colonists have landed on an alien planet that already has inhabitants, and the inhabitants seem hostile. You
play a colonist soldier who falls into a cavern in the middle of the fighting and loses their weapon. Exploring
the caves, you are nearly attacked by one of the inhabitants, then find old machinery: a terminal sending out a
signal that makes the inhabitants hostile. Someone wanted the colonists to see them as mindless animals rather
than the people of this planet. Switch the terminal off and the inhabitant stops attacking and helps you out of
the cave-in.

From there you work through the cave systems, switching off more terminals and getting past the traps and
contraptions someone built to keep the secret buried. When you finally reach the surface, the fighting is still
going on, and you are left wondering which side you are on now that you know why it started.

I made Surface for a university project, together with two art students. The idea was mine: a game built
around pacifism, where you never kill or harm any of the "enemies". Hurting an inhabitant, even by accident,
ends the game just like dying does.

## What makes it different

The barriers are the whole game. There are three kinds, and each level gives you a fixed number of each:

- **Basic barriers** are walls and floors. Stand one up to block an inhabitant, lay one down to bridge a gap,
  or stack them to climb.
- **Bounce barriers** launch you. Land on a lying one and you go up; run into a standing one and it throws you
  sideways fast enough to clear a pit you couldn't jump.
- **Reflect barriers** bend lasers. Hold interact next to one and you can slide it into place, which is how most
  of the laser puzzles are solved: bounce a beam into a receiver to open the way.

You can always take back the last barrier you placed, so a wrong guess costs you one barrier, not the level.

Lasers break basic and bounce barriers, so they also decide where you can build. Levers, terminals and
pressure plates open gates, move bridges, ramps and an elevator, and switch off lasers. Terminals send out the
signal that makes the inhabitants hostile: switch one off and the inhabitants around it calm down.
In Level 3 one inhabitant has to survive long enough to reach a switch for you.

| Level | Basic | Bounce | Reflect |
|---|---|---|---|
| Level 0 | 4 | 3 | 2 |
| Level 1 | 3 | 2 | 0 |
| Level 2 | 1 | 0 | 4 |
| Level 3 | 0 | 1 | 3 |
| Level 4 | 0 | 4 | 1 |

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A / D or arrow keys | Left stick or d-pad |
| Jump (hold for a higher jump) | Space | South button (A / Cross) |
| Show the barrier outline, then place it | F (press twice) | East button (B / Circle) |
| Rotate the barrier (standing or lying) | R | North button (Y / Triangle) |
| Change barrier type | Q | West button (X / Square) |
| Take back the last barrier | Z | Left shoulder |
| Use a lever or terminal (hold) | E | Right trigger |
| Slide a reflect barrier | Hold E + arrow keys / WASD | Hold right trigger + stick |
| Pause | Esc or P | Start |

The tutorial signs switch between keyboard and gamepad pictures depending on what you last pressed. In the
browser, use P to pause: Esc belongs to the browser there. There are no touch controls yet.

## How it works

The player is a set of small components that share a few flags (walking, jumping, grabbing a ledge, dead).
Movement and jumping read their tuning from one settings asset, so the feel can be changed without code:
top speed, acceleration on the ground and in the air, jump speed, gravity going up and coming down, a short
window to still jump after running off a ledge, and a short buffer for a jump pressed just before landing.

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Run: move
    Run --> Idle: let go
    Idle --> Jump: jump
    Run --> Jump: jump
    Jump --> Fall: top of the jump
    Fall --> Land: touch ground
    Land --> Run: move (cancels the landing)
    Land --> Idle
    Jump --> Climb: ledge in reach
    Fall --> Climb: ledge in reach
    Climb --> Idle: pulled up onto the ledge
    Idle --> Dead: laser, spikes, inhabitant
    Run --> Dead
```

Ledges are found with two boxes in front of the player: one at hand height has to touch the ledge, one just
above it has to be empty. The ledge is locked in when the grab starts, and a short ray finds its real top, so
the climb lands on it even when the ground is one long sloped collider or the ledge is a moving platform.

The inhabitants share one base class (patrol, line of sight, calming down, dying) with a state machine per type:

```mermaid
stateDiagram-v2
    [*] --> Walk
    Walk --> Idle: walked long enough
    Idle --> Walk: waited long enough
    Walk --> Alert: sees the player
    Idle --> Alert: sees the player
    Alert --> Chase: alert played out
    Chase --> Attack: in reach
    Attack --> Attack: still in reach, swing again
    Attack --> Chase: player stepped away
    Chase --> Idle: lost sight of the player
```

The ranged inhabitant does the same up to Alert, then stands and throws, turning to face you before each throw.
Every animation starts when its state starts, so alerts and attacks always play through to the end, and the
melee attack can only hit during the swing.

All five laser types share one beam: it is cast from the emitter each frame, bounces off reflect barriers up to
the laser's limit, and whatever it ends on decides the result: a receiver is powered (and reaching one with the
last bounce solves the puzzle), the player or an inhabitant dies, a basic or bounce barrier breaks. Those rules are
covered by tests, because every puzzle depends on them.

Each level scene has a small settings object with its music and barrier counts, so levels can be renamed or
reordered without touching code. Moving platforms and the elevator are moved by physics, which carries the
player along without any special code.

## Optimization

Most of the weight was in the art, not the code.

- Textures were 99% of the old 3 GB build. 471 of the 539 sprites had a side that isn't a multiple of 4, and
  the GPU formats used on Windows and in browsers can only compress textures that are, so Unity quietly kept
  them raw. The animation frames were the worst: each one is a large canvas with the character in the middle.
  The sprites are now packed into sprite atlases (one per character, one per level's environment, props, UI),
  which compress and drop the empty space around each frame: 554 sprites in 39 compressed pages, about
  576 MB instead of 2.9 GB, and the art looks the same.
- The web build gets its own texture limits (2048 for level backgrounds, 1024 for characters, props and UI),
  which keeps the download and the browser's memory small enough for phones later.
- Music streams from disk on Windows instead of being unpacked into memory (a three-minute track is about
  36 MB unpacked), and stays compressed on the web.
- 139 unused assets (about 85 MB) were removed, found by following every reference from the levels.
- In the code: a gate that started a new coroutine every frame, bounce barriers that allocated a contact array
  on every physics step, animations looked up by name every frame, and lasers that started a new death every
  frame while touching the player.
- The web build uses Brotli compression with the decompression fallback itch.io needs. It went from about
  98 MB to about 52 MB.

## How it was made

Unity 6.3 LTS (it started on Unity 6.2) with the 2D Universal Render Pipeline, the Input System and Cinemachine.

We were a team of three. Nicole did all the sprite design and drew the title
font. Bareen painted all the level artwork. I wrote the story and did the programming and engine work.
We designed the levels together.

In 2026 I cleaned the project up with an AI coding agent (Claude): removing unused assets, fixing the import
settings, reworking the movement, the inhabitants and the lasers, adding gamepad and web support, and writing the tests.
The bugs found along the way are written up in [docs/BUGLOG.md](docs/BUGLOG.md), and the code structure in
[docs/architecture-review.md](docs/architecture-review.md).

## Credits

- Sprite design and the title font: Nicole.
- Level artwork: Bareen.
- Story, programming and engine work: me.
- Level design: all three of us.

Music

- Main menu, Levels 2 and 3: from *Free Dark Drones Mystery & Sci-fi Ambients Music Pack* by The Millan
  Brothers (Unity Asset Store).
- Levels 0 and 1 ("Fallen") and Level 4 ("Taurus"): from *Free - Sci-Fi and Cyberpunk Music Pack*
  (Unity Asset Store).
- I no longer have the sources for the prologue and epilogue themes or the sound effects. If one of them is
  yours, get in touch and I'll credit it properly.

The Unity Asset Store packs are used under the Unity Asset Store EULA. Liberation Sans, the fallback font
bundled with TextMesh Pro, is under the SIL Open Font License. Surface is a free, non-commercial student project.
