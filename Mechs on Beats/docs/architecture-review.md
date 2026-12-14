# Architecture review

A review of the runtime code (`Assets/_Project/Scripts`, ~14,900 lines in ~150 files) and the editor builders
(`Assets/_Project/Editor`, ~7,600 lines). It describes how the game is put together, then lists what I would change,
ordered by value for the risk. Nothing here is implemented yet; the optimization pass that came with this review only
made behaviour-preserving fixes (see the end).

## 1. How it fits together

```
            BeatClock (audio clock, BeatMap) ──OnBeat/OnBar──► BeatPulse, BeatRing, FlameVent, enemy telegraphs
                 │ BeatPhase / OffsetFromNearestBeat
                 ▼
 PlayerInputReader ─► PlayerController ── StateMachine<PlayerController> ── 13 states
                            │                   │ StateChanged
                            │                   ▼
                            │             AnimationDriver ─► Animator (code-generated controller)
                            ▼
                         Hitbox ──OverlapBoxNonAlloc──► Hurtbox ─► IHitReceiver (Player/Enemy/Bag)
                            │                                   │ HitResult (Hit/Blocked/Parried)
                            └──────── GameEvents.OnHit / OnParry / OnEnemyKilled ────────┐
                                                                                          ▼
          HitStop · ScreenShake · HitSparks · HitAudio · ScrapSpawner · CameraFollow · HUD · HealthPackSpawner

 EnemyController ── StateMachine<EnemyController> ── 10 states; AttackTokenManager limits attackers
 StageDirector ─► Encounter[] (gates, camera lock) ─► Cutscene subclasses (dialogue, StoryLock)
```

- **Time:** three clocks kept apart on purpose: scaled gameplay time (HitStop is the only `timeScale` owner),
  the audio clock (`BeatClock`, immune to hit-stop), unscaled UI/FX time.
- **Behaviour:** one generic, unit-tested `StateMachine<T>`; states own their transitions; the Animator only displays.
- **Data:** tuning in ScriptableObjects (`FeelTuning`, `MovementTuning`, `EnemyTuning`, `AttackData`, `BeatMap`,
  `GauntletRun`, dialogue assets). `AttackData` is the single source of truth for an attack, and animation events are
  generated from it.
- **Signals:** direct references for owned parts, static C# events (`GameEvents`) for cross-system signals, a few
  singletons for global services.
- **Content pipeline:** editor builders (`NRB/...`) generate animators, prefabs and whole stage scenes from code.
- **Tests:** 11 EditMode suites over the pure parts (FSM, beat math, beat maps, guard rules, jump physics, stamina,
  input windows, enemy logic).

Overall this is a sound shape for a prototype: the hard parts (beat timing, the FSM, hit resolution, the data-driven
attack pipeline) are isolated and tested, and the per-frame code already follows the zero-GC rules (NonAlloc physics,
cached hashes, pooled VFX). The problems below are mostly about growth: a few classes absorbed every new feature.

## 2. Proposed improvements

Effort: S < half a day, M 1-2 days, L 3+ days. "Before" = worth doing before the application ships; "after" = not.

### 2.1 Split EnemyController by responsibility — M, medium risk, after
**What.** `EnemyController` (749 lines, the most connected node in the code graph) is the physics shell *and*
awareness/sight, status icon choice, guard reactions, poise/armour, kill launches, the shove, fire avoidance,
one-way platform handling, ground probing, jumping and climbing path-finding, and story holding.
**Why it matters.** Every new enemy feature lands here, and states reach back into it for everything, so changes
are risky and nothing in it can be unit tested. It is also what an interviewer opens first.
**Proposal.** Keep `EnemyController` as the thin MonoBehaviour shell and move logic into plain C# collaborators it
owns: `EnemyAwareness` (sight, lose timer, icon choice), `EnemyMotor` (ground, one-way collisions, gravity,
`MoveHorizontal`), `EnemyNavigator` (gap checks, `TryJumpToTarget`, `TryClimbToward`, `AvoidFire`),
`EnemyPoise` (stagger count, armour). Each gets EditMode tests like `GuardRules` has. States talk to the
collaborators through the controller's properties, so the FSM doesn't change.
**Risk.** Medium: behaviour must stay bit-identical; do it one collaborator per commit with a play-through between.

