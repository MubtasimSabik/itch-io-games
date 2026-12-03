# Mechs on Beats — devlog

A 2.5D neon rhythm beat-'em-up made in Unity 6 (URP) in four days, 30 Nov – 3 Dec 2026, as a portfolio piece for a Junior Gameplay Programmer application. Playable as a WebGL build on itch.io.

**How it was made:** one developer owning design, feel and art direction, with an AI coding agent (Claude Code) writing most of the code against a written rulebook (`AGENTS.md`). The developer playtested every change, tuned feel in the editor and made every design call; the agent implemented, explained what to try, kept the docs and the bug log, and never shipped without a compile check. 223 commits on feature branches, each merged with `--no-ff`.

**The pitch:** you're Kruft, a scrappy mech whose two robot friends get kidnapped by four mech bosses. You fight to the music: everything still works off the beat, but hits **on** the beat hit harder, pop brighter and juggle further, and every enemy attack lands on the beat, so you can learn to read the fight by ear.

---

## Day 1 — Sun 30 Nov: foundations, movement, the first punch

**Setup.** Unity 6 LTS, URP, Web target, linear colour. A strict folder layout, three assembly definitions (runtime, editor, EditMode tests), Git with LFS for art and audio, and MCP for Unity so the agent could drive the editor: create objects, read the console, run tests. Rule one: never hand-edit scene or prefab YAML. Anything reproducible gets an editor menu builder under `NRB/…`.

**The spine: one generic state machine.** `StateMachine<TOwner>` with class-based states (`Enter / Tick / FixedTick / Exit`), each state owning its exits. It was the first thing written, with EditMode tests, and both the player and every enemy run on it. The Animator holds no transition logic: an `AnimationDriver` hears "state changed" and cross-fades to the Animator state of the same name. The F1 overlay prints every character's current state over its head.

**The beat clock.** `BeatClock` runs on the audio clock (`dspTime` + `PlayScheduled` on desktop), not on game time, so hit-stop, which freezes `Time.timeScale`, can never knock the beat out of sync. A smoothed estimate follows the audio clock's chunky updates, and the API answers the questions combat needs: how far am I from the nearest beat, how accurate was that, how long until the next one.

**Movement.** A Rigidbody locked to the XY plane with custom gravity (heavier on the way down), coyote time, a jump buffer, variable jump height and one-way platforms. The first bug of the project: an air dash onto a one-way platform slid the player in and dropped them through. Fixed with a ledge assist, and the first `BUGLOG.md` entry. The dash was later cut by the developer; its button became guard.

**The asset pipeline.** Quaternius CC0 characters and the Universal Animation Library. An `AssetPostprocessor` enforces import rules (Humanoid rig, loop flags, no root motion), a builder generates the Animator from code, and attack timing lives in data: each `AttackData` ScriptableObject holds startup, active and recovery frames, and a sync tool writes hitbox-on, hitbox-off and combo-window events into the clips. Change the frame data, re-sync, rebuild, done. Two rig bugs went into the log: copying one avatar across animation packs corrupted the leg bones, and the cyberpunk character's feet were IK controls outside the leg chain (fixed by mapping the shin ends as feet, with a component snapping the real feet to them).

**Combat.** A 3-hit combo with an input buffer, free-flow targeting (turn to the nearest enemy in the held direction), hit-stop, knockback, hit flash, screen shake. An uppercut finisher, a kick on its own button, air attacks (punch, uppercut, flying kick) and an experimental dive stomp that bounces. Block and parry for the player and enemies through shared rules; the parry is a backhand swing on an arms-only animation layer over idle legs, and the block uses IK to put both fists in front of the face.

**The first enemy.** A mech grunt with beat-synced telegraphs: its wind-up is timed so the strike lands exactly on the next beat. Attack tokens cap how many enemies swing at once. By midnight the roster was designed: Stan (all-rounder), Mike (puncher), George (stomper), Leela (kicker).

## Day 2 — Mon 1 Dec: juice, the web, the bosses

**Health, and a design reversal.** A hit-count health model (7 hits, full combo +1) was built and scrapped within the hour by the developer: the game is beat-driven, so on-beat damage has to matter. Back to continuous HP, with on-beat hits doing ×1.5.

**First web build: a blank screen.** It ran until the first punch, then went black while the music played on. The browser decodes audio asynchronously, so the clip reported zero length, the loop maths divided by zero, and NaN spread from the beat clock into the camera shake and the canvas. Fixed by waiting for a real clip length, plus a footer-less web template so itch.io's embed doesn't crop the bottom.

**Feel.** Hit sparks (warm metal, brighter on the beat), flying scrap (pooled board and gear pieces from the cyberpunk kit), a hand-written URP shader with a beat-driven glow, bloom, and a chromatic-aberration kick on on-beat hits. The combo opened up: Attack1 → Kick → Attack3 as a second route, a short combo grace between steps, much lighter knockback on the early hits so the finisher connects, and kill launches: an on-beat or combo kill throws the body, and both together send it flying in a burst of scrap. Developer-supplied sounds for on-beat, parry and the finisher. An F2 hitbox view in the Game view (live boxes red, landed hits yellow, whiffs white) found the next bug immediately: grounded staggers popped the enemy up, so the next combo hit counted as airborne and launched it.

