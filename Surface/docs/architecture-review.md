# Architecture review

A map of how Surface's systems fit together, then the problems still in the code, each with a proposed
change, its size and risk, and whether it should happen before the next release or can wait. Nothing here
has been implemented; pick the items to do.

**Status:** every item below has been done (all twelve were picked). Each problem keeps its original write-up
for reference; the "Done" line under it says what changed. Fixes are logged in `docs/BUGLOG.md`.

Effort: **S** = under an hour, **M** = an afternoon, **L** = a day or more.
Risk: how likely the change is to break something that works today.

---

## How the game is put together

Seventy scripts in eight folders. The player is one prefab with several components that talk through a
shared static class; levels are built from prefabs that talk to each other through Inspector references.

**Player** (`Scripts/Player`, on `Player_Character.prefab`)

| Script | Job |
|---|---|
| `PlayerWalk` | Running, with ground and air acceleration from `PlayerMovementSettings`. Also handles touching hazards. |
| `PlayerJump` | Ground check, jumping (buffer, coyote time, short hops) and gravity. Owns the settings asset. |
| `PlayerLedgeGrab` | Detects ledges with two boxes, holds the player while the climb animation plays, then places them on top. |
| `PlayerAnimations` | Picks the animation from the shared flags and plays the footstep, jump and land sounds. Triggers the end of a climb. |
| `PlayerBounce` | Applies pushes from bounce barriers (upward launch, eased sideways dash). |
| `SpawnBarrier`, `BarrierSwitcher`, `BarrierUIManager` | Planning, rotating, placing and undoing barriers; which barrier type is selected; the barrier count UI. |
| `PlayerVariables` | A bag of static booleans (`IsWalking`, `IsJumping`, `IsGrabbing`, `IsDead`, …) that every script above, and several outside the player, read and write. |

**Input.** `Managers/GameInput` holds the one `GameControls` instance (generated from
`GameControls.inputactions`). Every script reads its actions; nothing uses `UnityEngine.Input`.

**Barriers** (`Resources/Barriers/*.prefab`, scripts in `Scripts/Barriers`). Basic barriers are walls and
floors, bounce barriers push (`BounceBarrier`), reflect barriers redirect lasers and can be slid while holding
interact (`ReflectBarrier`).

**Hazards** (`Scripts/Shooters`). Five laser scripts (`Laser`, `PeriodicLaser`, `PeriodicLaser2`,
`ReflectiveLaser`, `GlobalLaser`) each cast their own beam, handle reflection, break barriers and kill.
`ShooterTypeOneBehavior` fires falling projectiles (`ProjectileMovement`).

**Enemies** (`Scripts/Enemy`). `EnemyController` holds patrol, facing, sight, audio, standing down and
death; `EnemyBehavior` (melee), `RangeEnemyBehavior` and `EscortEnemyBehavior` run their own state machines on
top of it. `EnemyDeath.isDead` is the flag lasers set.

**Level mechanics** (`Scripts/Environmental`, `Scripts/Switches`). Levers, a terminal, pressure plates and laser
receivers drive gates, bridges, ramps, an elevator and floating platforms through Inspector references.
Moving platforms run on kinematic Rigidbody2Ds (`MovingPlatformBody`).

**Flow** (`Scripts/Managers`, `Scripts/Menu`). `SceneController` (kept between scenes) loads the next level
and sets each level's barrier counts; `AudioManager` (kept between scenes) picks the music; `DeathManager` shows
the player or enemy death screen; `PauseMenu` pauses; `FinishPoint` ends a level. Pause and death stop the game
with `Time.timeScale = 0` and mute it with `AudioListener.volume = 0`.

---

## Problems

### 1. Shared player state is a bag of static flags with no owner

**What.** `PlayerVariables` holds nine static booleans written from 15 scripts, including lasers, levers and
the terminal. Nothing resets them as a set: `IsDead` is cleared by `PlayerWalk.Start`, `IsGrabbing` only when a
climb finishes, the rest never.

