# Bug log

Non-trivial bugs, one entry each. These become interview stories.

## Template

### YYYY-MM-DD — short title
- **Symptom:** what you saw
- **Cause:** why it happened
- **Fix:** what changed (commit/PR)
- **Verified by:** test, repro steps, profiler capture

### 2026-11-30 — Air dash onto a one-way platform falls through it
- **Symptom:** Jumping toward a platform and dashing at the top of the jump often slid the player into the platform and then dropped them through it, instead of landing on top. Reported in playtest as "the timing is off".
- **Cause:** One-way platforms only become solid once the player's feet are above the platform top (that's how you jump up through them). A dash freezes vertical speed, so a dash started with the feet even a few cm below the top carried the capsule *inside* the platform with collision still off. When the dash ended, the player was already below the top and kept falling.
- **Fix:** Ledge assist in `PlayerController.UpdateOneWayCollisions`: when not rising, not dropping through, horizontally over the platform and with feet within `MovementTuning.platformSnapUpHeight` (0.45 m) below its top, snap the body up onto the top and clear downward velocity. Tunable, 0 disables.
- **Verified by:** Playtest in Sandbox: repeated jump + dash onto each platform from below the top edge.

### 2026-11-30 — Animation clips imported with a corrupted leg rig
- **Symptom:** Console on reimport: `Rig Error: Copied Avatar Rig Configuration mis-match. Bone length in copied configuration does not match position in animation file` for thighs, calves, feet (up to 50 mm).
- **Cause:** The import rule made the UAL animation FBX copy the Superhero base model's avatar. The animation packs' skeleton has different leg proportions, so the copied avatar's bone lengths didn't match the clips.
- **Fix:** `AnimationImportPostprocessor` now builds each animation pack's avatar from its own skeleton (`CreateFromThisModel`). Humanoid retargeting maps pack avatar → character avatar at runtime, which is what it's for.
- **Verified by:** `NRB/Reimport Characters` with a cleared console: no rig errors; all three avatars report valid + human.

### 2026-11-30 — Cyberpunk character can't become Humanoid ("Required human bone 'LeftFoot' not found")
- **Symptom:** Importing the Cyberpunk Game Kit character as Humanoid failed; the avatar was valid but not human.
- **Cause:** In that rig the feet are IK control bones parented to `Root`, not children of the shins. Humanoid requires Foot under LowerLeg, so auto-mapping can't find feet.
- **Fix:** Explicit bone map for `Cyber_*` models in the postprocessor, mapping the shin end bones (`LowerLeg.L_end`/`.R_end`) as feet. New `FootFollower` component moves the real (skinned) foot bones to the shin ends after the Animator runs, keeping their bind rotation relative to the body so feet stay flat.
- **Verified by:** Avatar reports human; Run clip from UAL1 sampled onto the character in the editor shows the retargeted pose. Playtest in Play mode: feet track the legs while running and jumping, character faces movement (confirmed by developer).

### 2026-11-30 — Air attack right after takeoff nearly doubles jump height
- **Symptom:** Jump + air uppercut (and any air attack used early in a jump) sent the player roughly twice as high as a normal jump.
- **Cause:** The first air attack per airtime gets a "hang": gravity × 0.3 through its active frames so hits connect. It was applied regardless of vertical direction, so attacking while still rising cut gravity on the way up and stretched the whole ascent.
- **Fix:** `AirAttackState.FixedTick` only applies the hang when vertical velocity ≤ 0 (falling). Rising uses normal gravity.
- **Verified by:** Playtest (developer): jump + immediate air uppercut peaks at normal jump height; attacking on the way down still hangs.

### 2026-11-30 — Dive stomp holds the falling pose after landing
- **Symptom:** After a dive stomp hit the floor, the character stood in the mid-air fall pose for the landing-lag window before snapping to idle.
- **Cause:** `DiveStompState` stays active through its recovery frames after touching down, but nothing changed the animation on landing, so the Animator kept playing the dive's fall-pose state.
- **Fix:** On touchdown the state cross-fades to the `Land` animator state (UAL1 `Jump_Land`) immediately; idle follows when recovery ends.
- **Verified by:** Playtest (developer): stomp into the floor shows the landing crouch at impact, then idle.

