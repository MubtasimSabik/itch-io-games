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
