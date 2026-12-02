# Level: Stage 2, "The Rooftops" (working title)

Built by `NRB/Build Stage 2 Scene` (`Assets/_Project/Editor/Stage2SceneBuilder.cs`). This document is the design; the
builder is the blockout. Change one, update the other. Title on the card: `Stage2SceneBuilder.Title` (placeholder
until the developer names it). Dialogues come later (developer, 2026-12-02).

## Intent

**Player fantasy:** chasing Mike across the roofs, high above a city you never touch. Every gap is a threat and an
opportunity: a mistimed jump costs health, but a well-placed hit sends a grunt over the edge.

**Pacing arc:** land (low) → a gap you can walk over (teach: gaps hurt, safely) → edge fight (medium) → two-route gap
(stepping slab or running jump) → raised-roof fight with stompers (medium-high) → long downhill running jump (vista)
→ health → three-grunt fight between two gaps (high) → stepping-slab gap → Boss Mike in front of the cage (climax) →
door (resolution).

**The one moment to remember:** beating Mike right in front of the cage with Chez (the legged bot) locked inside,
lit magenta, behind him.

**Mechanics, taught by space:**
- *Chasms:* falling in costs 10 health and puts Kruft back at the edge he jumped from (`FallRespawn.damage`); if the
  fall would kill him, the stage restarts. Hazard stripes mark both edges of every gap.
- *Ring-outs:* grunts that fall into a chasm die (`FallRespawn` kills enemies). Fights 1-3 sit right at a chasm edge
  with no gate on that side, so knocking them off is always an option.
- *Two routes:* gaps 2 and 4 have a floating kit slab in the middle (two short walking jumps) as well as the running
  jump.

**Narrative beat:** Mike carried Chez this way; Chez waits in a cage on the last roof. Kruft arrives wondering "Are
rooftops a cool hangout zone for mechs?"; Mike won't give up "this little cheese" ("My name is Chez!" / "Master!
Help!"); once Mike is down ("So many socks..") the cage bursts, Chez and Kruft meet ("They were gonna make me pick up their dirty socks" /
"(You don't even have hands)" / "Time to find Mackie. Let's go!") (developer script, 2026-12-02).

## Layout specification

- **Shape language:** linear chain of roofs over a bottomless street. No ground level.
- **Critical path:** ~165 m (x 0 → 160).
- **Estimated playtime:** 4-6 minutes.
- **Camera:** distance 24, pitch 3°, height clamp 3.6-8.

```
 y
 2 |                         ┌── R3 E2 ──┐
 0 |R1 ──┐ ┌── R2 E1 ──┐ ▭ ┌┘           └┐    ┌── R4 E3 ──┐ ▭ ┌── R5 BOSS MIKE ──[CAGE][DOOR]
   |     │C1│          │C2 │      C3      │    │           │C4 │
   x 0   22 24.2       54  58.5          86 91 118        122.5                156  160
```
(C = chasm, ▭ = floating one-way kit slab; under every chasm: the fall trigger at y -12)

| Gap | x | Width | Crossing | Respawn |
|-----|---|-------|----------|---------|
| C1 | 22-24.2 | 2.2 m | walking jump | (19.5, 0.5) |
| C2 | 54-58.5 | 4.5 m, up 2 m | running jump, or slab at 55.6-57 (y 0.4) then step up | (51.5, 0.5) |
| C3 | 86-91 | 5 m, down 2 m | running jump (the drop helps) | (83.5, 2.5) |
| C4 | 118-122.5 | 4.5 m | running jump, or slab at 119.4-121 (y 1) | (115.5, 0.5) |

## Encounter list

| ID | Where | Enemies | Read time | Tactical options | Fallback |
|----|-------|---------|-----------|------------------|----------|
| E1 | R2, x 27-54 | 2× Stan's Grunt 2 (x 40, 49; one patrols near the C2 edge) | Seen from R1 across C1 | Brawl in the middle; or knock the edge grunt into C2 | Back towards the gate (27) |
| E2 | R3, x 60.5-86 | Leela's Grunt 2, George's Grunt 2 (both jump-stomp) | Seen from the C2 slab | Bait stomps, punish landings; ring-out into C3 | The left end by the gate |
| E3 | R4, x 93.5-118 | Mike's Grunt 2, Stan's Grunt 2, Leela's Grunt 2 | Seen right after landing from C3 | Use the perch (y 2.4, x 104-108); ring-outs into C4 | The perch |
| E4 | R5, x 124.5-162 | Boss Mike (heavy punches) | Seen from the C4 slab, standing in front of the cage | Two perches (y 2.4) to break his pressure; parry the heavy punch | Perches at 132-136 and 142-146 |

## Pacing chart

```
Time  | Activity                       | Tension | Notes
------|--------------------------------|---------|---------------------------------------
0:00  | Land on R1, walk the C1 gap    | Low     | Hazard stripes; a gap you can walk
0:20  | E1 edge fight (2)              | Medium  | First ring-out chance
1:00  | C2 (slab or run)               | Low     | Two routes, up 2 m
1:15  | E2 stompers on R3              | Med-high| Stomps near an edge
2:00  | C3 downhill run jump           | Low     | Vista
2:10  | Health pack, E3 (3)            | High    | Between two gaps, a perch
3:10  | C4, health before the boss     | Low     | The cage comes into view
3:30  | Boss Mike                      | Climax  | Chez in the cage behind him
4:45  | Door to Stage 3                | Release |
```

## Readability review (greybox)

- [x] Hazard stripes on both edges of every chasm; cyan lamps at each launch edge
- [x] Every enemy is in view before its fight starts
- [x] Every chasm's respawn is on the near side (you always retry the same jump)
- [x] The cage is lit magenta, the exit door cyan

## Art handoff

- **Gameplay-critical:** roof heights (0 / 2), chasm widths, slab positions, the fall triggers (y -12), gates,
  fight triggers.
- **Dressable:** kit props, the mid-ground city blocks (`Level/Backdrop/MidCity`), the skyline, the cage dressing.
- The cage is kit `Fence` panels around `FriendBot_Legs` (Chez), behind the play plane (z 1-3) so fights pass in
  front of it.
