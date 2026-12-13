![Mechs on Beats](docs/press/title_landscape_1600x500.png)

# Mechs on Beats

A 2.5D neon beat-'em-up where the fight follows the music. Built in Unity 6 (URP, C#), playable in the browser on itch.io, on desktop and on phones.

**[Play it on itch.io](https://mubtasimsabik.itch.io/mechs-on-beats)**

You play Kruft, a scrappy old mech. Four mech bosses have kidnapped your two robot friends, and you chase them across the city rooftops, a factory and a foundry. There's a story mode (a tutorial and four stages, each ending in a boss) and a Gauntlet wave mode that unlocks once you finish the story.

I made it as a portfolio piece for a gameplay programming job. The first playable build took four days (30 Nov to 3 Dec 2026), and I kept polishing it after that.

## What makes it different: the beat

You can play the whole game without paying attention to the music. But every punch you throw on the beat hits harder, hits with a heavier freeze, sends the enemy further and lights the screen up. Land your combo's last hit on the beat and the enemy may drop a health pack.

The enemies play by the same rule. Every attack winds up so that it lands exactly on a beat, so after a while you stop watching for tells and start hearing them. Parry on the beat and the enemy is stunned for longer. In the factory stage, even the floor vents blast fire on the beat.

A few things had to be right for this to feel fair:

- **The beat comes from the actual song.** Each track has a beat map: I analyse the audio offline (spectral flux, autocorrelation for the tempo, then dynamic-programming beat tracking) and store every beat's timestamp. Songs that drift or change tempo still line up, because the game follows the recording, not a fixed BPM.
- **The clock runs on the music, not on game time.** Hit-stop works by freezing `Time.timeScale` for a moment on every hit. A beat clock counted in game time would slip off the song a little with each punch. `BeatClock` reads the audio playback position instead, so it never drifts.
- **You're judged when you press, not when the punch lands.** A heavy attack takes longer to connect than a jab. Judging at the press (±120 ms for the full bonus) means a well-timed button press always counts, whatever the move.
- **Enemy timing is scheduled in beats.** A wind-up is stretched or squeezed so the strike lands on the next beat. It's tracked in beat space, so hit-stop can't knock it out of sync.

The only rhythm aid on screen is a small ring at the top with an approach circle that closes on each beat.

## Controls

|          | Keyboard | Gamepad      | Phone             |
|----------|----------|--------------|-------------------|
| Move     | A / D    | Left stick   | On-screen stick   |
| Run      | Double-tap a direction | Double-push the stick | Double-push the stick |
| Punch    | J        | X            | X                 |
| Kick     | K        | Y            | Y                 |
| Block    | Hold L   | Hold B or RT | Hold B            |
| Parry    | Tap L    | Tap B or RT  | Tap B             |
| Jump     | Space    | A            | A                 |
| Pause    | Esc      | Start        | II                |

Combos: punch, punch, punch, or punch, kick, punch. In the air: punch, up + punch for an uppercut, kick for a flying kick.

## State machines

The player and every enemy run on the same small generic state machine, `StateMachine<TOwner>`. Each state is its own class with `Enter`, `Tick`, `FixedTick` and `Exit`, and each state decides when to leave. The Animator has no transitions at all: when the state changes, an `AnimationDriver` cross-fades to the Animator state with the same name. Code decides, the Animator only plays the animations.

**Player:**

```mermaid
stateDiagram-v2
    [*] --> Idle
    state Grounded {
        Idle --> Walk: move input
        Walk --> Run: double-tap direction
        Run --> Walk: let go / reverse
        Walk --> Idle: no input
        Run --> Idle: no input
    }
    Grounded --> Jump: jump (buffered)
    Grounded --> Fall: walked off / drop through
    Grounded --> Attack: punch or kick (buffered)
    Grounded --> Block: guard pressed
    Jump --> Fall: falling
    Fall --> Jump: jump in coyote time
    Fall --> Grounded: landed
    Jump --> AirAttack: punch / up+punch / kick
    Fall --> AirAttack: punch / up+punch / kick
    Attack --> Attack: next combo step
    Attack --> Grounded: swing done
    AirAttack --> Fall: swing done
    AirAttack --> Grounded: landed
    Block --> Parry: tap / hit in parry window
    Block --> Grounded: released / no stamina
    Parry --> Grounded: swing done
    Grounded --> Hitstun: hit / shoved / parried
    Attack --> Hitstun: hit / parried
    Hitstun --> Grounded: stun over
    Grounded --> Cutscene: dialogue, scripted move, death
    Cutscene --> Grounded: released
```

**Enemies** (grunts and bosses):

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Approach: spots Kruft / is hit
    Approach --> Patrol: lost him
    Approach --> Telegraph: in range + attack token
    Telegraph --> Attack: target beat reached
    Attack --> Approach: recovery done
    Approach --> Jump: he's higher / a gap / climb
    Jump --> Approach: landed
    Approach --> Parry: react / shove
    Approach --> Block: react
    Parry --> Approach: done
    Block --> Approach: done
    Approach --> Stagger: clean hit (no armour)
    Telegraph --> Stagger: hit
    Attack --> Stagger: hit / parried
    Approach --> KnockedDown: launched
    Stagger --> Approach: over
    KnockedDown --> Approach: got up
    Approach --> Dead: health 0
    Stagger --> Dead: health 0
    KnockedDown --> Dead: health 0
```

Some of the enemy logic around those states:

- At most two enemies hold an "attack token" at a time, so a crowd takes turns instead of piling on.
- Enemies spread out and flank instead of stacking on one side.
- Poise stops you from stun-locking an enemy forever: after a few staggers it breaks free and hits back.
- Enemies jump and climb to reach you on platforms, and they wait at the edge of a flame vent that's about to fire.

The rest of the game's flow (stage director, fights, boss intros, the final boss's phases, the tutorial, the Gauntlet) is written as smaller state machines too. [`docs/fsm.md`](docs/fsm.md) has all of them as diagrams.

## Optimization

The game ships as a WebGL build, so it has to run in a browser tab, on phones too.

- **No garbage during combat.** Physics queries use the `NonAlloc` versions, Animator and shader IDs are hashed once, and per-frame code has no LINQ or string building. A profiling pass found one real offender: reading Animator parameters copied the whole parameter array every frame for every walking enemy. It's cached now.
- **Pooling.** Hit sparks use the particle system as the pool (`Emit`), and the flying scrap and health packs come from pools. Gauntlet enemies are pooled too: each round's mechs are created ahead of time, one per frame, during the "ROUND n" card, so a wave never instantiates a rigged, animated mech mid-fight.
- **Web-specific fixes.** Browsers decode audio at their own sample rate, which made a sample-count clock run about 9% fast in Chrome, so the web build reads the playback time in seconds instead. Music is decoded on load, because streamed audio in the browser doesn't report a usable position. The web build uses a lighter quality level and caps character textures at 512, and Brotli compression has a fallback for hosts like itch.io.
- **Tests.** 79 EditMode tests cover the state machine, beat maths, beat-map analysis, input buffering, the run double-tap and stamina.

## How it was made

- Unity 6 with URP, and the new Input System for keyboard, gamepad and the on-screen phone controls.
- The shaders are hand-written HLSL: a neon-lit shader for the arena props and strips, an additive particle shader and a world-space tiled floor shader that pulses on the beat.
- Nothing in the scenes is placed by hand-editing Unity files. Every scene, prefab and Animator has an editor builder (menu `NRB/...`), so the level blockouts are reproducible code. An `AssetPostprocessor` sets the import rules for characters (Humanoid rigs, loops, no root motion), and a tool writes the hitbox and combo-window events into the animation clips from each attack's frame data.
- Attacks, enemy tuning, beat maps, dialogue and Gauntlet waves are all ScriptableObjects, so balancing happens in the editor without touching code.

I owned the design, the feel, the art direction, the dialogue and all the playtesting. Most of the code was written by an AI coding agent (Claude Code) working from a rulebook I wrote: one branch per feature, small commits, no hand-edited scene files, a compile check after every change, and every non-trivial bug written up in [`docs/BUGLOG.md`](docs/BUGLOG.md) with its cause and fix. My job was deciding what to build, judging whether it felt right, and sending it back when it didn't.

The [devlog](docs/devlog.md) walks through the four days in order.

## Credits

- Characters, mechs, animations and props: [Quaternius](https://quaternius.com) (CC0): Universal Base Characters, Universal Animation Library 1 & 2, Animated Mech Pack, Cyberpunk Game Kit. Licences in [`docs/credits`](docs/credits).
- Sound effects: [Kenney](https://kenney.nl) (CC0), plus a few custom sounds (the parry, the on-beat hit and the combo finisher).
- 2D art: made with Sprite Cook, processed in code.
- Music: see the itch.io page.
