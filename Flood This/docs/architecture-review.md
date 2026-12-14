# Architecture review

A map of how Flood This!! fits together, then the problems in the code. Each problem has a proposed change,
its size and risk, and whether it should happen before the next release or can wait. Nothing here has been
implemented; pick the items to do.

**Status:** each problem keeps its original write-up; the line under it says what happened. Fixes are logged in
`docs/BUGLOG.md`.

Effort: **S** = under an hour, **M** = an afternoon, **L** = a day or more.
Risk: how likely the change is to break something that works today.

---

## How the game is put together

41 scripts (about 2,900 lines) in five folders. There are also two generated input classes,
`Player_1_Controls` and `Player_2_Controls`, which sit loose in `Assets/`.

The game runs through four scenes in a fixed order: `Title_Screen`, `Tutorial`, `Main` and `High_Score`.
Data crosses scenes through one kept object (`PlayerSelectionManager`) and a few static fields.

**Title and selection** (`Title_Screen`)

| Script | Job |
|---|---|
| `StartManager` | "Press start", the menu and the high-score panel. It builds its own keyboard-only input actions (Enter, Space, Numpad +). |
| `SelectorController`, `ItemSelectorController` | Each player's cursor over the four ants, then over the six leaves. Driven by `PlayerInput` events. |
| `SelectionPhaseManager` | Collects both locks, moves from the ant phase to the item phase, shows the ready panel, then loads `Tutorial`. |
| `PlayerSelectionManager` | Kept between scenes. It holds each player's ant, leaf, device and input asset. |
| `DeviceBinder` | Pairs the keyboard to both players. Also used in `Main`. |

**Tutorial** (`Tutorial`)
- `TutorialSpawner` loads each player's ant from `Resources/Ants`, shows the chosen leaf and gives it its input map.
- `DropController` drips water.
- `InstructionTrigger` and `PourZone` show hint panels.
- `MiniPuddleSpawner` makes a small puddle after three drops.
- `TutorialContainerMonitor` walks each player through "leaf full, go pour" and then loads `Main`.
- `TutorialSkipWatcher` lets Player 1 hold Select to skip.

**The match** (`Main`)
- **Spawning:** `MainSpawner` does the same job as `TutorialSpawner`.
- **Weather:** `WeatherManager` runs a fixed list of calm and rain phases. It drives `CloudController` (white or grey clouds) and `RainController` (drop spawning).
- **Flooding:** `RainDropBehavior` moves each drop and splashes it on the ground or a puddle. A drop that hits a leaf goes into that player's `DropCollector` instead. `PuddleSpawner` counts drops that reach the floor:
  - small puddles first
  - then one long puddle
  - then a wave layer that stacks upward every 8 drops
  - `CurrentContactPoint` is the current water surface
- **Players:** `PlayerInputHandler` handles walking, jumping and pouring the leaf out in a pour zone. `PlayerAnimations` plays the animations and, after death, floats the body on the water. `OxygenHUD` drains air while the head is below the surface and kills the ant at zero.
- **Ending the match:** `DeathManager` waits for two deaths, freezes the `MainHUD` clock, stores the time in `GameOverData` and loads `High_Score`.
- **Music:** `MainSceneMusicManager` switches between calm, mid and danger music by water height. `BackgroundMusicManager` (kept) plays the menu music everywhere else.

**Scores** (`High_Score`)
- `NameEntryController` lets each player pick four letters.
- `NameEntryManager` saves the pair's time through `HighscoreManager`, which keeps the top 15 in `highscores.dat`.
- `HighscoreDisplay` and `HighscoreDisplayTitle` draw the table.
- Holding Select returns to the title.

---

## Problems

### 1. High scores are saved with `BinaryFormatter`

**What.** `HighscoreManager` writes the list to `persistentDataPath/highscores.dat` with `BinaryFormatter`.
Each name entry also saves the file twice and redraws the table twice:
- `AddScore` saves, then `RegisterName` saves again.
- `AddFinalScore` redraws, then `RegisterName` redraws again through `SendMessage`.

