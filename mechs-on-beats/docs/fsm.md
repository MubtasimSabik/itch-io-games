# State machines — Mechs on Beats

Two kinds of state machine run the game:

1. **Class-based FSMs** on the shared generic `StateMachine<TOwner>` (`Scripts/Core/StateMachine.cs`, EditMode-tested): the **player** and every **enemy**. Each state is a class (`State<TOwner>`: `Enter / Tick / FixedTick / Exit`) and owns its own exits by calling `Machine.ChangeState(...)`. No transition logic lives in the Animator: `AnimationDriver` listens to `StateChanged` and cross-fades to the Animator state with the same name. Re-entering the current state runs `Exit` + `Enter` (the combo uses this); `ChangeState` from `Exit` throws.
2. **Flow machines** driven by coroutines and flags: the beat clock, fights, stage and Gauntlet directors, cutscenes, Leela's finale, the friend bot, dormant enemies, hazards and pickups. They're not on the generic FSM because they're linear scripts with a few branches, but they are state machines all the same, and they're drawn here the same way.

Diagrams are Mermaid (`stateDiagram-v2`): they render on GitHub and in most Markdown viewers.

---

## 1. Player (`Scripts/Player`)

States: `Idle`, `Walk`, `Run` (the grounded trio share `GroundedState`), `Jump`, `Fall`, `Attack`, `AirAttack`, `DiveStomp`, `Block`, `Parry`, `Hitstun`, `Cutscene`.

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

    Grounded --> Jump: jump (buffered, needs stamina)
    Grounded --> Fall: walked off / drop through one-way
    Grounded --> Attack: punch or kick (buffered, needs stamina)
    Grounded --> Block: guard pressed (needs stamina)

    Jump --> Fall: vertical speed ≤ 0
    Fall --> Jump: jump inside coyote time
    Fall --> Grounded: landed

    Jump --> AirAttack: punch / up+punch / kick
    Fall --> AirAttack: punch / up+punch / kick
    Jump --> DiveStomp: down + punch
    Fall --> DiveStomp: down + punch

    Attack --> Attack: next combo step (J-J-J or J-K-J) / combo grace
    Attack --> Grounded: swing done
    Attack --> Fall: swing done in the air

    AirAttack --> Fall: swing done
    AirAttack --> Grounded: landed
    DiveStomp --> Fall: stomp connects (bounce)
    DiveStomp --> Grounded: landed + recovery

    Block --> Parry: released within guardTapTime (a tap)
    Block --> Parry: frontal hit inside the parry window
    Block --> Grounded: released / out of stamina
    Block --> Fall: lost footing
    Parry --> Grounded: swing done
    Parry --> Fall: swing done in the air

    Grounded --> Hitstun: hit / shoved / strike parried
    Jump --> Hitstun: hit
    Fall --> Hitstun: hit
    Attack --> Hitstun: hit / strike parried
    Block --> Hitstun: guard broken (no stamina)
    Hitstun --> Grounded: stun over
    Hitstun --> Fall: stun over in the air

    Grounded --> Cutscene: EnterCutscene (dialogue, scripted walk / leap / slide, death)
    Cutscene --> Grounded: ExitCutscene
    Cutscene --> Fall: ExitCutscene in the air
