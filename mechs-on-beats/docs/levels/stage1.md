# Level: Stage 1, "The Streets" (design name "The Neon Mile")

Built by `NRB/Build Stage 1 Scene` (`Assets/_Project/Editor/Stage1SceneBuilder.cs`). This document is the
design; the builder is the blockout. Change one, update the other.

## Intent

**Player fantasy:** hot pursuit. The villains just blew a hole in Kruft's wall and carried his friends off into the
city. He lands in the street with their trail still fresh and fights his way *up* through George's turf, street to
rooftops, until he corners George on the highest roof with the whole skyline behind them.

**Pacing arc:** read the street (low) → street brawl (medium) → climb (release) → rooftop fight (medium-high) → gap
jump (traversal, vista) → split-level rooftop fight (high) → breather + health → boss on the top roof (climax) → exit
door (resolution).

**The one moment to remember:** fighting Boss George on the top roof (10 m up) under a big magenta sign, the neon
skyline filling the screen behind them.

**Mechanics used, taught by space, not text:**
- *Climbing with one-way platforms:* every climb is a staircase of kit platforms, each step ≤ 2.2 m (jump 3.2 m), lit
  by a cyan lamp at its foot so the way up reads at a glance.
- *Running jump:* the 4.5 m rooftop gap is only crossable running (walk ≈ 3 m, run ≈ 5.9 m). The tutorial teaches it;
  hazard stripes on both roof edges mark it. A miss isn't a death: ledges inside the gap climb back out.
