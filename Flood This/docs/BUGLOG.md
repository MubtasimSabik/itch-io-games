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
was nothing to point them at, and pairing a device to a missing player threw a `NullReferenceException`.

**Fix.** The object is removed from `Main`. Devices are now chosen once on the title screen and each spawner
pairs its ant to that player's device (see the NES pad support below).

## NES pad support restored

**What was missing.** The game was built for two USB NES-style pads, but their bindings had been removed from
both input files. Build 2.0 still had them, which gave the mapping back: D-pad left/right to move, `button2`
to jump, `trigger` to pour, `button9` for Select and `button10` for Start.

**Change.**
- Both input files have those bindings again, on any USB joystick (`<Joystick>/...`) rather than one product
  name.
- `PlayerDevices` picks devices: two pads give one each, one pad goes to Player 1 and Player 2 keeps the
  arrows, no pads means both share the keyboard. The title screen re-picks when a pad is plugged in or out.
- The choice carries through selection, the tutorial, the match (via the spawners) and name entry.
- The title menu accepts the pad's Start and Select.

**Checked.** With the pads gone, a simulated joystick with the same button names was added in the editor.
Every action resolved to the right pad control, each player only saw their own pad, and the one-pad and
no-pad cases fell back to the keyboard as described.
