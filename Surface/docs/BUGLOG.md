# Bug log

Non-trivial fixes, with what was wrong, why, what changed and how it was checked.

## Ledge climb lands too high, skips its animation, or does nothing

**Symptom.** Climbing was unreliable. Sometimes the player ended up well above the ledge and dropped down,
sometimes the climb animation was skipped and the player popped straight up, and sometimes the climb
animation played and the player stayed where they were.

**Cause.** Four separate problems in `PlayerLedgeGrab` and `PlayerAnimations`:

1. The landing height came from `bounds.max.y` of the grabbed collider. Most ground is drawn with long
   `EdgeCollider2D` lines, so that is the highest point of the whole line, not the ledge that was grabbed.
   Checking every grabbable corner in the five levels, 210 of 657 landed more than half a unit too high,
   up to 7 units on Level 2's `Platform 1`.
2. The snap ran whenever the animator was on the last frame of the climb clip. The animator stays there
   until another state plays, so the snap could run again on the next frame.
3. `PlayAnimation()` skips a state it thinks is already playing, and `currentState` still said `playerClimb`
   after a climb. A second climb straight after the first started on the clip's last frame and snapped at once.
4. The ledge was looked up again only when the animation ended. Floating platforms and elevators keep moving
   the player during the one-second climb, so by then the ledge could be out of reach and nothing happened.

**Fix.**

- The ledge is found and locked in when the grab starts. A short ray cast down through the grab boxes finds
  the actual surface at the grab point; the ledge collider, that surface point and the hang position are stored
  in the ledge's local space.
- While hanging, the player is held at the stored point (and moves with the ledge if the ledge moves).
- The snap runs only while `IsGrabbing` is set, and clears it; the animator is then put back to idle so the
  next climb plays its animation.
- `PlayerJump` leaves the body alone while hanging, so a jump can't fight the climb.
- The climb no longer leaves the jump sound flag set (the next jump used to be silent).
- If the ledge disappears mid-climb (a laser destroys a barrier), the player lets go instead of snapping.

Box sizes, offsets, the 4 / 5.8 landing offsets and the climb clip are unchanged.

**Verified.** In the editor, through MCP for Unity:

- Static check of all 657 grabbable ledge corners in Levels 0 to 4: the new surface lookup lands on the real
  surface at each one.
- Play mode, Level 2, standing on a floating platform next to `Platform 1` (the worst case, and the
  "animation plays, nothing happens" case): grab held still through the 1.08 s climb, one snap, landed on the
  surface at x + 4.
- Same ledge climbed twice in a row: the second climb played its full animation.
- Climbing a spawned basic barrier: landed standing on top of it.

## Sideways bounce teleports the player

**Symptom.** Running into a standing bounce barrier threw the player sideways almost instantly, at what
looked like hyperspeed, and how far depended on the frame rate.

**Cause.** The push was a velocity of `horizontalPush x bounce x 2` (1,920 units/s) for a single physics step.
`PlayerWalk` rewrites the horizontal velocity every frame, so the push only survived one step, which is why the
number had to be so large; at 60 fps that is about 38 units in 0.02 s, and more at lower frame rates when
several physics steps run between frames. The push direction also came from sprite pivots instead of collider
centres, and staying in contact restarted the push and its sound every physics step.

**Fix.**

- `BounceBarrier` hands the player a sideways push (or an upward launch from a lying barrier) instead of a raw
  velocity; the side is worked out from collider centres; contact can't restart a running push; the sound plays
  only when a push happens.
- `PlayerBounce` re-applies the push every physics step and eases it out. Its start speed and total distance
  are set against the upward bounce on the Player prefab (`sidewaysSpeedMultiplier` 2, `sidewaysDistanceMultiplier`
  2.65: about 64 units/s, 38 units, the same distance as the old push).
- While the push is faster than walking the player is held level, like a dash. Level 0's pit under ceiling
  spikes can't be jumped and has to be crossed this way; without it the eased push dropped the player in.
- `EnemyBounce` uses the same eased push (at its own gravity, without the multipliers).
- `PlayerJump`'s rising and falling gravity multipliers are named constants so the bounce maths follows them.

**Verified.** Played by hand at Level 0's spike gap: the push carries the player across and lands on the far
platform. Compiles with no errors.

## Standing on a rising platform jitters and pops

**Symptom.** On the floating platforms and the elevator the player shook, popped upwards, or lagged behind
the platform; a separate script per platform was needed to drag the player along.

**Cause.** The platforms moved by setting `transform.position` (the elevator every frame from a coroutine,
the floating platforms every physics step), so to the physics engine they teleported instead of moving.
`PlatformPlayerHandler` and `ElevatorPlayerHandler` then added the platform's height change to the player's
transform from a trigger zone. Physics and the handler could both lift the player in the same step, the
elevator and its handler ran on different clocks, and the handler carried the player whenever they were
inside the trigger, standing on the platform or not.