### 2.2 Same split for PlayerController — M, medium risk, after
**What.** 643 lines: input queries, stamina, ground/one-way sensing, snapping, hit reception, cutscene control
(walk/slide/leap), death and respawn.
**Proposal.** Extract `PlayerMotor` (ground, one-way, ledge assist; shares most of its one-way logic with the enemy
motor, see 2.5), `PlayerStamina` (wrapping the already pure `StaminaPool`), and `PlayerCutsceneControl`.
**Why.** Smaller surfaces, testable ledge assist (the source of an earlier fall-through bug).

### 2.3 Turn the story directors into data-driven sequences — L, medium-high risk, after
**What.** `LeelaFinale` (629 lines, 31 serialized fields), `TutorialDirector` (476, 46 fields), `KidnapCutscene`,
`FinaleEndingCutscene` and `CageRescueCutscene` are long hand-written coroutines. They repeat the same steps:
lock player, find the `CameraFollow` and retarget it, walk a bot to a mark, play a pose by name, wait, say lines,
fade the HUD, release.
**Why it matters.** Each new scene is copy-paste; ordering bugs (e.g. Leela cut off mid-leap) are found only in
play; the directors can't be tested.
**Proposal.** Step one (S, low risk, worth doing first): move the repeated helpers into `Cutscene` /
a small `StoryActions` static class: `CameraFollow.Main` (the `Camera.main != null ? Camera.main.GetComponent<CameraFollow>()`
pattern appears in 6 places), `WalkBot`, `FadeCanvasGroup`, `PlayIfState`. Step two (L): a `CutsceneStep`
list (ScriptableObject or `[SerializeReference]`) so scenes are assembled in the inspector and the coroutine runner
is shared. Only worth it if more story content is planned.

### 2.4 Pool Gauntlet enemies — S, low risk, before (if the Gauntlet is part of the pitch) — **done 2026-12-13** (`Enemies/EnemyPool`)
**What.** `GauntletDirector.Spawn` calls `Instantiate` for every enemy and `Destroy` between rounds; each new enemy
runs `FindAnyObjectByType<PlayerController>()` in `Start`. AGENTS.md says enemies are pooled, and
`EnemyController.Respawn` already exists for it.
**Why.** Instantiating a rigged, animated mech is the biggest frame spike left in combat (skinned mesh, Animator,
StunStars built in code), and on WebGL a GC/instantiate hitch during a wave is visible.
**Proposal.** A per-prefab pool in `GauntletDirector` (pre-warm `maxAlive` + 2 per prefab of the round at the round
break, which is already a 5 s pause) and reuse via `Respawn`. Pass the player in instead of `FindAnyObjectByType`.

### 2.5 Share the one-way platform logic — S, low-medium risk, after
**What.** Player and enemy each have their own `UpdateOneWayCollisions` (overlap box, then
`Physics.IgnoreCollision` per platform every physics step) with slightly different margins (0.05 m vs 0.3 m).
**Proposal.** One pure helper `OneWayRules.ShouldIgnore(feetY, top, rising, dropping, sink)` (testable) plus a
shared component. While there, only call `Physics.IgnoreCollision` when the answer changes for that platform
(cache last value per collider): PhysX resets contact pairs on every call, which is wasted work for every character
standing on a platform. Not done in this pass because it needs a play test on the Stage 4 tower and the Gauntlet
layouts.

### 2.6 Make global switches explicit — S, low risk, before — **done 2026-12-13** (`Core/GameSession`: per-scene resets in one place, every flag's lifetime documented)
**What.** Mutable statics drive behaviour across scenes: `BeatBonus.Enabled` (the tutorial turns it off, the stage
director back on), `StageDirector.retryScene/skipTitleOnce`, `StoryLock.Count`, `GamePause.IsPaused`,
`TitleCard.AnyShowing`, `SceneTransition` preload state. Most have `SubsystemRegistration` resets (9 files),
but correctness depends on every scene's director remembering to set them.
**Proposal.** Group per-run state into one `GameSession` static class with a single reset on scene load and on
domain reload, and document which scene owns which flag. `BeatBonus.Enabled` in particular should be set by the
scene's director on `Awake` in every scene (Gauntlet, Sandbox), not only by the ones that change it.

