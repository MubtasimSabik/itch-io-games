# Bug log

Non-trivial fixes, with what was wrong, why, what changed and how it was checked.

## Mashing breaks the minigames

**Symptom.**
- Pressing E again during the duck or door minigame showed the googly eyes again and reset the panels mid-game.
- Swatting the duck after the window broke started the falling-kitty sequence again on top of itself.
- Swatting the lever spot after the lever broke brought the whole lever back over the broken one.

**Cause.**
- `DuckMiniGameController` and `DoorMinigameController` started the minigame on every E press while the kitty
  was in range. The kitty can't move during the minigame, so it stays in range. (The kite minigame already
  checked for this.)
- `DuckReaction` started the window-break sequence on every swat once the count reached 20.
- `LeverInteraction.ToggleLever` kept working after the lever broke.

**Fix.** A flag in each: the duck and door minigames start once, the window breaks once, and a broken lever
ignores further swats.

**Checked.** Compiles cleanly. The guards only stop repeats; the first press, the twentieth swat and the tenth
toggle behave as before.