### 2026-12-01 — WebGL build: screen goes blank after the first punch
- **Symptom:** First Web build (Sandbox scene). The game ran until the first punch landed, then the canvas went blank while the music kept playing. Fine in the editor.
- **Cause:** On the web the browser decodes audio asynchronously, so in `BeatClock.Awake` the clip still reported 0 samples. `clipLength` became 0 and the loop maths (`elapsed / clipLength`) turned the whole beat clock into NaN. Nothing used the beat for damage until the first hit: on-beat accuracy was NaN, so damage, knockback and hit-stop came out NaN and corrupted the hit enemy's physics and the frame. The dev build console showed the trail: `transform.localScale ... is { NaN, NaN, NaN }` from `TelegraphIndicator` (which scales by `BeatPhase`). Separately, `AnimationDriver.LateUpdate` read `Animator.bodyPosition/bodyRotation` outside the IK pass, which the web build warned about every frame.
- **Fix:** `BeatClock` reads the clip length through `RefreshClipInfo()`, retried every frame until the clip reports samples, and skips loop wrapping while the length is unknown. `HitStop.Request` and `ScreenShake.AddTrauma` reject NaN (NaN trauma never decays, so the camera stayed at NaN for good: the "camera craps out" half of the symptom). `AnimationDriver` caches body position/rotation inside `OnAnimatorIK` and uses those in `LateUpdate`.
- **Verified by:** EditMode tests 63/63, console clean. Web build re-test pending.

### 2026-12-02 — Enemies died with the previous hit's knockback
- **Symptom:** Found while adding kill launches: the killing blow's knockback had no effect on the death flight; bodies flew with whatever the hit before it had done.
- **Cause:** `EnemyController.ReceiveHit` applied damage first and stored `LastKnockback` after. `Health.Damage` raises `Died` synchronously, which switches to `EnemyDeadState`, and its `Enter` read `LastKnockback` before the new value was written.
- **Fix:** Store the knockback and compute `DeathLaunch` before calling `health.Damage`; the dead state reads `DeathLaunch`. It also only damps horizontal speed on the ground now, so a launched body keeps flying.
- **Verified by:** Play mode: a 999-damage on-beat combo hit leaves the enemy in Dead with velocity (22, 13) and 16 scrap pieces in flight.

### 2026-12-02 — Combo hits stop registering after the enemy hops and lands
- **Symptom:** Mid-combo the grunt popped up slightly, and once it landed the next hits passed through it for a moment (found with the new F2 hitbox view: white "whiff" boxes over a dimmed hurtbox).
- **Cause:** Two rules combined. (1) A grounded stagger applied the hit's small upward knockback (0.8), and an enemy moving upward counts as not grounded, so the *next* combo hit took the "hit while airborne → launch" path into KnockedDown. (2) KnockedDown made the enemy invulnerable from landing until it got up (0.8 s), an anti-pinning rule, so follow-ups were swallowed.
- **Fix:** Grounded staggers keep the feet on the floor (horizontal slide only). Knockdown invulnerability is now `EnemyTuning.knockdownInvulnerable`, off by default (developer call).
- **Verified by:** Play mode: a jab-strength hit on a grounded grunt gives Stagger with velocity (1, 0, 0). Developer to re-test combos in play.

### 2026-12-02 — Textured boss mechs import with no humanoid avatar and no clips
- **Symptom:** The textured exports of Stan and Mike (for the bosses) imported with `Rig Error: Required human bone 'LeftFoot' not found`, an invalid avatar and zero animation clips, while the flat-colour versions of the same robots work.
- **Cause:** The mech feet are IK bones outside the leg chain, so the humanoid map uses the shin end bones (`LowerLeg.L_end`) as feet. The textured FBX was exported without leaf `*_end` bones (46 transforms vs 61), so there was nothing to map the feet to.
- **Fix:** Keep the flat export as the animated humanoid rig and put the textured mesh on it: `EnemyPrefabBuilder.Reskin` assigns the textured `sharedMesh` to the rig's SkinnedMeshRenderer and rebinds its bone array by name (same 43 skinned bones). The textured Stan/Mike FBX stay Generic mesh sources. George and Leela are Generic anyway and use the textured FBX directly.
- **Verified by:** Rendered all bosses posed in Idle: textured, correctly skinned, facing the same way as the grunt; Boss George in Play mode has all animator states and staggers on hit.