**Menus.** A neon main menu, pause menu and options (main, music and FX volume; music and FX floor at 20% so only Main mutes). The game got its name: Mechs on Beats.

**The bosses and the grunts.** The four boss mechs from the textured pack exports, with leap attacks (Leela and George jump at you and the landing is the strike, on the beat). The textured exports turned out to lack the leaf bones a Humanoid foot needs, so Mike borrows the flat rig with the textured mesh swapped on and bones rebound by name. Then eighteen colour-variant grunts from the pack's textures, later pruned by the developer to twelve (each mech's stage 1–3 version), each with its own tuning asset. Enemies gained patrol and awareness (sight cone in front, short hearing range behind) and a head icon showing their mood: ! when they spot you, an anger mark, a gear when hurt, ? when they lose you. Grunts killed by an on-beat finisher drop a health pack.

**The story.** That evening the developer designed the whole story: the tutorial is Kruft's house, Leela poses as a training dummy, then the four villains crash through the roof and steal his robot butler Mackie and Mackie's little buddy Chez. Built the same night: the tutorial room, an intro cutscene with a dialogue box and portraits, and lesson-by-lesson control unlocks.

**The beat, properly.** Each song got a **beat map**: an offline analysis (band spectral flux, autocorrelation tempo, dynamic-programming beat tracking) that writes every beat's timestamp into an asset that ships with the build, so the beat follows the real song, not a fixed BPM. Its first run locked onto the hi-hats, half a beat late, and drifted on an uneven track; both fixed and logged. The developer decided players never calibrate: each song carries its own offset, tuned in the editor with an F1 tap tool, plus one fixed web latency.

## Day 3 — Tue 2 Dec: the whole game

**The tutorial, end to end.** The beat display became one soft ring with an approach ring that closes in on the beat. On-beat is judged at the button press (a punch pressed on the beat counts even though its startup takes 80–280 ms) with a wider window (±120 ms full, ±200 ms edge). The lessons: move, punch and kick the bag, the beat ring fades in, hit on the beat, J-J-J, J-K-J (which bursts the bag), the medpack, then Leela as the "old mech" teaching block and parry. Then the kidnapping cutscene (villains through the roof, the wall blown out, the floor breaking under Kruft), the chasm-jump lesson, and the hop down into Stage 1. Plus a camera with framing, a facing lead, calm jumps, combat framing and a punch-in on on-beat hits.

**Four stages in one day**, each with a design doc (written with a level-designer brief: intent, layout sketch, encounter table, pacing chart) and an editor builder that is the blockout:
- **Stage 1, The Streets** (street to rooftops): gated fights that close magenta gates and lock the camera, a stage director (arrival, prompts, exit), a seamless faded scene change preloaded during the tutorial's last line, the developer's metal tile on a hand-written box-mapped shader so blocks of any size never stretch, a neon skyline far behind for parallax, and Boss George's talk once he's 30% into the screen.
- **Stage 2, The Rooftops**: chasms (fall in and lose 10 HP; enemies that fall in die), Boss Mike, Chez in a cage, a cage-burst rescue, and Chez following Kruft afterwards and cowering at the back of the room during fights.
- **Stage 3, The Factory**: beat-synced flame vents that glow on the beat before and burst on the beat, ending in a rolling wave of three vents down the assembly line. Boss Stan.
- **Stage 4, the foundry**: Leela's finale (Day 4 below).
- Indoor backdrops: the first graded pictures were rejected as busy and visibly repeating; the developer's second minimalist neon line-art pair is shown once, unmodified, 400 m back.

**Enemies grew up.** Bodies pass through each other and the player, and enemies spread out by flanking instead (the developer had been herding them all to one side). Every bot and boss can jump: onto platforms, across gaps, down through one-way platforms. Poise breaks stun-locks: after three staggers in a window, the next hit doesn't stagger, the enemy shrugs it off and swings back. Simultaneous hits trade. A spinning star on the status icon shows a stun.

**Stamina** (70 max; punch 15, kick 10, jump 5, blocked hit 1; regenerating 7/s), paid only when a strike connects, off in the tutorial. **Death**: Kruft collapses and says "ugh.. respawn..", then the stage restarts. **Cutscenes hold every enemy** (the developer's grunts were attacking George's guests mid-dialogue). **Boss bodies stay down.** An **Enemy Overview** editor window shows every enemy's tuning in one table, with any stat weaker than the previous stage's tinted orange. It immediately exposed Boss Stan dealing no damage: his attacks pointed at deleted grunt data.

## Day 4 — Wed 3 Dec (into the night): the finale, the Gauntlet, shipping