```

Notes
- **Input** is read in `Update` and buffered (`PlayerInputReader`): a press stays valid for the buffer window, so a punch in the last frames of a combo step chains. `PlayerControls` flags gate what's allowed (the tutorial unlocks them lesson by lesson; cutscenes set `None`).
- **Attack** is one state for every ground attack: combo steps 1-3 and the kick. Route A: Attack1 → Attack2 → Attack3; route B: Attack1 → Kick → Attack3. Re-entering the state starts the next step. On-beat is judged at the **button press**, not at contact.
- **Stamina** (Stage 1 on): punches and kicks cost only when they connect, a jump on take-off, a blocked hit 1. Without enough, the `Wants*` check fails and the state never starts (the bar flashes red).
- **Cutscene** is a full state: the player is invulnerable, plays a named pose (`Sit`, `Talk`, `Dead`...), and can be walked, leapt or slid by script (`CutsceneWalkTo`, `CutsceneLeap`, `CutsceneSlideTo`). Death in a stage enters it with the `Dead` pose; the StageDirector restarts the stage.
- Any state → `Hitstun` comes from `ReceiveHit` (damage, i-frames after), `Shove` (the enemy's anti-herding push) or `OnParried`. A **trade** (both hit each other the same frame) forces the player's own hitbox check first, so both land.

---

## 2. Enemy (`Scripts/Enemies`) — grunts and bosses

States: `Patrol`, `Approach`, `Telegraph`, `Attack`, `Jump`, `Parry`, `Block`, `Stagger`, `KnockedDown`, `Dead`.

```mermaid
stateDiagram-v2
    [*] --> Patrol: Start()

    Patrol --> Approach: spotted Kruft (sight cone / heard behind) or got hit
    Approach --> Patrol: lost him for loseTime (never in the Gauntlet)

    Approach --> Telegraph: in range + reachable + off cooldown + attack token
    Telegraph --> Attack: target beat reached (strike lands ON the beat)
    Attack --> Approach: recovery done (token released)

    Approach --> Jump: he's higher (jump to him / climb a platform first) or a gap
    Jump --> Approach: landed

    Approach --> Parry: reactive guard (parry share) / shove after pushTolerance
    Approach --> Block: reactive guard
    Telegraph --> Parry: reactive guard
    Telegraph --> Block: reactive guard
    Parry --> Approach: swing done
    Block --> Approach: block time over

    Approach --> Stagger: clean grounded hit (unless armoured)
    Telegraph --> Stagger: hit (wind-up interrupted)
    Attack --> Stagger: hit, or strike parried by Kruft
    Approach --> KnockedDown: launched (uppercut / hit while airborne)
    Stagger --> KnockedDown: launched
    KnockedDown --> KnockedDown: juggled
    Stagger --> Approach: stagger time over
    KnockedDown --> Approach: landed + get-up time

    Approach --> Dead: health 0
    Stagger --> Dead: health 0
    KnockedDown --> Dead: health 0
    Dead --> [*]: grunt switched off / boss body kept (keepBody)
```

Notes
- **Beat-synced attacks:** `Telegraph` picks the first beat at least `minWindup` away, tracks it in beat space (hit-stop can't desync it), stretches the wind-up animation over the gap, and the strike resumes the clip at its auto-detected impact frame on the beat. Leap attacks (Leela, George) take off `leapAirTime` before the beat so the **landing** is the strike.
- **Attack tokens** (`AttackTokenManager`): at most 2 enemies attack at once; the rest hold distance, queue behind allies on their own level (`crowdSpacing`), or **flank** through Kruft to his empty side.
- **Poise:** after `poise` staggers within `poiseWindow`, the next clean hit doesn't stagger: the enemy breaks free with `armorTime` of armour and strikes back. The head indicator shows a **spinning star** while staggered.
- **Jump / climb:** one-way platforms are solid from above only, per platform. Out of reach while Kruft stands up high, an enemy closes in (no flanking), jumps straight to him if it can, otherwise hops onto the reachable surface that gets it highest towards him and tries again. `StaysOnLevel` (Stage 4's tiers) disables jumping, dropping and walking off ledges.
- **Fire:** in Approach and Patrol, `AvoidFire` reads every flame vent's column and beat timing: it waits at the edge rather than enter a column that would burst before it's across, and hurries out of one about to burst.
- **Story hold:** while a cutscene holds the player (`StoryLock`), every enemy drops its attack or guard and stands idle in Approach (reeling, downed and dead ones finish first); afterwards it re-enters its state and waits 0.6 s before attacking.

### 2b. Enemy awareness (status icon, layered on the FSM)

```mermaid
stateDiagram-v2
    [*] --> Unaware
    Unaware --> Spotted: sees / hears Kruft, or is hit
    Spotted --> Angry: after spottedIconTime
    Angry --> Hurt: health ≤ lowHealthFraction
    Angry --> Stunned: Stagger state
    Stunned --> Angry: stagger over
    Angry --> Lost: out of sight for loseTime
    Lost --> Unaware: after lostIconTime
    note right of Spotted: icon "!"
    note right of Angry: anger mark
    note right of Hurt: gear
    note right of Stunned: spinning star
    note right of Lost: "?"