**Why it matters.** `BinaryFormatter` is obsolete in current .NET and unsafe to read. On a web build it is the
part most likely to fail. Browser builds also don't keep files written to `persistentDataPath` unless they are
flushed to the browser's storage. So the web version would probably never remember a score.

**Proposed change.**
- Store the table as JSON (`JsonUtility`) in `PlayerPrefs`, which works the same on Windows and in the browser.
- Keep a one-time import of an existing `highscores.dat` on Windows, so scores already on someone's machine carry over.
- Save once and redraw once.

**Effort / risk.** S–M / low.
**When.** Before the web build.

**Done.** Saved as JSON in PlayerPrefs through `Rules/ScoreTable`; an old `highscores.dat` is imported once on Windows. One save and one redraw per game.

### 2. The score screen only listens to Player 1's hold, so it can't be left

**What.** `NameEntryManager.Update` adds time to `_holdTimers[0]` while Player 1 holds Select. It never adds
any to `_holdTimers[1]`, yet it waits for **both** to reach `holdDuration` (1 s). Player 2's timer stays at 0,
so the return to the title never fires.

The same flow is the only place that clears `StartManager.AntSelected`. While that flag is set, the title
menu ignores Start and Select. Any other way back to the title would leave the menu locked.

**Why it matters.** After a match, the game sits on the score screen until it is closed, unless I'm missing
another exit. **How have you been getting back to the title?**

**Proposed change.**
- Read Player 2's Select the same way as Player 1's. If you want one player's hold to be enough, accept either.
- Reset `AntSelected` and `SkipToMenu` when the title scene starts, not at the end of the score screen.

**Effort / risk.** S / low.
**When.** Before release.

**Related.** Only Player 1 can skip the tutorial; the Player 2 half is commented out. Tell me if that's on
purpose.

**Done.** Either player holding Select returns to the title, and the title clears `AntSelected` itself. Only Player 1 can skip the tutorial, as before.

### 3. Jumping and the ground check

**What.**
- **Coyote time never happens.** `OnJump` only takes the press while `_isGrounded` is true, and walking off an edge sets it false at once. The coyote timer is counted down but never used.
- **Leaving one ground collider means "not grounded",** even while standing on another (floor and a puddle, or two floor pieces). The player can then refuse to jump until they land again.
- **A press made just before landing is lost** (no jump buffer).
- **Pouring code that does nothing:**
  - `PlayerInputHandler` has its own `_isPouring` and `_actionPressed`, which are never set; the real pour timer is in `PlayerAnimations`.
  - `_canPour` and the pour zone are fine.
- **`OnDisable` throws** if the ant has no `PlayerInput`.

**Why it matters.** Jumps are eaten at edges and on uneven ground. This is the same family of problems Surface
had, and the fix that worked there (coyote time plus a jump buffer) applies directly.

**Proposed change.**
- Ground check from current contacts: `IsTouching` with a ground filter, checking that the contact normal points up.
- Real coyote time and a short jump buffer.
- Delete the dead pour fields and guard `OnDisable`.
- Keep `moveSpeed` and `jumpForce` as they are.

**Effort / risk.** M / medium. This changes feel, so you'd test it by hand.
**When.** Before release.

**Done.** Contact-based ground check, working coyote time, a 0.12 s jump buffer, dead pour fields removed, `OnDisable` guarded. Not feel-tested by hand.

### 4. "Leaf is full" is the number 8 in three places

**What.** `DropCollector.maxDrops` is 8 in the Inspector. Two other places also hard-code 8:
- `RainDropBehavior` checks `CurrentDropCount != 8`.
- `TutorialContainerMonitor` checks `>= 8`.

`PuddleSpawner` also hard-codes 8 drops per wave layer, and 1.88 as the height that ends the rain (see 8).

