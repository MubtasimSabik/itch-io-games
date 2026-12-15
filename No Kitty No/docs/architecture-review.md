# Architecture review

A map of how No..Kitty..No! fits together, then the problems in it. Each problem has a proposed change, its size
and risk, and whether it should happen before the browser release or can wait. Nothing here has been
implemented; pick the items to do.

**Status:** items 1, 2 and 3 were picked and done; the line under each problem says what happened. Fixes are
logged in `docs/BUGLOG.md`.

Effort: **S** = under an hour, **M** = an afternoon, **L** = a day or more.
Risk: how likely the change is to break something that works today.

---

## How the game is put together

33 scripts, about 1,900 lines, all in `Assets/Assets/Scripts`. Seven scenes run in a fixed order, and each scene
is its own little sequence: scripts in the scene show and hide objects on timers and triggers, and a scene fader
loads the next one.

The game is square. The default resolution is 1080×1080, the camera shows 16×16 world units, and the
backgrounds and minigame art are 1536×1536 drawings shown at 1080×1080.

| Scene | What happens | Main scripts |
|---|---|---|
| Spaceship_Exterior | Title shot. A click after 3 seconds starts the game. | `SceneFader`, `BGMManager` (music, kept between scenes) |
| Spaceship_Interior | The kitty wakes up, then swats the duck toy until the window breaks and it falls out. | `TutorialMessage`, `SceneIntroTrigger`, `DialogueTriggerZone`, `DuckMiniGameController`, `DuckReaction`, `PawControl` |
| Street_Exterior | The kitty lands in an alley and paws at a door lever until it breaks off, then uses the broken lever to open the door. | `FallingKittyController`, `LandingDialogueTrigger`, `DoorMinigameController`, `LeverInteraction`, `LeverPickupHandler`, `HeldLeverFollower`, `LeverInsertTrigger` |
| Dark_Room | Fireflies flee while the kitty moves. Standing still lets them land on the candle and light the room. | `FireflySpawner`, `FireflyBehavior`, `FireflyManager`, `SceneChanger` |
| Kite_Rooftop | A kite battle in the sky, until a drone abducts the kitty. | `KiteMinigameController`, `PlayerKiteController`, `EnemyKite`, `DroneBehavior` |
| Blimp | The kitty drops onto a blimp, scratches it until it explodes, and is caught by its spaceship. | `AbductionSequenceStarter`, `FallingKittyController2`, `LandingDialogueTrigger2`, `KittyScratch`, `ScratchSequenceManager` |
| Credits | Fake credits float up and the paw swats them away, then the real credits with Play again and Exit. | `FakeCreditsController`, `FakeCredit`, `RealCreditsController` |

**Shared pieces:**
- `KittyMovement` walks the kitty with WASD or the arrow keys.
- `DialogueManager` shows the kitty's speech bubble, and `DialogueTriggerZone` and the landing triggers feed it lines.
- `SceneFader` fades to black and loads a scene by name.

**UI:** each scene has its own canvases:
- an overlay canvas holding the fade panel
- screen-space canvases for each minigame (duck, door, kite, credits)
- a world-space canvas on the kitty for the speech bubble

Input is Unity's older input API throughout: WASD or arrows to move, E to interact, and the mouse for the paw.
That works the same on Windows and in a browser, so it doesn't need changing.

---

## Problems

### 1. The UI only fits a 1080×1080 screen

**What.** Every canvas uses "Constant Pixel Size", so UI elements are a fixed number of pixels whatever the screen
size. The minigames are built around that:
- The paw is limited to ±300 pixels, the player kite to ±500 by ±300, and the fake credits disappear at 600.
- The minigame art (googly eyes, the window, the door, the abduction panel) is stretched to fill the whole
  screen, while the kite battleground and credits backgrounds are fixed 1080×1080 squares.
- The tutorial speech bubble is also stretched to the screen's width.

**Why it matters.** At 1080×1080 it all lines up. Anywhere else it doesn't:
- On a 16:9 monitor the square minigame art is stretched sideways.
- On a 1440p screen the UI shrinks and the paw's limits no longer match the art.
- In a browser at 600 pixels tall, half the UI would be off-screen.

The browser version can't ship like this.

**Proposed change.**
- Switch every screen-space canvas to "Scale With Screen Size" at a 1080×1080 reference, matched to height. A
  canvas unit is then always 1/1080 of the screen height, so the existing pixel limits stay right at any
  resolution.
- Give the stretched minigame panels a fixed 1080×1080 square in the centre, the same as the kite and credits
  art, so nothing is distorted. The black fade panel keeps covering the whole screen.
- Keep the game square around it: on Windows the sides beyond the art stay black. The browser build gets a page
  that keeps the game square, as large as the window allows, on black (like Flood This!!).

All of these are scene changes, made through the editor.

**Effort / risk.** M / medium (13 screen-space canvases across 7 scenes). It needs a look at each minigame afterwards.
**When.** Before the browser build.

**Done.** All 13 screen-space canvases scale from 1080×1080 (Expand); 11 panels keep their design rectangles, centred; cameras clear to black. Not checked by hand yet.

### 2. Two minigames restart when E is pressed again, and the lever un-breaks

**What.**
- **Duck and door minigames restart.** `DuckMiniGameController` and `DoorMinigameController` start the
  minigame on every E press while the kitty is in range, with no check that it already started. The kitty
  can't move during the minigame, so it stays in range: a second E press shows the googly eyes again and resets
  the panels mid-game. The kite minigame already has this check.
