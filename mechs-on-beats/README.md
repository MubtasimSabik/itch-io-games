![Mechs on Beats](docs/press/title_landscape_1600x500.png)

# Mechs on Beats

A 2.5D neon rhythm beat-'em-up made in **Unity 6 (URP, C#)** in four days, 30 Nov – 3 Dec 2026, and shipped as a WebGL build on itch.io. A portfolio piece for a gameplay programming role.

You're Kruft, a scrappy mech whose two robot friends have been kidnapped by four mech bosses. You fight to the music: everything works off the beat, but hits **on** the beat hit harder, glow brighter and launch further, and every enemy attack lands on the beat, so you can learn to read a fight by ear.

**Contents:** a story campaign (tutorial + 4 stages, each ending in a boss), a Gauntlet wave mode unlocked after the story, keyboard and gamepad support.

- 📖 **[Devlog](docs/devlog.md)** — the four days in order: what was built, the design calls, the bugs.
- 🔀 **[State machines](docs/fsm.md)** — every state machine in the game as a diagram.
- 🐞 **[Bug log](docs/BUGLOG.md)** — 22 bugs, each with symptom → cause → fix → verification.

---

## Controls

|          | Keyboard  | Gamepad        |
|----------|-----------|----------------|
| Movement | ← A D →   | ← LS →         |
| Punch    | J         | X              |
| Kick     | K         | Y              |
| Block    | Hold L    | Hold B or RT   |
| Parry    | Tap L     | Tap B or RT    |
| Jump     | Space     | A              |

Double-tap a direction to run. In the air: punch, Up + punch for an uppercut, kick for a flying kick, Down + punch for a dive stomp. Pause: Esc / Start.

---

## How it works

### One generic state machine

The player and every enemy run on one generic, class-based FSM, `StateMachine<TOwner>` (`Assets/_Project/Scripts/Core`). Each state is a class with `Enter / Tick / FixedTick / Exit` and owns its own exits. The Animator holds **no** transition logic: an `AnimationDriver` hears "state changed" and cross-fades to the Animator state with the same name, so the FSM drives and the Animator only displays.

**Player** (12 states):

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
    Jump --> DiveStomp: down + punch
    Fall --> DiveStomp: down + punch
    Attack --> Attack: next combo step
    Attack --> Grounded: swing done
    AirAttack --> Fall: swing done
    AirAttack --> Grounded: landed
    DiveStomp --> Fall: connects (bounce)
    DiveStomp --> Grounded: landed
    Block --> Parry: tap / hit in parry window
    Block --> Grounded: released / no stamina
    Parry --> Grounded: swing done
    Grounded --> Hitstun: hit / shoved / parried
    Attack --> Hitstun: hit / parried
    Hitstun --> Grounded: stun over
    Grounded --> Cutscene: dialogue, scripted move, death
    Cutscene --> Grounded: released
```

**Enemy** (10 states, grunts and bosses):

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

[`docs/fsm.md`](docs/fsm.md) has both in full with notes, plus 13 flow machines (beat clock, fights, stage director, boss intros, the final boss's multi-phase finale, Gauntlet, tutorial, the friend bot, hazards, pickups, menus).

### A beat clock on the music's time

`BeatClock` reads the **music's own playback position**, not game time. Hit-stop (the brief freeze when a punch lands, done by dropping `Time.timeScale`) freezes the game but not the music, so a clock counted in game time would drift off the song with every hit; this one can't. Each song ships with a **beat map**, an offline analysis that stores every beat's timestamp, so the beat follows the real song instead of a fixed BPM. Each song has its own tuned offset, plus one fixed web latency measured in the browser.

**Enemy attacks are scheduled in beat space:** a wind-up is stretched so the strike lands exactly on the next beat. On-beat player hits are judged at the **button press** (±120 ms full bonus), so an attack's startup frames don't push a well-timed press off the beat.

### Data-driven combat and an asset pipeline

- **Attacks are data:** an `AttackData` asset holds an attack's frame data (startup / active / recovery), hitbox, damage, knockback, hit-stop and on-beat multipliers. A tool writes hitbox-on, hitbox-off and combo-window events into the animation clips from that data.
- **Import rules** live in an `AssetPostprocessor`: Humanoid rigs, loop flags, no root motion.
- **Animator controllers are generated by code.**
- **Every scene, prefab and animator has an editor builder** (menu `NRB/…`), so the level blockouts are reproducible code. An **Enemy Overview** window shows every enemy's tuning in one editable table.

### Enemy AI

- **Crowds:** attack tokens (at most 2 enemies attack at once); bodies pass through each other and enemies spread out by flanking.
- **Toughness:** poise breaks stun-locks; simultaneous hits trade.
- **Movement:** awareness with a sight cone. Enemies jump and climb in hops to reach a player standing up high, and read flame vents' beat timing to stay out of the fire.

---

## Project layout

```
Assets/_Project/
  Scripts/   Core (state machine, beat clock), Player, Enemies, Combat, Level, Story, Friends, FX, UI
  Editor/    scene / prefab / animator builders, import rules, tuning window
  Data/      ScriptableObjects: attacks, enemy tunings, feel tuning, beat maps, dialogue, Gauntlet waves
  Tests/     EditMode tests (77): state machine, beat maths, beat-map analysis, input buffer, stamina…
docs/        devlog, state machines, bug log, level design docs, credits, press images
Tools/       Python helpers (icon / title art, backdrop grading, audio)
```

## How it was made

One developer owned the design, feel, art direction and playtesting. An AI coding agent (Claude Code) wrote most of the code against a written rulebook ([`AGENTS.md`](AGENTS.md)): feature branches with `--no-ff` merges and Conventional Commits, no hand-edited Unity YAML, a compile check after every change, and every non-trivial bug logged with its cause. 224 commits over four days.

## Credits

- Characters, mechs, animations and props: [Quaternius](https://quaternius.com) (CC0): Universal Base Characters, Universal Animation Library 1 & 2, Animated Mech Pack, Cyberpunk Game Kit. Licences in [`docs/credits`](docs/credits).
- Sound effects: [Kenney](https://kenney.nl) (CC0) and the developer.
- 2D art: made with Sprite Cook, processed in code.
- Music: see the itch.io page.