**Why it matters.** Change the capacity on the prefab and the drop, the tutorial and the HUD disagree.

**Proposed change.** Add `DropCollector.IsFull` and use it in both places. Make the two puddle numbers Inspector fields.

**Effort / risk.** S / low.
**When.** Before release.

**Done.** `DropCollector.IsFull` is used everywhere; drops per wave layer and the flood height are Inspector fields on `PuddleSpawner`.

### 5. Three pairs of near-copies

**What.**
- **Spawners:** `MainSpawner` and `TutorialSpawner` are the same spawn code. Both turn `PlayerInputHandler` off and on by searching every component for a type *name* containing "PlayerInputHandler".
- **Score tables:** `HighscoreDisplay` and `HighscoreDisplayTitle` are identical apart from `Start`.
- **Selectors:** `SelectorController` and `ItemSelectorController` share all the cursor movement. The item one adds a "wait for the jump key to be released" workaround, so the press that locked the ant doesn't also lock a leaf.

**Why it matters.** A fix in one copy doesn't reach the other. This has already happened: the tutorial
spawner had its logging cleaned up and the main one didn't.

**Proposed change.**
- One `PlayerSpawner` used in both scenes, with `GetComponent<PlayerInputHandler>()`.
- One `HighscoreTable`, with a "draw on start" checkbox.
- One `SelectionCursor` used for both phases. The item phase starts on the next fresh press instead of waiting for a release.

All three changes swap a component in a scene, which I do through the editor.

**Effort / risk.** M / low–medium (scene components get replaced).
**When.** After release, or together with 6, since the selectors are rewritten for gamepads anyway.

**Not done.** Left for the next time these scripts are reworked.

### 6. Input is handled five different ways, and only the keyboard works

**What.**
- **Title:** `StartManager` builds actions in code, bound to Enter, Space and Numpad +.
- **Selection:** the selectors are driven by `PlayerInput` events.
- **Tutorial skip and name entry:** new instances of the generated `Player_1_Controls` / `Player_2_Controls`.
- **Match:** a `PlayerInput` per ant, with an action map copied at spawn.
- **Device pairing:** `DeviceBinder` pairs the one keyboard to both players.

Gamepad code is commented out in `DeviceBinder` and `StartManager`.

**Why it matters.** This is the work behind the gamepad version and later the phone version. With five input
paths, each screen needs its own gamepad fix.

**Proposed change.**
- Merge the two `.inputactions` files into one asset with a Keyboard Left, Keyboard Right and Gamepad scheme.
- Pair devices once at the title: either keyboard half or a gamepad per player.
- Route every screen through the player's own actions.
- Put the gamepad prompts you already have into the tutorial.

**Effort / risk.** L / medium.
**When.** After this cleanup, as its own feature branch.

**Not doing.** The game stays keyboard-only. NES pad support was added and then removed again. The `DeviceBinder` in `Main`, which had no players assigned and threw every match, was removed.

### 7. Lookups that are repeated, by string, or go stale

**What.**
- **Every frame after death:** `PlayerAnimations.FloatWithWater` calls `FindFirstObjectByType<PuddleSpawner>()`, because `floatTarget` was set at spawn and points at a puddle that has since been destroyed.
- **Every collision:** `RainDropBehavior` looks layers up by name (`LayerMask.NameToLayer` four times).
- **Child objects by name:** `HoldPoint`, `CounterHUD`, `OxygenHUD`, `PlayerHead` and `IconImage` are found with `transform.Find` in four scripts.
- **`??` on Unity objects:** both music managers use `GetComponent<AudioSource>() ?? AddComponent`, which doesn't work on Unity's fake-null objects. `PuddleSpawner.CurrentContactPoint` uses `?.` on a GameObject the same way.

**Why it matters.** None of these is broken today. The stale `floatTarget` is a trap for the next change, and
the `??` checks can hide a missing component.

