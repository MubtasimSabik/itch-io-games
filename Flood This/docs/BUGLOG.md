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

## Scores saved with BinaryFormatter, which won't survive a web build

**Symptom.** None visible on Windows. The web build was the problem: scores would most likely never be kept.

**Cause.** `HighscoreManager` wrote the list to `persistentDataPath/highscores.dat` with `BinaryFormatter`.
`BinaryFormatter` is obsolete in current .NET and unsafe to read. On the web, files in `persistentDataPath` are
only kept if they are flushed to the browser's storage, which the game never did. Each name entry also saved
twice and redrew the table twice.

**Fix.**
- The table lives in `Rules/ScoreTable` (sorted, capped at 15, JSON). It is saved in `PlayerPrefs`, which
  persists on Windows and in the browser.
- On Windows, if there is no saved table yet, the old `highscores.dat` is read once and its scores carried over.
  The old file is left in place.
- One save and one redraw per finished game.

**Checked.**
- 9 EditMode tests on `ScoreTable` pass: order, ties, the cap, the JSON round-trip, and bad saved data.
- The import was run against a real `highscores.dat` from a 2.4 install: both scores came across.

## The Main scene's DeviceBinder throws every match

**Symptom.** An error in the log at the start of every match (not visible to players).

**Cause.** `Main` had a `DeviceBinder` with both player slots empty. The ants are spawned at runtime, so there
was nothing to point them at, and pairing the keyboard to a missing player threw a `NullReferenceException`.
The title screen's `DeviceBinder` already pairs the keyboard for the whole run.

**Fix.** The object is removed from `Main`.

**Checked.** Compiles cleanly; the scene no longer contains a `DeviceBinder`.

## Jumps get eaten at edges and on uneven ground

**Symptom.** Jump presses were sometimes ignored: just after walking off a platform, just before landing,
or while standing where two ground pieces meet.

**Cause.** In `PlayerInputHandler`:
- A press was only accepted while `_isGrounded` was true, and walking off an edge cleared it at once. The coyote
  timer was counted down but could never be used.
- Leaving any ground collider set `_isGrounded` to false, even while still standing on another one.
- A press just before landing was dropped (no buffer).
- `OnDisable` threw if the ant had no `PlayerInput`. Two pour fields were never set and did nothing.

**Fix.**
- The ground check asks the physics engine every frame whether the ant touches Ground or Platform with an
  upward-facing contact, instead of tracking collision enter and exit.
- Coyote time (the prefab's 0.1 s) now works, and a jump pressed up to 0.12 s before landing is kept.
- For 0.1 s after a jump the ground is ignored, so the take-off frame can't refresh coyote time.
- Move speed and jump force are unchanged. The dead pour fields are gone and `OnDisable` is guarded.

**Checked.** Compiles cleanly. Not feel-tested by hand; the timings match the ones that worked in Surface.

## Bits of other sprites show up in the UI (builds only)

**Symptom.** In builds, UI images (the HUD bars, key prompts, title-screen ants, the "Flooded!" banner) could
show pieces of other sprites around them. The editor looked fine.

**Cause.** The sprite atlases from the optimization pass use tight packing: each sprite is cut to its outline and
other sprites are packed into its empty corners. A UI `Image` draws its sprite as a plain rectangle, so it also
drew whatever had been packed into that rectangle. The editor only uses the atlases in builds. Checking the
packed pages showed 25 of the 41 sprites used by UI images had other sprites inside their rectangle.

**Fix.** The 41 sprites used by UI images are imported with a full-rectangle mesh, so the packer keeps their whole
rectangle to themselves. No scene changes. The atlases stay the same size (64 MB).

**Checked.** Re-packed the atlases and tested every UI sprite's rectangle against every other sprite's triangles
on the same page: none overlap. To check by hand: the HUD, title screen and tutorial in a new build.
