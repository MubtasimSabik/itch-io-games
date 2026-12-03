# Level: Stage 3, "The Factory" (working title)

Built by `NRB/Build Stage 3 Scene` (`Assets/_Project/Editor/Stage3SceneBuilder.cs`). This document is the design; the
builder is the blockout. Title on the card: `Stage3SceneBuilder.Title` (placeholder until the developer names it).
Boss Stan's intro (developer, 2026-12-02): "Huh! So you already got through George and Mike?" / "Doesn't matter.. this is where you'll respawn 50 times!". Defeat line (a thought): "(Is Chez a type of French cheese..??)".

## Intent

**Player fantasy:** Kruft and Chez break into the factory where Stan's crew works, and the place itself fights back:
fire vents that **blast on the beat**. A player who listens can stroll through the fire between bursts and toss
grunts into it; one who doesn't gets launched. The rhythm the whole game teaches becomes the terrain.

**Pacing arc:** walk in, meet one vent alone (learn it safely) → loading-bay brawl around a vent (use it) → climb the
machines to the mezzanine (release, a hidden health shelf) → mezzanine fight between two vents firing on alternate
beats (pressure) → drop down, health → the assembly line: three vents firing one after another, a rolling wave of
fire, three grunts (climax before the boss) → health → Boss Stan between two slow vents → the door to Stage 4.

**The one moment to remember:** the assembly line. Three vents fire in sequence across the bar, a wave of fire
rolling down the line in time with the music, while you fight three grunts in it and toss them into the wave.

**New mechanic, taught by space:** the flame vent (`Level/FlameVent`; fire at first, changed to fire by the developer: fire shouldn't hurt robots). The first vent sits alone in the entrance
corridor, before any enemy: it glows orange on the beat before it fires, then bursts on the beat (8 damage and a
straight-up launch for Kruft; grunts are immune to it, developer 2026-12-02). Then it appears in fights, then in sequences.

**Narrative beat:** deeper into the villains' operation; Chez tags along and hides in corners during fights.

## Layout specification

- **Shape language:** linear interior, two levels (floor 0 m, mezzanine 6 m).
- **Critical path:** ~160 m (x -4 → 158). **Estimated playtime:** 5-6 minutes.
- **Optional area:** a shelf over the machine climb (y 6.4, x 44-47.5) with a health pack, reached by jumping back
  from the top machine step.
- **Music:** `background_1` (140 BPM, steady); vents fire every 2, 4 or 8 beats.

```
 y
 6 |                ▭+HP   ┌──────── MEZZANINE  E2 (V3 V4 alternate) ────────┐
 4 |                   ┌─┐ │                    ▭ perch                     │
 2 |        ▭ perch  ┌─┘ └─┘                                                └┐
 0 |DOOR  V1   E1 ( V2 )  steps                                    drop    HP  E3 (V5 V6 V7 wave) HP │ BOSS STAN (V8 V9) DOOR
   x -4    9   15-42      46 50 56                                    92   95  97 ─────────── 130  133 ───────────── 158
```
(V = fire vent, ▭ = one-way kit platform; machine steps and mezzanine are solid)

## Encounter list

| ID | Where | Enemies | Read time | Tactical options | Fallback |
|----|-------|---------|-----------|------------------|----------|
| E1 | Loading bay, x 15-42 | Stan's Grunt 3 (x 30), George's Grunt 3 (x 37) | Visible past the first vent | Fight around V2 (every 4 beats, beat 2) and knock them into it; or take the perch above it (y 2.6) | The perch |
| E2 | Mezzanine, x 58-90 (y 6) | Leela's Grunt 3 (stomps), Mike's Grunt 3 (heavy punch) | Seen as you top the machine steps | V3 and V4 fire on alternate beats: step between them; perch at 8.6 | The perch over the middle |
| E3 | Assembly line, x 97-130 | Stan's, Leela's, George's Grunt 3 | Seen on landing from the mezzanine | V5 / V6 / V7 fire on beats 1 / 2 / 3: a rolling wave; perches at 3.6 above the line are out of the fire | Either perch |
| E4 | Boss arena, x 133-158 | Boss Stan (punch + kick) | Visible from the gate | V8 / V9 fire every 8 beats, half a cycle apart: bait him onto them; perch in the middle | The perch |

## Pacing chart

```
Time  | Activity                        | Tension | Notes
------|---------------------------------|---------|---------------------------------------------
0:00  | Walk in, the first vent (V1)    | Low     | Learn: glow = next beat it fires
0:20  | E1 loading bay (2) + V2         | Medium  | First chance to fire a grunt
1:10  | Machine climb, optional shelf   | Low     | Vertical release, reward
1:30  | E2 mezzanine, V3/V4 alternating | Med-high| Stomps + fire
2:30  | Drop, health                    | Low     | Breather
2:45  | E3 assembly line, the wave (3)  | High    | The memorable moment
3:50  | Health, boss gate               | Low     |
4:00  | Boss Stan between slow vents    | Climax  |
5:15  | Door to Stage 4                 | Release |
```

## Readability review (greybox)

- [x] Every vent has orange hazard strips and glows orange a full beat before it fires
- [x] The first vent is met alone, before any enemy
- [x] Every enemy is in view before its fight starts; Chez hides at each arena's entry corner
- [x] Cyan lights at the foot of the climb and at the mezzanine drop; the exit door lit cyan

## Art handoff

- **Gameplay-critical:** floor and mezzanine heights (0 / 6), machine steps (2 / 4), perch heights (perches over
  vents at 3.6 sit above the 3.2 m fire column), vent positions and their beat settings (`everyBeats`, `phase`),
  gates, fight triggers.
- **Dressable:** kit props, work lights, the factory picture (`Level/Backdrop/FactoryWall`).
- **Fire tuning:** `Data/Attacks/Hazards/Hazard_Flame` (damage, launch, column size); per vent: timing, active time,
  plume size, glow on the `FireVent` component.

- Fire hurts enemies as well as Kruft (developer 2026-12-02). Grunts read each vent's beat timing and wait at its edge or step out before it bursts, so they only burn when knocked in or caught mid-attack: tossing them into a burst is a tactic.