### 2026-12-02 — Enemy status icon turns back into the old chevron when the enemy is hit
- **Symptom:** In combat a grunt shows the anger icon, but every hit swapped it for the old pink warning chevron.
- **Cause:** The status icon shares one material (`M_Telegraph`, chevron texture) and gets its icon + tint through a MaterialPropertyBlock. `HitFlash` flashes *every* renderer under the enemy with its own property block and clears them with `SetPropertyBlock(null)` when the flash ends, wiping the icon's block, so the quad fell back to the material's chevron. The indicator only re-applied its block when the icon changed, so it stayed wrong.
- **Fix:** `HitFlash` skips renderers under a `TelegraphIndicator` (it only flashes the body), and `TelegraphIndicator.SetIcon` re-applies its block whenever the renderer has none.
- **Verified by:** Play mode: aware Stan's Grunt 1 shows the anger icon before, during and after a hit flash.

### 2026-12-02 — Beat tracker locked onto the off-beats, then ran at the wrong tempo
- **Symptom:** First run of the new song analysis (`NRB/Audio/Analyze Music Beats`): the 130 BPM track's first beat came out at 223 ms, exactly half a beat late, so every beat sat on the hi-hat instead of the kick. On `background_2` the beats ran a steady 384.6 ms (156 BPM) and then "caught up" with bursts of short and long beats every ~8 s (interval spread ±31 ms).
- **Cause:** (1) The onset envelope summed spectral flux over raw FFT bins: a kick lives in ~7 low bins, hats in hundreds of high ones, so the off-beat hats outweighed the kick. (2) The tempo came from the autocorrelation peak, which sat a fraction of a frame off the real period (156 instead of ~153.8 BPM; the 156 measured earlier by hand had the same bias). A strict tracker then holds the wrong period and has to jump to get back onto the music.
- **Fix:** `BeatTracker` averages the flux per log-spaced band (mel-style), so each octave counts equally; after the first pass it re-estimates the period from the beats it found and tracks again (up to 3 passes); steadiness (tightness) raised to 400; the beat smoothing no longer moves a beat by more than 2 frames, so real tempo changes keep their corners.
- **Verified by:** EditMode tests on synthetic click tracks (156 BPM grid within 8 ms, a 128 → 136 BPM change, the bpm hint, downbeat choice); re-analysis: 130 BPM track first beat on the kick at 130.00 BPM, `background_1` 139.99 BPM with zero off-grid beats; click previews in `_SourcePacks/BeatCheck/` for checking by ear.

### 2026-12-02 — Hitting on the beat felt far too strict
- **Symptom:** The developer found on-beat hits hard to land and asked for more leeway. Combo finishers almost never counted as on beat even when pressed in time.
- **Cause:** The beat was judged when the hitbox connected, not when the button was pressed. Every attack has startup frames before its hitbox turns on (jab 5 frames = 83 ms, backhand 183 ms, kick 250 ms, uppercut 283 ms), so a press exactly on the beat landed 83-283 ms late, mostly outside the ±80 ms window. Each move needed a different, unlearnable early press.
- **Fix:** Judge at the press: `PlayerInputReader` stores the press's offset from the nearest beat (audio clock), `AttackStateBase` takes it when the attack starts (a buffered combo press keeps its own press time) and passes it to `Hitbox.Activate`, which judges with it. Windows moved to `FeelTuning` and widened to ±120 ms full / ±200 ms edge. `FeelTuning.judgeBeatAtPress` switches back to contact judging.
- **Verified by:** EditMode suite green (71/71); developer play-test of on-beat combos in the Tutorial.

### 2026-12-02 — The tutorial's dummy mech needed two punches to fight back
- **Symptom:** In the tutorial, Leela (a dormant enemy armed to wake on her first hit) only started attacking after the second punch.
- **Cause:** While dormant her `EnemyController` is disabled, so its `Start()` had never run. The first hit woke her by enabling the controller; Unity then ran `Start()` for the first time, which resets every enemy to an unaware Patrol, wiping the awareness and stagger the hit had just set. The second hit made her aware for real.
- **Fix:** `DormantEnemy.Wake` re-marks her aware one frame later (after `Start()`). Also `EnemyTuning.knockbackImmune` so tutorial hits and parries stagger her in place instead of pushing her out of the cutscene's marks.
- **Verified by:** Play mode: one real jab, then Stagger → TelegraphKick → AttackKick with x unchanged; an uppercut-sized launch and a parry also leave her at x 4.00.

