# Stage 4: the foundry (final stage)

Developer design 2026-12-02. Built by `NRB/Build Stage 4 Scene` (`Editor/Stage4SceneBuilder`); the finale runs in `Story/LeelaFinale`.

## Intent
The last fight should feel like a gauntlet. You think you're beating Leela, she runs off up the lift with Mackie, and the whole hall rebuilds itself into a tower full of every grunt you've beaten so far. Remember-this moment: **the three tiers crashing down while she rides the lift up beside Mackie's cage.**

## Flow
```
[Walk in through the door at 13.8 to 19.4] → approach (to 22) → Leela 30% into the screen: her intro talk (Stage4_Leela_Intro) → gate 22 → PHASE 1: Leela on the floor (x 26-64), Mackie caged on the lift (x 57.9, back)
   Leela < 250 HP → cutscene: "*Huff Huff*" / "I need a break..", she runs to the lift and rides up beside the cage; tiers drop (level 1, 2, top)
   → Level 1 (y 4.4): Stan's/Mike's/George's/Leela's Grunt 1   ← step up in the MIDDLE (x 43.85-47.35, y 2.2)
   → Level 2 (y 8.8): the four Grunt 2s (drop in once level 1 is cleared)                         ← step up at the RIGHT (x 55.3-58.8, y 6.6)
   → Top    (y 13.2): the four Grunt 3s (drop in once level 2 is cleared)                         ← step up at the LEFT  (x 25-28.5, y 11)
   all 12 down → cutscene: "Alright! I have healed enough!" / "Time to get back into this!", she leaps onto the top tier with 2× Leela's Grunt 3, fully healed
   → PHASE 2 on the top tier → all three down → ending: her last words, the cage bursts, Mackie flies down,
     the three talk and walk home as the camera rises and fades to black → "THANK YOU FOR PLAYING THIS DEMO",
     any key → main menu (story completed). From her defeat on: background_2 plays, the HUD fades out.
```

Hall: walls at 10.4 / 64.8 (inside 10.9-64.3), the developer's layout 2026-12-02; camera and fight locks follow it.

Music: `tense` (the tutorial's villain track) until Leela's intro ends, then `Stage_4`; `background_2` for the ending.

## Numbers
| Thing | Value | Where |
|---|---|---|
| Leela phase 1 HP | 400 (her tuning) | `Boss_Leela_Tuning` |
| Retreat below | 250 | `LeelaFinale.retreatBelow` |
| Phase 2 HP | full (400) | `LeelaFinale.returnHealth` |
| Tier spacing | 4.4 m (jump 3.2, so each climb uses its step) | builder constants |
| Lift top | 14.6 (top tier + 1.4), behind the play plane at z 3.8 | `LeelaFinale.liftTopY` |
| Tier drop | from 24 m up, 0.8 s each, 0.5 s apart, lowest first | `LeelaFinale` → Tiers |

## Notes
- The top level stays locked from its fight through Leela's last round and the ending.
- Each level locks when Kruft lands on it (end walls + solid floor) until its grunts are down; its grunts never leave it. The step up to the next level only appears once it's cleared.
- Tiers are built in place (edit them in the scene); `LeelaFinale` hides them 24 m up at load and drops them.
- Tier fights have no gates; the boss fight's gate (22) and camera lock (20-70) hold the arena the whole time.
- A grunt's sight is 3 m up/down, so each tier wakes up as Kruft reaches it (its fight trigger, or spotting him). Enemies can still jump between tiers (jump height 4.5).
- Phase 2 waits for all 12 tier grunts to be dead, not for the tier fights' triggers.
- Chez climbs the tower with Kruft and cowers on whichever tier the fight is on.
- To come: a credits screen, a stage name ("STAGE 4" placeholder). The steps up to level 2 and to the top each hold a health pack that also fills stamina.
