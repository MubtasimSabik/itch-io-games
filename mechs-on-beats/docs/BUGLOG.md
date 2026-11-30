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