### 2026-12-02 — Stage 1's first fight trapped the camera in a region
- **Symptom:** During fight 1 the camera stopped following Kruft past a point, so part of the fight (grunts the developer had placed on the climb) happened off-screen.
- **Cause:** Each `Encounter` locked the camera to its stored Camera Min/Max X (16..42). The developer had moved the fight's right gate from 42 to 56 and widened its trigger to the climb, but the stored lock range was a separate number nobody updated. Fights 2 and 3 had the same, smaller mismatch (82 vs. 84.4, 114 vs. 118.3). A related one: enemies the developer dropped under a fight weren't in its enemy list, so fights could clear with grunts still standing.
- **Fix:** `Encounter.GetLockRange` stretches the stored range to take in the gates and the trigger's bounds (the magenta gizmo now draws the real lock); `Encounter.Awake` adds every `EnemyController` placed under the fight to its list.
- **Verified by:** In the editor, Stage 1's locks read 16..56, 56..84.4, 84..118.3, 118..154, matching the gates; compile clean, EditMode suite green. Play-test by the developer pending.

### 2026-12-02 — Boss Stan's punch and kick did no damage
- **Symptom:** In the new Enemy Overview window, Boss Stan's punch and kick had no damage value.
- **Cause:** `Boss_Stan_Tuning`'s moves still pointed at the first test grunt's `Grunt_Punch` / `Grunt_Kick` AttackData, which were deleted when the grunt attack data was pruned to stages 1-3 (commit `910d82e`). The references went missing silently, so his attacks had no AttackData behind them; his own `Boss_Stan_Punch` / `Boss_Stan_Kick` assets existed but were never linked.
- **Fix:** Relinked each move by name to `Data/Attacks/Bosses/Boss_Stan_{Move}` (punch 14, kick 18) through the editor; scanned every `EnemyTuning` for moves without AttackData (none left).
- **Verified by:** The overview shows Stan's damage; the scan reports no missing attack links. Lesson: the overview's empty damage cell is a quick check for broken links after deleting assets.

## Stage 4's tier grunts fell to the floor instead of staying on their tiers (2026-12-02)
- **Symptom:** after Leela's retreat the three tiers crashed down, but their twelve grunts all ended up on the ground floor.
- **Cause:** the grunts ride their tier down as children while kinematic (AI off). Their Rigidbodies use interpolation, which keeps writing the body's last physics pose back onto the transform, so they stayed hovering up where the tier started (24 m higher). Released there, they fell ~24 m and were moving far faster than the 0.25 m tier colliders are thick per physics step, so they tunnelled through every tier.
- **Fix:** `LeelaFinale.Act` turns interpolation off while a character is scripted; `Release` syncs transforms, puts the body exactly where the model is, then restores interpolation and physics.
- **Verified:** compiled; developer play-test pending.

## Leela froze lying on the floor through her whole retreat (2026-12-02)
- **Symptom:** sometimes, when Leela dropped below her retreat threshold, she lay in her knocked-down pose while saying "*Huff Huff*", slid to the lift and rode it up lying down, until her last round (developer's screenshot). Earlier reports just said she "glitched".
- **Cause:** the retreat starts from `Health.Changed`, which fires inside `Health.Damage`, i.e. *during* the hit, before `EnemyController.ReceiveHit` applies the hit's reaction. The coroutine ran synchronously up to its first yield: it saw her still walking, and with the player grounded it took her over (AI off, Idle pose) right there. The hit then finished and switched her FSM to KnockedDown, whose animation played on a body with no AI left to get it back up. Only when the hit both knocked her down/staggered her and the player was standing, hence "sometimes". Two earlier fixes (wait for get-up; don't cut off the leap) treated symptoms.
- **Fix:** `LeelaFinale.Retreat` yields a frame first so the hit's reaction lands, then waits for two consecutive frames of her standing in Approach/Patrol on the ground, re-asserting her invulnerability each frame (leaving a knockdown clears it).
- **Lesson:** an event raised mid-operation (here, damage before reaction) must not start work that reads the half-updated state synchronously; defer a frame.
- **Verified:** compiled; developer play-test pending.