### 2.7 Move remaining hard-coded feel numbers into ScriptableObjects — S, low risk, before/after
Examples: the shove trauma `0.2f` and walking-speed threshold `0.3f` in `EnemyController`; block death-launch
`(3, 2)`; enemy jump horizontal speed cap `14f`; `ResumeAfterStory`'s `0.6f` attack delay; FriendFollower's hop and
catch-up numbers partly serialized, partly constants; `EnemyController`'s fallbacks such as
`feel != null ? feel.ParryWindow : 0.15f` duplicating `FeelTuning` defaults (better: require the asset and fail loudly). They should live in `EnemyTuning` / `FeelTuning` per the project's own rule. Low risk if the
current values become the defaults (`[FormerlySerializedAs]` not needed for new fields).

### 2.8 FriendFollower's obstacle checks — S, low risk, after
`BlockedBetween` samples every 0.25 m and tests every prop renderer's `bounds` at each sample (props × samples
per call). Fine for a handful of props, but it grows with level dressing. Cache the prop bounds once per fight
(they don't move) and do one interval overlap per obstacle instead of sampling.

### 2.9 Testability gaps — M, low risk, after
Untested logic that would be cheap to cover once extracted: enemy awareness and lose-target timing, gap/jump
decisions (`JumpTo` ballistic math), `EnemyApproachState` crowd counting (needs only positions), `KillLaunchFor`,
the Gauntlet wave scheduler (`maxAlive` throttling), `Encounter` lock range. PlayMode tests for one full combo on a
dummy would guard the hit-feel stack against regressions.

### 2.10 Editor builders: size and idempotence — M, low risk, after
28 builder files (~7,600 lines) create scenes and prefabs. They are valuable (reproducible content) but several
contain the same "reuse hand-edited values if the asset exists" logic. A shared `PreserveOnRebuild` helper
(scale, materials, selected serialized fields) would remove the duplicate code and make the rule from
`keep-hand-edits-on-rebuild` hard to forget.

## 3. Suggested order

| # | Item | Effort | Risk | When |
|---|------|--------|------|------|
| 1 | 2.4 Pool Gauntlet enemies | S | Low | Before |
| 2 | 2.6 Explicit global switches | S | Low | Before |
| 3 | 2.3 step one: shared cutscene helpers | S | Low | Before or after |
| 4 | 2.7 Feel numbers into SOs | S | Low | After |
| 5 | 2.5 Shared one-way platforms + IgnoreCollision cache | S | Low-med | After |
| 6 | 2.1 EnemyController split | M | Med | After |
| 7 | 2.2 PlayerController split | M | Med | After |
| 8 | 2.9 Tests for the extracted parts | M | Low | With 6-7 |
| 9 | 2.8 FriendFollower obstacle cache | S | Low | After |
| 10 | 2.10 Builder helper | M | Low | After |
| 11 | 2.3 step two: data-driven cutscenes | L | Med-high | Only if more story is planned |

## 4. Done in the optimization pass

- `AnimationDriver.SetFloat` looked parameters up through `Animator.GetParameter`, which copies the controller's
  whole parameter array on each call; approaching enemies call it every frame, so every walking enemy produced
  garbage every frame. Parameter hashes are now cached per controller.
- `AnimationDriver` looks the head bone up once instead of every `LateUpdate`.
- The health and stamina bars skip RectTransform writes when the value hasn't changed, so an idle HUD doesn't
  re-batch its canvas every frame.

Checked and already fine: Hitbox/ground/platform queries use NonAlloc or single-hit raycasts, animator hashes are
cached, hit flash uses property blocks, VFX/scrap/audio are pooled, events are plain C# delegates without closures,
no LINQ in runtime code, debug-only `OnGUI` is compiled out or disabled in release.