- *Fighting from height:* every fight has a one-way platform or step above it, a fallback spot and a place to
  air-attack from (grunts can't reach more than 1.5 m up).

**Narrative beat:** the villains' trail. Tipped-over crates and a smashed fence where Kruft lands, George's grunts
holding the streets, George waiting on his roof. When George is 30% into the screen he talks (George: "Soo, you got
through our grunts?" / "It's just level 1 bruh!", Kruft: "...") and the fight starts (developer lines, 2026-12-02).

## Layout specification

- **Shape language:** linear, rising. Street (0 m) → Roof A (6 m) → Roof B (6 m, a 8.2 m block in the middle) →
  Roof C (10 m).
- **Critical path:** ~150 m (x 0 → 150).
- **Estimated playtime:** 4-6 minutes.
- **Optional area:** a ledge above the first climb (y 8, x 50-53), reached by jumping back from Roof A. It holds a
  health pack, visible on the way up.
- **Camera:** distance 24, pitch 3°, height clamp 3.6-14.

```
 y
10 |                                                    ┌─────── ROOF C ──── E4 BOSS ─────┐[DOOR]
 8 |              [+HP ledge]                     ▄▄▄▄  │   ▭            ▭                │
 6 |                   ┌──── ROOF A ── E2 ──┐  ┌─ ROOF B ─┤█E3█├──────────┤                │
 4 |               ▭   │                    │▭ │                          │                │
 2 |   ▭      ▭  ▭     │                    │▭ │                          │                │
 0 |LAND ─── E1 STREET ┘                    └gap┘                          └────────────────┘
   x 0     16   36 44  56                   80 84.5   96 101     112  118                150
```
(▭ = one-way kit platform, █ = solid raised block, gap = 4.5 m with climb-out ledges inside)

## Flow

```
[Drop-in / landing street] → [E1 street brawl] → [Climb 1] → [Roof A: E2]
                                                  ↑ optional jump back: [+HP ledge]
→ [Gap: running jump] → [Roof B: E3 split level] → [+HP, climb 2] → [Roof C: E4 Boss George] → [Exit door]
```

## Encounter list

| ID | Where | Enemies | Read time (entry) | Tactical options | Fallback |
|----|-------|---------|-------------------|------------------|----------|
| E1 | Street, x 16-42 | 2× Stan's Grunt 1 (patrolling, x 28 / 36) | Both visible from the landing (12 m away) before they can see him | Fight on the street; or hop onto the fire escape (y 2.6, x 22-26) and air-attack down; flankers come through you, so face both ways | Fire escape above the fight |
| E2 | Roof A, x 58-80 | Leela's Grunt 1 (kicks, jump-stomp), Mike's Grunt 1 (heavy punches) | Seen from the top of the climb, patrolling the far half of the roof | Take the stomper first while Mike hangs back (token limit 2); use the AC unit platform to dodge the stomp | Rooftop platform (y 8.4, x 66-70) |
| E3 | Roof B, x 86-112 | George's Grunt 1 (x 92), Leela's Grunt 1 on the raised block (x 99, 8.2 m), Stan's Grunt 1 (x 106) | All three in view on landing from the gap | Fight on the low roof and let the block-top grunt come down; or take the high ground on the block and knock them off it | The raised block's top (2.2 m up) |
| E4 | Roof C, x 121-150 | Boss George (kick, punch, jump-stomp) | Visible from the top of climb 2, standing under the big sign | Bait the stomp, punish the landing; two one-way platforms (y 12.4) to escape the stomp shockwave | Platforms at x 126-130 and 140-144 |

All fights: gates close behind and ahead once you're inside, the camera locks to the arena, and enemies already
patrol there (no ambushes in this stage).

## Pacing chart

```
Time  | Activity                     | Tension | Notes
------|------------------------------|---------|---------------------------------------------
0:00  | Drop-in, landing street      | Low     | The villains' trail: tipped crates, smashed fence
0:15  | E1 street brawl (2)          | Medium  | Crowd flanking, fire escape option
1:00  | Climb 1 (+ optional HP)      | Low     | First vertical beat, skyline opens up
1:20  | E2 Roof A (2, mixed moves)   | Med-high| First mixed moveset; stomp vs. heavy puncher
2:10  | Gap run                      | Low     | Vista; running jump under no pressure
2:25  | E3 Roof B split level (3)    | High    | First 3-enemy fight, high ground matters
3:30  | Breather: HP + climb 2       | Low     | Guaranteed health before the boss; the sign comes into view
3:45  | E4 Boss George               | Climax  | Top of the city
5:00  | Door, exit to Stage 2        | Release | Lit cyan, the only cyan door on the roof
```

## Readability review (greybox)

Critical path
- [x] The way on is always to the right and up; every climb has a cyan lamp at its foot
- [x] The exit door is the only lit door on Roof C (cyan light), opposite the entry side
- [x] No dead ends that look like exits; no death pits (the gap has climb-out ledges)

Combat
- [x] Every enemy patrols in view before the player reaches it (sight 9 m vs. a ~15 m wide view)
- [x] At least 2 tactical options per fight (ground / high ground)
- [x] A fallback spot in every arena

Exploration
- [x] The optional health ledge is visible from the climb below it (temptation)
- [x] The guaranteed pack before the boss sits on the critical path

## Art handoff

- **Gameplay-critical (don't reshape without re-checking jump reach):** the street, building bodies (roof heights 6 /
  8.2 / 10), every one-way platform's height and x range, the gap width (4.5 m), the gates and fight triggers.
- **Dressable freely:** kit props, signs, lamps, the low back wall, the skyline (`Level/Backdrop/Skyline`).
- **Surfaces:** building bodies and the street use `M_Level_MetalPanel` (`NeonRhythmBrawl/NeonTiled`, the
  developer's `metal_panel_tile.png`, 4 m per tile, box-mapped so it never stretches; its neon pixels glow and pulse
  on the beat). One-way platforms are the Cyberpunk kit's `Platform_4x1` / `Platform_2x1_Empty` (1.6× scale) over
  invisible exact colliders.
- **Lighting:** cool cyan lamps mark climbs (guidance), warm pink lamps light fights, a magenta light marks the boss
  sign, a cyan light marks the exit door.

## Playtest log

- 2026-12-02, first greybox (36 m street, then 160 m): too small at first; enemies dropping in read as cheap;
  camera too tight; they could be herded to one side → pass-through + flanking. This layout is the first designed
  pass; next: play it end to end and time each beat against the pacing chart.