**Why it matters.** Statics survive a level restart. Die while hanging on a ledge and the next attempt starts
"grabbing": the player hangs frozen at the spawn point for about a second until the climb animation runs out.
Any new flag has the same trap, and it is hard to tell who changed what.

**Proposed change.** Reset every flag in one place when the player spawns (small, fixes the bug). Later,
replace the statics with a `PlayerState` component on the player that other scripts reference.

**Effort / risk.** Reset: S / low. Component: M / medium (15 scripts).
**When.** Reset before shipping; the component after.

**Done.** flags reset on every spawn (`PlayerVariables.Awake`). The static bag itself stays; turning it into a component is the remaining step.

### 2. Five laser scripts are near-copies, with bugs in each

**What.** `Laser`, `PeriodicLaser`, `PeriodicLaser2`, `ReflectiveLaser` and `GlobalLaser` (about 1,100 lines)
each cast, reflect, break barriers and kill in their own way.

**Why it matters.**
- While a beam touches the player, it starts a new death coroutine every frame (about 66 game-over calls) and
  replays its impact sounds every frame.
- `ReflectiveLaser` throws a `NullReferenceException` every frame when its second bounce hits nothing. On the
  web build, with exceptions set to "explicitly thrown only", that can stop the game.
- `ReflectiveLaser` leaves its reflected beam visible after the main beam stops hitting the reflect barrier.
- A fix to one script doesn't reach the other four.

**Proposed change.** First the bug fixes in place (one death per hit, sounds on change, null check, hide the
beam). Then one `LaserBeam` component that follows any number of reflections, with a separate on/off timer
component for the periodic lasers and the existing mover for the global one.

**Effort / risk.** Bug fixes: S / low. Merge: L / medium (puzzles in every level rely on exact behaviour;
needs a play-through of each).
**When.** Bug fixes before shipping, especially before the web build. Merge after.

**Done.** `LaserBase` + `LaserRules` (tested); the five scripts keep their names and only their settings.

### 3. Every death goes through its own coroutine

**What.** `PlayerWalk`, the enemies and all five lasers each start `DelayedDeath` and call
`DeathManager.TriggerDeath` themselves, with different delays (0.5 to 1.5 s).

**Why it matters.** Nothing stops two deaths being reported, or a death being reported after the player has
already restarted. It also spreads the pause-and-mute logic thin.

**Proposed change.** `DeathManager.ReportDeath(who, delay)`: the only way to die, ignoring any call after the
first until the level reloads.

**Effort / risk.** S / low. **When.** Before shipping (pairs with item 2).

**Done.** `DeathManager.ReportDeath`.

### 4. Hold-to-interact is written six times

**What.** `LeverController`, `LeverControllerBridge`, `LeverControllerGate`, `LeverNonPeroBridgeController`,
`TrickLever1` and `TerminalController` each track "player nearby", a hold timer, the spinner and the prompt.

**Why it matters.** Changing the hold time, adding gamepad prompts or fixing a bug means six edits.

**Proposed change.** One `HoldToInteract` component (nearby check, timer, spinner, prompt) with a UnityEvent
when the hold completes; each lever keeps only what it does.

**Effort / risk.** M / medium (scene references need rewiring through the editor). **When.** After shipping.

**Done.** `HoldInteraction` / `LeverBase` (no scene rewiring was needed: the scripts kept their names).

### 5. Six pressure-plate scripts

**What.** `PressurePlate`, `PressurePlateBridge`, `PressurePlateLaser`, `PressurePlateRamp`,
`PressurePadBridgeNonPero` and `TrickPressurePad` differ only in what they switch and whether they reset.

**Proposed change.** One `PressurePlate` with "pressed" and "released" UnityEvents and a "once only" option.

**Effort / risk.** M / medium. **When.** After shipping.

**Done.** `PressurePlateBase` with `PlateOccupancy` (tested).

### 6. Level data lives in code, keyed by scene name

**What.** `SceneController` hard-codes each level's barrier counts in a switch on the scene name;
`AudioManager` picks music the same way; `PrologueManager` and `EpilogueManager` load scenes by name.

