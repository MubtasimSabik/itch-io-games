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

## The UI only fits a 1080×1080 screen

**Symptom.** Away from a 1080×1080 window the UI fell apart:
- The square minigame art (googly eyes, the window, the door, the abduction panel) stretched to the screen's
  shape.
- On larger screens the UI shrank and the paw no longer reached the art.
- In a browser frame much of the UI would have been off-screen.

**Cause.** Every canvas used "Constant Pixel Size", so the UI was a fixed number of pixels. The minigames also
hard-code pixel limits (the paw ±300, the kite ±500 by ±300, the fake credits at 600), which only match the art
at that one size. The full-screen panels were stretched to the screen instead of kept square.

**Fix.**
- All 13 screen-space canvases scale from a 1080×1080 reference using "Expand", so the whole square is always
  on screen and one canvas unit is always the same share of it. The existing limits now hold at any size.
- The 11 top-level panels that stretched with the screen now have a fixed, centred rectangle. Each is exactly the
  rectangle it had at 1080×1080, so nothing moves at the original size. The black fade panels still cover the
  whole screen.
- Every scene camera clears to black, so on a wider or taller screen the area around the square art is black
  instead of Unity's default blue.

**Checked.** At 1080×1080 every converted panel keeps its original size and position (computed, not eyeballed).
To check by hand: play the duck, door and kite minigames in a 16:9 window.