## Web build: the beat clock could drift off the music (2026-12-03 audit)
- **Symptom:** in the last web upload the beat "wasn't working" (beat ring and on-beat judging off the music); fine in the editor.
- **Causes found (top-to-bottom audit against Unity's "Audio in Web" docs):**
  1. The web clock read `AudioSource.timeSamples` and divided by `clip.frequency`. Browsers decode audio with `decodeAudioData` at the AudioContext's rate (often 48 kHz) while the clip reports its serialized 44.1 kHz, so the clock ran ~9% fast and kept snapping back. Unity's docs recommend `AudioSource.time` on the web.
  2. All music was imported as **Streaming**, which isn't a supported Web load type (only Compressed In Memory and Decompress On Load are), so playback depended on an undocumented fallback.
  3. The loop length came from `samples / frequency` (same rate problem), and the clock free-ran before the browser had actually started the song.
- **Fix:** `BeatClock` web path uses `AudioSource.time` and `clip.length`, holds still while the source isn't playing yet; every music track set to Compressed In Memory.
- **Verified:** 77/77 EditMode tests; editor play unaffected (desktop uses dspTime). Needs a web build check: in a development web build, F1 shows the clock and the tap tool (T) measures the offset; the +60 ms platform latency was measured on the old path and may need re-measuring.

## Enemies jumped onto one-way platforms and fell straight through (2026-12-03)
- **Symptom:** in the Gauntlet, grunts jumped up to Kruft on a platform, landed, and dropped through it.
- **Cause:** `EnemyController.UpdateOneWayCollisions` makes each one-way platform solid only while the feet are on or above its top, with a 0.05 m margin. Landing at ~8 m/s, the body sinks ~0.15-0.25 m into the 0.3 m slab during the physics step before the contact pushes it out, so the next FixedUpdate read the feet as "below the platform" and switched the collision off, mid-landing.
- **Fix:** the margin is now `LandingSink` (0.3 m). Anything legitimately underneath a platform is metres below its top (platforms are >= 2.2 m above the surface below), and rising/dropping-through still pass through as before.
- **Verified:** compiled; developer play-test pending (also affects stage perches and Stage 4's tiers).

## Enemies stood staring at the player on a platform they could reach (2026-12-03)
- **Symptom (developer's screenshot, story and Gauntlet):** Kruft up on a platform; grunts below in Approach, not moving, never jumping.
- **Causes:** (1) out of vertical reach, Approach held them at `holdDistance` (4 m) horizontally, a spacing meant for enemies waiting for an attack token, so they never got within jump range; (2) a flanking enemy's branch returned before the height logic and kept heading for a spot on the far side it couldn't reach (stopping at a platform edge); (3) when he was higher than one jump (or further than jump range) there was no plan B, so they waited.
- **Fix:** out of reach while he stands somewhere: no flanking, close in to 0.8 m (jump / drop distance) instead of hold distance; if a direct jump fails, `EnemyController.TryClimbToward` jumps onto the reachable surface that gets highest towards him (a lower platform or ledge, landing spot clear above), and tries again from there. The ballistic part is shared (`JumpTo`).
- **Verified:** compiled; developer play-test pending.

## Web build: beat clock frozen at song time 0 (2026-12-03, dev build test)
- **Symptom (developer's screenshot, development web build):** F1 showed the clock "playing" but Song 0.011 s and Beat -1 forever; no beat ring pulse.
- **Cause:** the earlier audit set the music to Compressed In Memory (per Unity's docs for web music). On the web that plays through a media element, and `AudioSource.time` never advanced, so the clock (now reading `time`) stood still. The previous upload's Streaming music very likely hit the same media-element path, which explains its broken beat. The 2026-12-02 web tap test that worked used fully decoded audio.
- **Fix:** music back to **Decompress On Load** (Web Audio buffers: precise position; costs browser memory, ~20-25 MB per minute of music). `BeatClock` gets a safety net: on the web, if the song's position stops advancing for 1 s while it should be playing (after its audio finished loading), the clock times the song from real time since it started, pauses excluded, carrying on from the last reported position; F1 shows "(realtime fallback)" when that happens.
- **Lesson:** the "recommended" setting for web background music is wrong for a game that needs the music's position; verify the exact API the game depends on, not the general advice.
- **Verified:** 77/77 EditMode tests; needs the web dev build re-test.

## Stan's defeat line never played in the build (2026-12-03)
- **Symptom:** in the web build, beating Stan went straight to GO! with no line; the cutscene object existed and was the director's boss outro.
- **Cause:** the line was added by an editor helper while Stage 3 was open **additively** next to the Gauntlet. `WireCutscene` found the player and dialogue box with `FindAnyObjectByType`, which returned the Gauntlet's; Unity drops cross-scene references on save, so both links were saved empty. `Say()` with no dialogue box returns at once, so the line silently did nothing.
- **Fix:** relinked Stan's cutscene to Stage 3's own Kruft and dialogue box; `WireCutscene` now only takes objects from the cutscene's own scene (`StageBuildKit.InScene`); every `Cutscene` finds a missing player / dialogue box itself when it plays, with a warning. A scan of every cutscene in every scene found no other broken links.
- **Lesson:** editor tools that wire references must search the target scene, not "any loaded object", once scenes are opened additively.
- **Verified:** links re-read after save; compiled; developer play-test pending.