```

### 2c. Dormant enemy (`Level/DormantEnemy`) — bosses before their intro, the tutorial's Leela

```mermaid
stateDiagram-v2
    [*] --> Dormant: Awake (AI off, idle, can't be hurt)
    Dormant --> Armed: Arm() (tutorial: hittable, still passive)
    Armed --> Awake: first hit lands
    Dormant --> Awake: Wake() (boss intro talk ends)
    Awake --> Paused: SetPaused(true) (tutorial dialogue)
    Paused --> Awake: SetPaused(false)
    Dormant --> Actor: BecomeActor() (moved by a cutscene)
```

---

## 3. Beat clock (`Core/BeatClock`)

```mermaid
stateDiagram-v2
    [*] --> Stopped
    Stopped --> Waiting: scene loaded (web: needs a user gesture)
    Waiting --> Playing: SongStarter (menu click counted as the gesture)
    Playing --> Paused: pause menu (song paused, dsp start shifted)
    Paused --> Playing: resume
    Playing --> Playing: PlaySong(map) - switch track (villain music, Stage 4 fight, Gauntlet rounds)
    Playing --> Stopped: StopSong()

    state Playing {
        [*] --> Desktop
        [*] --> Web
        Desktop: dspTime + PlayScheduled, smoothed
        Web: AudioSource.time, smoothed
        Web --> Decoding: clip still loading
        Decoding --> Web: clip loaded
        Web --> RealtimeFallback: position stalled 1 s
    }
```

Every frame while playing: raw audio time → smoothed estimate (snaps if > 100 ms off) → minus the platform latency (web +43 ms) → song position in **beats** through the song's `BeatMap` (analysed beat timestamps + per-song offset) → `OnBeat` / `OnBar` events for every beat crossed. Loops re-anchor to whole beats.

---

## 4. Fights and stages (`Scripts/Level`)

### 4a. Encounter — one gated fight

```mermaid
stateDiagram-v2
    [*] --> Waiting: enemies patrol (or hidden, for an ambush)
    Waiting --> Fighting: Kruft walks into the trigger / Begin() (boss intro, tier landing)
    Waiting --> Cleared: Begin() with every enemy already dead
    Fighting --> Cleared: every enemy under the fight is dead
    note right of Fighting: gates closed, camera locked to the arena (stretched to gates + trigger), enemies made aware
    note right of Cleared: gates open, camera freed, Cleared event
```

### 4b. StageDirector — a story stage

```mermaid
stateDiagram-v2
    [*] --> TitleCard: fresh run
    [*] --> Arrive: retry (title skipped)
    TitleCard --> Arrive: card starts revealing
    Arrive --> Opening: DropIn landed / WalkIn reached walkInToX
    Arrive --> Play: no opening line, or a retry
    Opening --> Play: opening lines done
    Play --> Play: a fight cleared (GO! >>)
    Play --> BossOutro: last fight (the boss) cleared
    BossOutro --> Exit: defeat lines / rescue / ending done (GO! >>; nothing after Leela)
    Exit --> [*]: StageExit trigger - fade, next scene
    Play --> Dead: Kruft's health 0
    Dead --> Restart: Dead pose, deathPause, "ugh.. respawn.."
    Restart --> [*]: reload the scene (IsRetry: intros skipped)
```

A story stage saves itself as the main menu's **CONTINUE** point when it starts.

### 4c. Boss intro (`Story/BossIntroCutscene`)

```mermaid
stateDiagram-v2
    [*] --> Dormant
    Dormant --> Talking: boss 30% into the screen and Kruft grounded
    Dormant --> Waking: same, on a retry (talk skipped)
    Talking --> Waking: lines done (fight song switches here, Stage 4)
    Waking --> Fight: boss + companions wake, fight.Begin()
```

---

## 5. Leela's finale (`Story/LeelaFinale`, Stage 4)

```mermaid
stateDiagram-v2
    [*] --> Phase1: intro talk ends, Leela fights on the floor
    Phase1 --> Settling: health below 250
    Settling --> Retreat: her move / knockdown finished, Kruft grounded
    note right of Settling: no new attacks, untouchable
    Retreat --> TowerDrop: "*Huff Huff*", runs to the lift
    TowerDrop --> Level1: lift rides up, three tiers crash down
    Level1 --> Level2: every level-1 grunt down (wave 2 drops in, step + pack appear)
    Level2 --> Top: every level-2 grunt down (wave 3 drops in, step + pack appear)
    Top --> Return: every top grunt down (top level stays locked)
    Return --> Phase2: "I have healed enough!", full health, leaps down with two escorts
    Phase2 --> Ending: Leela and escorts beaten
    Ending --> [*]: cage breaks, Mackie joins, walk home, end card, main menu
```

Each tier's fight starts only when Kruft is **standing** on it (`LockLevels`): its gates (end walls + a solid floor) close until its grunts are down, and those grunts never leave their level.

---

## 6. Gauntlet (`Level/GauntletDirector`)

```mermaid
stateDiagram-v2
    [*] --> RoundStart: fresh run (round 1) / retry (checkpoint round)
    RoundStart --> Wave: layout + music for the round, ROUND n card
    Wave --> Spawning: WAVE n / BOSS card
    Spawning --> Spawning: drop in from the sides, at most 4 alive
    Spawning --> Breather: everyone in this wave dead
    Breather --> Wave: next wave (3 s)
    Breather --> RoundClear: boss wave beaten
    RoundClear --> RoundStart: pack (+stamina), 5 s, bodies cleared, next layout
    RoundClear --> Clear: last round
    Clear --> [*]: GAUNTLET CLEAR, best wave saved, main menu
    Wave --> Dead: Kruft dies
    Dead --> RoundStart: scene reload, same round
```

---

## 7. Tutorial (`Story/TutorialDirector` + `IntroCutscene` + `KidnapCutscene`)

```mermaid
stateDiagram-v2
    [*] --> TitleCard: THE WORKSHOP
    TitleCard --> Intro: Kruft in the chair, Mackie flies in
    Intro --> Move: A D to move (to the bag)
    Move --> PunchKick: J punch, K kick on the bag
    PunchKick --> OnBeat: beat ring fades in, judging on
    OnBeat --> ComboJJJ: first on-beat hit
    ComboJJJ --> ComboJKJ: J-J-J landed
    ComboJKJ --> Medpack: J-K-J breaks the bag, pack drops
    Medpack --> OldMech: auto-walk to the pack, health bar appears
    OldMech --> Block: Leela kicks back
    Block --> Parry: 2 blocked kicks
    Parry --> Kidnap: 2 parries, she goes down
    Kidnap --> Jump: villains crash in, bots taken, wall blown, floor breaks
    Jump --> RunBack: fell in the chasm
    RunBack --> RunJump: ran back
    RunJump --> RunBack: fell again
    Jump --> Beatdown: across
    RunJump --> Beatdown: across
    Beatdown --> [*]: "Time for a beatdown!", hop down to Stage 1
```

---

## 8. Small machines

### Chez, the friend bot (`Friends/FriendFollower`)

```mermaid
stateDiagram-v2
    [*] --> Off: caged (Stage 2)
    Off --> Follow: rescue ends
    Follow --> Hop: step / gap ahead (Kruft past it)
    Hop --> Follow: landed
    Follow --> Pop: lost (22 m behind, 8 m below, stuck 1 s)
    Pop --> Follow: reappears behind Kruft
    Follow --> Cower: any fight on
    Cower --> JoinLevel: Kruft fighting on another level
    JoinLevel --> Cower: hopped / popped to him
    Cower --> Follow: fight won
    Follow --> Scripted: ending (walked to the cage)
    Scripted --> Follow: walk home
```

### Flame vent (`Level/FlameVent`, Stage 3)

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Warn: the beat before its burst beat (glow)
    Warn --> Burst: its beat (everyBeats, phase)
    Burst --> Fading: activeTime over (hitbox off)
    Fading --> Idle: glow faded
```

### Health pack (`Combat/HealthPack`)

```mermaid
stateDiagram-v2
    [*] --> Pooled
    Pooled --> Flying: Spawn (finisher drop, chance drop, placed, boss reward)
    Flying --> Resting: landed (bobs, spins)
    Resting --> Blinking: last blinkTime seconds
    Blinking --> Pooled: lifetime over
    Resting --> Pooled: picked up (+25 HP, + full stamina if a step pack)
    Blinking --> Pooled: picked up
```

### Main menu (`UI/MainMenu`)

```mermaid
stateDiagram-v2
    [*] --> Notice: first time this session (controls notice)
    [*] --> Menu
    Notice --> Menu: 3.5 s or any key
    Menu --> Options: OPTIONS
    Options --> Controls: CONTROLS (Keyboard / Gamepad tabs)
    Controls --> Options: Back
    Options --> Menu: Back
    Menu --> Story: STORY (or CONTINUE / NEW GAME)
    Menu --> Gauntlet: GAUNTLET (after the story)
```