**Fix.** Moving platforms get a kinematic, interpolated Rigidbody2D (`MovingPlatformBody`) and move with
`MovePosition` in physics time, so the engine carries whatever stands on them. Both handler scripts are gone,
removed from the four prefabs and Level 2 with a one-off editor script.

**Verified.** Compiles; played by hand in Level 2 on the floating platforms and the elevator.

## Melee enemies kill on touch after their first swing

**Symptom.** After a melee enemy had swung once, brushing against its hand killed the player at any time.

**Cause.** The attack clip loops and switches the hand hitbox on through an animation event; nothing
switched it off again.

**Fix.** Part of the enemy rework (`EnemyController`): each swing restarts the attack clip, the hitbox is
switched off when the swing ends, and only the hand touching the player counts as a hit.

**Verified.** Compiles; played by hand in Levels 0 and 1.

## Escort enemy freezes for good after leaving a terminal area

**Symptom.** In Level 3 the escort could stop and never move again.

**Cause.** Leaving every terminal area set its state to `Neutral`, and its state machine had no way out of
`Neutral` when it re-entered one.

**Fix.** The escort stands down while outside terminal areas and starts walking again when it re-enters one.

**Verified.** Compiles; played by hand in Level 3.

## Player keeps running after unpausing

**Symptom.** Pausing while running and then unpausing left the player running with no key held.

**Cause.** `PlayerWalk` stopped reading input while paused but kept the last value it had read.

**Fix.** Input reads as zero while paused (part of the movement rework).

**Verified.** Reproduced and checked in play mode with a virtual keyboard through the Input System.

## Respawning frozen after dying on a ledge

**Symptom.** Dying while hanging on a ledge made the next attempt start with the player hanging in mid-air
for about a second.

**Cause.** `PlayerVariables` keeps its flags in statics, which survive a level reload, and `IsGrabbing` was only
cleared when a climb finished.

**Fix.** `PlayerVariables` resets every flag when a player spawns.

**Verified.** Compiles; follows directly from the reset (every flag is written in `Awake`).

## Lasers: death and sound spam, an exception every frame, a beam that stayed on

**Symptom.** While a beam touched the player it started a new death every frame and replayed its impact sounds
every frame. `ReflectiveLaser` threw a `NullReferenceException` every frame when its second bounce hit nothing,
and left its bounced beam visible after the main beam moved off the reflect barrier. `Laser`'s bounced beam broke
or killed the wrong object (the reflect barrier it had bounced off).

**Cause.** Five copies of the beam code (`Laser`, `PeriodicLaser`, `PeriodicLaser2`, `ReflectiveLaser`,
`GlobalLaser`), each with its own mistakes.

**Fix.** One `LaserBase` with the rules in `LaserRules` (bounces, receivers, kills, breaking). Deaths go through
`DeathManager.ReportDeath`, which keeps only the first; sounds and barrier breaks happen once per new hit;
bounced segments hide as soon as the bounce stops.

**Verified.** Compiles; `LaserRulesTests` cover the per-laser rules the puzzles depend on.

## Pressure plate released while something still stood on it

**Symptom.** With the player and an enemy both on a plate, the first one to step off released it.

**Cause.** Each plate kept a single pressed flag and cleared it on any exit.

**Fix.** `PressurePlateBase` counts each body (and each of its colliders) with `PlateOccupancy`.

**Verified.** `PlateOccupancyTests`.

## Playing in the editor rewrote the barrier prefabs

**Symptom.** After every play session the three barrier prefabs showed up as changed in git.

**Cause.** `BarrierSwitcher` marked the selected barrier type by switching the prefab assets themselves on and off.

**Fix.** It keeps only the selected index; `SpawnBarrier` switches on the spawned copy.

**Verified.** Compiles; the prefabs no longer change when the game runs.

## Bits of other sprites show up in the menus (builds only)

**Symptom.** In builds, UI images (the pause, death and finish menus, the main menu title buttons, the prologue
arrows, the hold-to-use spinner) could show pieces of other sprites around them. The editor looked fine.

**Cause.** The sprite atlases use tight packing: each sprite is cut to its outline and other sprites are packed into
its empty corners. A UI `Image` draws its sprite as a plain rectangle, so it also drew whatever had been packed
into that rectangle. The editor only uses the atlases in builds.

**Fix.** The 18 sprites used by UI images are imported with a full-rectangle mesh, so the packer keeps their whole
rectangle to themselves. No scene changes.

**Checked.** Re-packed the atlases and tested every UI sprite's rectangle against every other sprite's triangles
on the same page: none overlap. To check by hand: the menus and a lever prompt in a new build.
