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