- **The window breaks more than once.** `DuckReaction` starts the break-the-window sequence on every swat
  once the count reaches 20. Swats in the 1.2 seconds before the scene moves on start it again, so the
  falling-kitty animation runs several times on top of itself.
- **The lever un-breaks.** `LeverInteraction` keeps toggling after it breaks. Swatting the lever spot again
  brings the up, middle or down lever back over the broken one.

**Why it matters.** All three are easy to hit by mashing, which is exactly what these minigames ask for.

**Proposed change.** A "started" or "done" flag in each of the three places.

**Effort / risk.** S / low.
**When.** Before release.

**Done.** One flag each: the duck and door minigames start once, the window breaks once, a broken lever stays broken.

### 3. Browser build details

**What.**
- The Exit button on the credits calls `Application.Quit()`, which does nothing in a browser.
- The web player settings are still Unity's defaults: a 960×600 page and the standard template.
- The music, textures and the decompression fallback were handled in phase 3.

**Proposed change.**
- Hide Exit in the browser build. Play again stays.
- Add a web page template that keeps the game square on black and refits on resize and fullscreen.
- Set the default web size to 1080×1080 (or smaller and square).

**Effort / risk.** S / low.
**When.** With 1, before the browser build.

**Done.** Exit is hidden in browser builds, a square `NoKittyNo` web template keeps the game square on black, and the default web size is 720×720.

### 4. The blimp intro panel has two owners

**What.** In the Blimp scene, `AbductionSequenceStarter` and `FallingKittyController2` both show and hide
`FirstCanvas`:
- The starter sits on `FirstCanvas` itself and hides it after 2 seconds. Switching off its own object stops its
  coroutine, so the call it was supposed to make afterwards (starting the fall) never happens.
- The fall controller starts on its own anyway, waits 3 seconds and hides the panel again.

The result plays fine today: the panel shows for 2 seconds, then the fall starts at 3.

**Why it matters.** Changing either timing does something surprising, and the starter script does nothing useful.

**Proposed change.** Remove `AbductionSequenceStarter` from the scene and set the fall controller's panel time
to 2 seconds, so it plays the same way with one owner.

**Effort / risk.** S / low.
**When.** Whenever; it's tidy-up.

**Not done.** Not picked; it plays correctly as it is.

### 5. Near-copies

**What.**
- `LandingDialogueTrigger` and `LandingDialogueTrigger2` are the same script with a different default line.
  The line is set in the scene anyway.
- `FallingKittyController` and `FallingKittyController2` share the falling code. The first one also has
  leftover variables from edits during the jam (`position2` is assigned three times and never used).

**Proposed change.**
- Replace the two landing triggers with one script.
- Tidy `FallingKittyController` so it reads the way it plays.
- Leave the two fall sequences as separate scripts: they're different scenes with different phases, and merging
  them gains little.

**Effort / risk.** S / low (one component swap in the Blimp scene).
**When.** With 7.

**Not done.** Not picked.

### 6. Scratches pile up across replays

**What.** `KittyScratch.SpawnedScratches` is a static list that collects every scratch mark. It's never
cleared, so each Play again adds to it. `ScratchSequenceManager` skips the dead entries, so nothing visible goes
wrong.

**Proposed change.** Clear the list when the Blimp scene starts.

**Effort / risk.** S / low.
**When.** With 7.

**Not done.** Not picked; harmless.

### 7. Leftovers

**What.**
- **Folders and namespaces:**
  - The project's own files sit in `Assets/Assets/`, a folder inside a folder, and most scripts use the
    namespace `Assets.Scripts`.
  - Five scripts have no namespace at all: `AbductionSequenceStarter`, `BGMManager`, `FallingKittyController`,
    `FallingKittyController2` and `LeverPickupHandler`.
- **File names:** five don't match their class names (`BGManager.cs` holds `BGMManager`,
  `DoorMiniGameController.cs` holds `DoorMinigameController`, `KiteMiniGameController.cs` holds
  `KiteMinigameController`, `kittyScratch.cs` holds `KittyScratch`, `RealCreditsPanel.cs` holds
  `RealCreditsController`). Unity loads them fine.
- **Dead code:**
  - commented-out code in a few scripts
  - a doubled `if` in `KittyMovement.FlipSprite`

**Proposed change.**
- Rename the files to match their classes, keeping their `.meta` files so scenes keep their references.
- Put every script in one namespace.
- Remove the dead code.
- Moving `Assets/Assets/*` up one level is possible through the editor, but it touches every asset path, so I'd
  only do it if the nesting bothers you.

**Effort / risk.** S / low (M / low with the folder move).
**When.** Before publishing.

**Not done.** Not picked.

### 8. Tests

**What.** There are none. The game is a chain of timed sequences with simple counters (20 swats, 10 lever
toggles, 7 scratches, 3 credits), so there's no rule logic that could quietly break and a test would catch.

**Proposed change.** No tests. The fixes in 2 and 4 are one-line guards that are easier to check by playing.

**No tests**, as proposed.

---

## Suggested order

**Before the browser release:** 1, 2 and 3. They are what the browser version needs, and 1 is the canvas rework
you asked for.

**Before publishing the source:** 4, 5, 6 and 7, all small tidy-ups.
