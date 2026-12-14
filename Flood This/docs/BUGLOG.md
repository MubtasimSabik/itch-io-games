# Bug log

Non-trivial fixes, with what was wrong, why, what changed and how it was checked.

## The score screen can't be left

**Symptom.** After both players entered their names, "hold to continue" appeared, but holding Select did
nothing. The only way out was closing the game.

**Cause.** `NameEntryManager.Update` added time to Player 1's hold timer only, then waited for **both** timers
to pass `holdDuration`. Player 2's timer was never increased, so the condition could never be true.

The same code was also the only place that cleared `StartManager.AntSelected`. That flag locks the title
menu once ants are picked, so any other route back to the title would have left the menu dead.

**Fix.**
- Both players' Select holds are counted, and either one reaching `holdDuration` (1 s) returns to the title.
- `StartManager.Awake` clears `AntSelected`, so every visit to the title starts unlocked, however it was reached.

**Checked.** Compiles cleanly. To check by hand: finish a match, enter both names, hold Space (or Numpad +)
for a second.