**Proposed change.**
- Use `PuddleSpawner.Instance` and drop `floatTarget`.
- Cache layer masks.
- Serialize the child references on the ant prefab.
- Use plain null checks.

**Effort / risk.** S / low.
**When.** With 5, or whenever these scripts are touched.

**Not done.** Left for the next time these scripts are reworked.

### 8. When the water reaches the top, the game stops ending

**What.** When the stacked wave layer reaches y = 1.88, `PuddleSpawner` calls
`WeatherManager.ForceCalmWeather()`. That stops the weather cycle for good, stops the rain and pauses the
clock. If an ant is still alive at that point, nothing else can happen: no more rain, the clock stays frozen,
and no game over.

Separately, after the last of the 12 weather phases (about 13 minutes), the final rain simply continues.
That's fine, but the phase list is written in code even though `WeatherPhase` is already serializable.

**Why it matters.** I can't tell from the code whether an ant can survive a full flood. **If one can, the match
never ends. Can it?**

**Proposed change.**
- If an ant can survive, treat a full level as game over (or keep the rain going).
- Move the phase list onto `WeatherManager` in the Inspector, with the current values, so tuning doesn't need code.

**Effort / risk.** S / low.
**When.** Before release, if the stall can happen.

**No change needed.** The water stops about 1.3 units above the highest place an ant can stand, under a full-width ceiling, so every match ends in drowning. The phase list is still written in code.

### 9. Leftovers

**What.**
- **Log calls left in:**
  - `SelectorController` logs every cursor move.
  - `NameEntryManager` logs "Cleared all previous InputUsers".
  - Builds pay for these, and the web build most.
- **Commented-out code in most files:** an old `PourZone`, the high-score wipe shortcut, test weather and many `Debug.Log` lines.
- **Unused code:**
  - `AntSlotUI` is on the title screen, but nothing calls it.
  - `SelectorController.SetGreyedOut`, `GetCurrentIndex` and `isLocked` aren't used by anything else.
  - `NameEntryManager.Awake` and `Start` both clear input users.
- **Names and folders:**
  - Three files don't match their class names (`TutorialSkip.cs` holds `TutorialSkipWatcher`; `HighScoreManager.cs` holds `HighscoreManager`; `HighScoreEntry.cs` holds `HighscoreEntry`). Unity loads them fine.
  - `CloudMover`, `DropCollector` and `DropController` have no namespace.
  - The generated input classes are in the `Assets` root.

**Proposed change.**
- Remove the logs and dead code.
- Rename the files to match their classes, keeping the `.meta` GUIDs so scenes keep their references.
- Put the generated classes under `Scripts/Input`.
- Remove `AntSlotUI` from the title screen if you confirm it's unused.

**Effort / risk.** S / low.
**When.** Before release.

**Done.** Commented-out code and debug logs removed, `AntSlotUI` and the unused selector code deleted, files renamed to match their classes, the input actions moved to `Assets/Input`, and the three scripts given a namespace.

### 10. No tests

**What.** Nothing is tested.

**Proposed change.** Test only the logic that can quietly break, after moving it into small plain classes:
- the high-score table: sort, trim to 15, and the save format round-trip including the old-file import (from 1)
- the leaf capacity (from 4)

No play-mode tests.

**Effort / risk.** S / low.
**When.** Alongside 1 and 4.

**Done.** Nine EditMode tests cover the score table. The leaf capacity is a one-line check and has no test.

---

## Suggested order

**Before the next release:** 1, 2, 3, 4, 8 (if the stall is real), 9 and 10. They are small apart from 3, and
1 is required for the web build.

**After:** 6 (gamepad, then phone) as its own feature, with 5 and 7 folded into it, since it rewrites the same
scripts.

**Two questions for you:**
- How have you been leaving the score screen (item 2)?
- Can an ant survive a full flood (item 8)?