**Why it matters.** Renaming or reordering a level silently breaks its barriers or music, and a designer can't
change them without code.

**Proposed change.** A `LevelSettings` component in each level scene (barrier counts, music track) that the
managers read on load.

**Effort / risk.** S–M / low. **When.** After shipping, or before if levels are going to change.

**Done.** `LevelSettings` in every scene; menus and the prologue load by build index.

### 7. `BarrierSwitcher` switches the barrier prefab assets on and off

**What.** It calls `SetActive` on the prefab assets in `Resources/Barriers` to mark the selected type.

**Why it matters.** In the editor every play session modifies those prefab files, so they keep showing up as
changed in git. Harmless in builds.

**Proposed change.** Keep only the selected index; activate the spawned instance instead of the prefab.

**Effort / risk.** S / low. **When.** Before shipping (stops the git noise).

**Done..**

### 8. Audio sources are found by name

**What.** 36 `transform.Find("Laser_Audio")`-style lookups at start-up.

**Why it matters.** Renaming a child object breaks the script with a null reference only when it runs.

**Proposed change.** Serialized `AudioSource` fields, filled in through the editor.

**Effort / risk.** M / low (mechanical, but touches many prefabs). **When.** After shipping.

**Done.** 37 serialized fields, filled on 21 prefabs and 3 levels.

### 9. Web build problems

**What.**
- The main menu's Quit button calls `Application.Quit`, which does nothing in a browser.
- `CursorController` sets `CursorLockMode.Confined` every frame; browsers don't support it.
- `PauseMenu` locks the cursor on resume. In a browser that needs a click and shows a banner, and Escape
  releases the lock, which is also the pause key.

**Proposed change.** Hide Quit on WebGL; don't confine the cursor on WebGL; drop cursor locking on WebGL (the
game draws its own cursor) or move pause to another key there.

**Effort / risk.** S / low. **When.** Before the web release.

**Done.** Quit hidden on WebGL, `CursorController` owns the cursor (free on WebGL), P also pauses.

### 10. Gamepad support is only half there

**What.** Moving is four separate buttons (digital only, no analog stick), most gamepad bindings target the
Xbox controller specifically (`<XInputController>`), and the tutorial hints always show keyboard images.

**Proposed change.** A `Move` 2D-vector action with generic `<Gamepad>` stick and d-pad bindings; generic
paths for the face buttons; swap the hint images (`UI/Hints/Gamepad` is ready) based on the last device used.

**Effort / risk.** M / low. **When.** The next feature after cleanup; needed before phone controls.

**Done.** 2D `Move` action (stick, d-pad, WASD, arrows), generic gamepad paths, `InputHintSprites` swaps the tutorial images.

### 11. Leftovers from the cleanup

- Level 2's `CameraManager` has a missing script (it was already missing before the cleanup).
- The floating platforms still carry the trigger boxes the old handler scripts used; they do nothing now.
- Level 4 keeps a stale `speed` override for a component that no longer exists on `Laser_Platform`.

**Proposed change.** Remove all three through the editor. **Effort / risk.** S / low. **When.** Before shipping.

**Done.** Missing script removed, unused overrides dropped (Unity's "remove unused overrides"), leftover triggers removed.

### 12. No tests

**What.** Nothing is covered by tests.

**Proposed change.** EditMode tests for the pure maths that is easy to get wrong when retuning: the
sideways-bounce deceleration from speed and distance, and the jump buffer and coyote-time windows (after
moving those calculations into plain functions).

**Effort / risk.** M / low. **When.** After shipping.

**Done.** `Surface.Rules` assembly with EditMode tests for plates, laser rules and the jump windows.

---

## Suggested order

Before the next release: **1 (reset), 2 (bug fixes), 3, 7, 9, 11.** All small, and 2 and 9 matter for the web
build. After: 10 (gamepad), then 4, 5, 6 and 8 as the code needs touching, then the laser merge (2) and the
player state component (1), then 12.
