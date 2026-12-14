# Props palette (Cyberpunk Game Kit, Quaternius, CC0)

All kit props are in **`Assets/_Project/Art/Props/Kit/`**. Drag them into a scene and set:
- **Scale 1.6** (the kit is modelled small; 1.6 matches our 1.85 m player).
- **Y rotation 180** so the front faces the camera.
- Floor/back-wall depth: our play plane is z = 0, the floor runs z = -3..3, the back wall sits at z ≈ 3. Wall-mounted
  props look right at z ≈ 2.9; floor props at z ≈ 1.5-2.5 stay behind the fight.
- Signs, TV screens and platform decals share `Art/Materials/M_Kit_Signs` (the kit's sign texture, slightly glowing).

## Every available prop (size at 1.6 scale, width × height)

| Group | Props |
|---|---|
| **Doors & fences** | `Door` (1.1 × 1.9) · `Fence` (1.1 × 2.0) |
| **Computers & screens** | `Computer` (0.75 × 1.6) · `Computer_Large` (2.1 × 3.8) · `TV_1` (1.9 × 2.2) · `TV_2` (1.3 × 1.9) · `TV_3` (1.2 × 3.8, standing) |
| **Signs (glowing)** | `Sign_1`, `Sign_2`, `Sign_3` (2.1 × 0.7) · `Sign_4` (0.8 × 2.0, vertical) · `Sign_Small_1/2/3` (0.8 × 0.7) · corner signs `Sign_Corner_1/2/3`, `Sign_Corner_3_Fenced`, `Sign_Corner_Small1/2`, `Sign_Corner_Hazard` (stick out from a wall edge) |
| **Lights** | `Light_Square` (hanging lamp, 0.4 × 0.8) · `Light_Street_1` (0.3 × 4.6) · `Light_Street_2` (2.2 × 4.2) |
| **Pipes & cables** | `Pipe_1` (3.9 long) · `Pipe_2` (7.4 long) · `Pipe_Corner`, `Pipe_Corner_2` · `Cable_Small` (1.5 drop) · `Cable_Long` (4.0 drop) · `Cable_Thick` (2.6 drop) |
| **Wall machines** | `AC` (1.7 × 1.1) · `AC_Side` (2.6 × 1.4) · `AC_Stacked` (1.1 × 1.6) · `Antenna_1` (0.6 × 2.7) · `Antenna_2` (1.0 × 1.2) |
| **Structure** | `Support` (bracket) · `Support_Short` (1.8 × 3.5) · `Support_Long` (1.8 × 5.7) · `Rail_Short` (2.0) · `Rail_Long` (3.7) · `Rail_Corner`, `Rail_Corner_2` |
| **Platforms (blocks with supports)** | `Platform_2x2` · `Platform_4x1` · `Platform_4x2` · `Platform_4x4` (solid blocks with legs, 3.5-8.5 m) |
| **Platforms (thin plates)** | `Platform_1x1_Empty` · `Platform_2x1_Empty` · `Platform_2x2_Empty` · `Platform_4x1_Empty` · `Platform_4x4_Empty` (0.35 thick; good as floor tiles / ledges) |
| **Objects** | `Lootbox` (1.0 × 0.8) · `Tank` (0.9 × 1.3) · `Lever` (0.6 × 0.7) · `Pickup_Heart` · `Pickup_Tank` |

Decorative props have **no colliders**; walkable surfaces are the plain blocks under `Level/Structure` (Ground layer)
or one-way platforms (OneWay layer). If you add a ledge made of kit platforms, put a Ground/OneWay box under it.

## What's in the Tutorial scene now (`Scenes/Tutorial.unity`)

Everything you'd move is under **`Level/Props`** and **`Level/Cast`**:

| Group | Objects |
|---|---|
| `Props/Entrance` | Door, Sign_Small_1, Lootbox |
| `Props/FriendsWorkshop` | Computer, Computer_Large, TV_1, TV_2, Tank |
| `Props/TrainingArea` | BagBeam (the bag hangs from it), 2 × Support_Long, Sign_2 |
| `Props/Ceiling` | 2 × Pipe_2, Cable_Long, Cable_Thick, AC_Side |
| `Props/Lights` | 3 × Light_Square, each with a PointLight child (warm, warm, cyan) |
| `Cast` | FriendBot_Legs, FriendBot_Arms, PunchingBag (move the root; `Pivot` is the rope top), Leela_Dummy |

Gameplay pieces (move with care): `Level/Structure` (floor sections, walls, ceiling, back wall), `Level/AfterCollapse`
(chasm respawn point + trigger, exit trigger, void), `PlayerSpawn`. The room collapse removes `Floor_Collapse`
(the chasm, x 6-9.5) and `Floor_Exit` (the drop, x 13-16); right-click `Level` → **Collapse Floor** in Play mode to test.