**Leela's finale**, the hardest set piece:
1. She fights on the floor.
2. Below a threshold, she breaks off and rides a lift up beside Mackie's cage while a three-tier tower crashes down.
3. You clear it level by level. Each wave drops in once the level below is cleared, you're locked onto each level while it fights, and every step up carries a pack that refills health and stamina.
4. She leaps back down with two escorts, fully healed.

Then the ending: Kruft and Chez walk up to the cage, it bursts, Mackie drops between them, they walk home, and "Thank you for playing this demo".

It produced a run of bugs, each logged:
- **Riding tier grunts fell to the floor.** Rigidbody interpolation kept writing their old physics pose back over the transform, so they hovered at the drop height, then fell 24 m through the thin tier floors.
- **Leela froze lying down for her whole retreat.** The retreat started from `Health.Changed`, which fires inside the damage call, before the hit's knockdown is applied. It saw her standing, switched off her AI, and the knockdown then played on a body with no AI left to get up. The fix waits a frame; the lesson is about events raised mid-operation.
- **Grunts landing on a one-way platform fell straight through.** The landing sank them past a 5 cm "you're below it" margin before the contact pushed them out.
- **Grunts stood staring up at Kruft on platforms they could reach.** They held a "wait your turn" distance outside jump range, the flanking branch skipped the jump check, and there was no plan B for anything higher than one jump. Now they climb in hops.

**Fire.** Vents were first made player-only because grunts walked into them. Then they were made smart instead: enemies read each vent's beat timing, wait at the edge or step out before it bursts, and only burn when you knock them in.

**Gauntlet mode**: the Sandbox arena copied and dressed in neon, 4 rounds of 3 grunt waves and a boss (George, Mike, Stan, Leela). The platform layout and music change each round. At most 4 enemies on screen, the rest dropping in as others fall. Death restarts the round, and the best wave is saved. It unlocks after the story.

**Shipping polish.**
- Retries skip the intro talks.
- Continue / New Game on the main menu.
- A separate prompt box for the stages; the tutorial's had been widened for its long instructions.
- Gamepad-aware prompts and a Keyboard | Gamepad control map in Options.
- A startup controls notice, and title music.

**The web beat, the last boss fight.**
1. A top-to-bottom audit for the web build found the clock dividing the audio position in samples by the clip's 44.1 kHz rate, while browsers decode at their own rate (often 48 kHz), so it ran about 9% fast. It also found the music set to Streaming, which isn't a Web load type.
2. Switching the music to Compressed In Memory, as Unity's docs recommend for web music, made it worse: on the web that plays through a media element whose position never moves, and a development build showed the clock frozen at 0 s.
3. The fix: music decoded on load (Web Audio buffers report their position precisely), the clock reading time in seconds, and a safety net that times the song from real time if the audio position ever stalls.
4. The developer then measured every stage in a development web build with the tap tool. Four songs agreed at -17 ms, so the web latency went from 60 to 43 ms. One song was 90 ms off on its own and got its own offset.

**Release prep.** Development Build was still ticked and would have shipped every debug button. Also: decompression fallback on for itch.io, exceptions trimmed, debug overlays off by default and compiled out of release, and character textures capped at 512 px on the web, saving about 60 MB of texture data. A last-minute bug: Stan's defeat line was silent in the build. It had been wired by an editor helper while another scene was open, so its links to the player and dialogue box crossed scenes and were dropped on save. The helper now only searches the cutscene's own scene, and every cutscene finds missing links itself.

---

## By the numbers

| | |
|---|---|
| Days | 4 |
| Commits | 223 (feature branches, `--no-ff` merges) |
| Scenes | Main menu, Tutorial, 4 stages, Gauntlet |
| Enemies | 4 bosses, 12 grunts (4 mechs × 3 stages) |
| Player moves | 3-hit combo, two combo routes, kick, air punch / uppercut / flying kick, dive stomp, block, parry, run, jump |
| State machines | player (12 states), enemy (10 states) on one generic FSM, plus 13 flow machines (`docs/fsm.md`) |
| EditMode tests | 77 (FSM, beat maths, beat-map analysis, input buffer, stamina, combo maths…) |
| Bug log entries | 22, each symptom → cause → fix → verification (`docs/BUGLOG.md`) |

## What I'd point an interviewer at

- **One generic FSM** for very different actors, with transitions owned by states and the Animator as a display only.
- **Music time vs game time:** a beat clock on the audio clock, immune to hit-stop; beat maps from offline analysis; enemy attacks scheduled in beat space.
- **Data-driven combat:** frame data in ScriptableObjects, written into animation events by a tool.
- **Editor tooling as the level pipeline:** every scene, prefab and animator has a rebuildable builder, plus a tuning overview window.
- **The bug log:** the frozen web clock, the mid-hit event, the interpolation that held bodies in mid-air, the cross-scene links lost on save. Each is a story with a cause and a lesson.

## Credits

Characters, mechs, animations and kit props: Quaternius (CC0). SFX: Kenney (CC0) and the developer. Music: see the README. 2D art: generated with Sprite Cook, processed in code.
