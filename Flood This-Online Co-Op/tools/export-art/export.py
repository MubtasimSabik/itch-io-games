"""
Exports the art, music and font of the original Unity Flood This!! into the
web port.

    python tools/export-art/export.py "E:/Unity Projects/SummaryProject"

What it does:
1. Sprites: reads each PNG and its .meta (pixels per unit, pivot). The
   originals are pixel art drawn at 8x on 768 px canvases, so each sprite is
   shrunk back to its real pixel size (detected, not assumed), trimmed to its
   visible pixels, and packed into one texture atlas with a Pixi spritesheet
   JSON.
2. Level: reads the built Main scene (Build 2.5) with UnityPy and records
   every placed sprite: position, rotation, scale, flip and draw order. The
   build is used rather than the scene file because the scene's nested
   transforms are easy to misread (see docs/DECISIONS.md).
3. Animations: frame order and timing from the .anim files.
4. Music: WAV -> MP3 with ffmpeg. Font: copied.

Outputs (all committed, so the game builds without Unity):
    client/public/art/atlas.png, atlas.json, title.jpg, ui/*.png
    client/public/audio/*.mp3
    client/public/fonts/PixelGame.otf
    client/src/render/art/manifest.generated.ts
"""

import json
import math
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
OUT_ART = REPO / "client" / "public" / "art"
OUT_AUDIO = REPO / "client" / "public" / "audio"
OUT_FONTS = REPO / "client" / "public" / "fonts"
OUT_MANIFEST = REPO / "client" / "src" / "render" / "art" / "manifest.generated.ts"

ANTS = {1: "brown", 2: "red", 3: "orange", 4: "grey"}

# frame name -> sprite path, relative to Assets/Sprites
SPRITES: dict[str, str] = {}
for n in ANTS:
    base = f"Ant_Sprite/Ant_{n}"
    for i in range(3):
        SPRITES[f"ant{n}_idle{i}"] = f"{base}/Idle/Ant_{n}_{i}.png"
        SPRITES[f"ant{n}_walk{i}"] = f"{base}/Walk/Walk_{i + 1}.png"
    jump = "Jump_Land" if n == 1 else "Land"
    SPRITES[f"ant{n}_float"] = f"{base}/Jump/Float.png"
    SPRITES[f"ant{n}_land1"] = f"{base}/Jump/{jump}_1.png"
    SPRITES[f"ant{n}_land2"] = f"{base}/Jump/{jump}_2.png"
    SPRITES[f"ant{n}_pour0"] = f"{base}/Pour/Pour_1.png"
    SPRITES[f"ant{n}_pour1"] = f"{base}/Pour/Pour_2.png"
    SPRITES[f"ant{n}_death"] = f"{base}/Death/Death.png"
for i in range(1, 7):
    SPRITES[f"leaf{i}"] = f"Items/Leaf_{i}.png"
for name in ["Drop_1", "splash_1", "splash_2", "splash_3", "Pump", "Side_1", "Vines", "Ground",
             "TopSide2", "TopSide3", "TopSide_Edge", "Background 2", "Sky"]:
    SPRITES[name] = f"Environment/{name}.png"
for name in ["Platform_large", "Platform_medium", "Platform_small"]:
    SPRITES[name] = f"Platforms/{name}.png"
for name in ["puddle_small", "puddle_full", "puddle_wave1", "puddle_wave2", "puddle_wave3", "puddle_wave4"]:
    SPRITES[name] = f"Puddle/{name}.png"
for kind, folder in [("grey", "Grey_Rain"), ("white", "White_Rest")]:
    for i in range(1, 5):
        SPRITES[f"cloud_{kind}{i}"] = f"Clouds/{folder}/cloud_{i}.png"
for i in range(0, 9):
    SPRITES[f"counter{i}"] = f"HUD/Water_Bar/{i}.png"
SPRITES["counter_full"] = "HUD/Water_Bar/red.png"
for i in range(1, 7):
    SPRITES[f"air{i}"] = f"HUD/Air_Bar/bar_{i}.png"
SPRITES["air_full"] = "HUD/Air_Bar/bar_full.png"
SPRITES["air_empty"] = "HUD/Air_Bar/bar_empty.png"
SPRITES["flooded"] = "UI/Flooded!.png"

# HUD art is smooth vector-style, not pixel art: just cap its size.
MAX_SIZE = {"counter": 96, "air": 64, "flooded": 268}
# The HUD sprites lived on a Unity UI canvas, where their pixels-per-unit
# setting meant nothing. Give them a size in world units instead (the full,
# uncropped image across its longest side).
WORLD_SIZE = {"counter": 0.36, "air": 0.42}

# Sprites in the built scene we don't draw: black squares that masked the
# area outside the walls (the port crops its view instead).
SKIP_IN_LEVEL = {"Square"}

SORTING_LAYERS = {-778867369: 1, -1430953701: 2, -966693123: 3}  # Background, Midground, Foreground


# Unity's sprite "alignment" setting: where the pivot is. Only 9 (Custom) uses
# the stored spritePivot; with any other setting Unity ignores it, and a
# stale value can be left behind (the brown ant's idle frames have one).
ALIGNMENT_PIVOTS = {
    0: (0.5, 0.5), 1: (0, 1), 2: (0.5, 1), 3: (1, 1), 4: (0, 0.5),
    5: (1, 0.5), 6: (0, 0), 7: (0.5, 0), 8: (1, 0),
}


def read_meta(png: Path) -> dict:
    text = png.with_name(png.name + ".meta").read_text(encoding="utf-8")
    ppu = float(re.search(r"spritePixelsToUnits: (\S+)", text).group(1))
    alignment = int(re.search(r"^  alignment: (\d+)", text, re.M).group(1))
    if alignment == 9:
        stored = re.search(r"spritePivot: \{x: (\S+), y: (\S+)\}", text)
        pivot = (float(stored.group(1)), float(stored.group(2)))
    else:
        pivot = ALIGNMENT_PIVOTS[alignment]
    return {"ppu": ppu, "pivot": pivot}


def block_size(img: Image.Image) -> int:
    """
    The size of one art pixel in image pixels (8 for most of the originals).
    A size counts if shrinking and re-growing the image changes at most 2% of
    its pixels: a few sprites have soft edges or sizes that aren't a multiple
    of the block, so an exact match would miss them.
    """
    for k in (8, 6, 4, 3, 2):
        w, h = (img.width // k) * k, (img.height // k) * k
        if w == 0 or h == 0:
            continue
        region = img.crop((0, 0, w, h))
        regrown = region.resize((w // k, h // k), Image.NEAREST).resize((w, h), Image.NEAREST)
        a, b = region.tobytes(), regrown.tobytes()
        differing = sum(a[i:i + 4] != b[i:i + 4] for i in range(0, len(a), 4))
        if differing <= 0.02 * w * h:
            return k
    return 1


def load_sprite(name: str, path: Path) -> dict:
    """Returns the trimmed, native-size image, its anchor (0..1, Pixi style) and pixels per unit."""
    meta = read_meta(path)
    img = Image.open(path).convert("RGBA")
    # Unity pivots are fractions of the full sprite, measured from the bottom-left.
    pivot_x = meta["pivot"][0] * img.width
    pivot_y = (1 - meta["pivot"][1]) * img.height
    k = block_size(img)
    ppu = meta["ppu"]

    cap = next((v for prefix, v in MAX_SIZE.items() if name.startswith(prefix)), None)
    if k > 1:
        # Pad to whole blocks, then shrink by exactly k: one image pixel per art pixel.
        padded = Image.new("RGBA", (math.ceil(img.width / k) * k, math.ceil(img.height / k) * k))
        padded.paste(img, (0, 0))
        img = padded.resize((padded.width // k, padded.height // k), Image.NEAREST)
        factor = 1 / k
    elif cap and max(img.size) > cap:
        factor = cap / max(img.size)
        img = img.resize((round(img.width * factor), round(img.height * factor)), Image.LANCZOS)
    else:
        factor = 1
    ppu *= factor
    pivot_x *= factor
    pivot_y *= factor
    world = next((v for prefix, v in WORLD_SIZE.items() if name.startswith(prefix)), None)
    if world:
        ppu = max(img.size) / world

    box = img.getbbox() or (0, 0, img.width, img.height)
    img = img.crop(box)
    return {
        "image": img,
        "anchor": (round((pivot_x - box[0]) / img.width, 4), round((pivot_y - box[1]) / img.height, 4)),
        "ppu": round(ppu, 4),
        "block": k,
    }


def pack(sprites: dict[str, dict], width: int = 1024) -> tuple[Image.Image, dict]:
    """Simple shelf packer: tallest first, left to right, 2 px gaps (extruded edges stop bleeding)."""
    pad = 2
    order = sorted(sprites, key=lambda n: -sprites[n]["image"].height)
    x = y = shelf = 0
    positions = {}
    for name in order:
        img = sprites[name]["image"]
        if x + img.width + pad > width:
            x, y, shelf = 0, y + shelf + pad, 0
        positions[name] = (x + 1, y + 1)
        x += img.width + pad
        shelf = max(shelf, img.height)
    height = 1 << math.ceil(math.log2(y + shelf + pad))
    atlas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    frames = {}
    for name, (px, py) in positions.items():
        img = sprites[name]["image"]
        # Extrude the edge pixels by 1 so linear filtering never samples a neighbour.
        atlas.paste(img.resize((img.width + 2, img.height + 2), Image.NEAREST), (px - 1, py - 1))
        atlas.paste(img, (px, py))
        frames[name] = {
            "frame": {"x": px, "y": py, "w": img.width, "h": img.height},
            "rotated": False,
            "trimmed": False,
            "spriteSourceSize": {"x": 0, "y": 0, "w": img.width, "h": img.height},
            "sourceSize": {"w": img.width, "h": img.height},
            "anchor": {"x": sprites[name]["anchor"][0], "y": sprites[name]["anchor"][1]},
        }
    return atlas, frames


def quat_multiply(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by,
            aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw,
            aw * bw - ax * bx - ay * by - az * bz)


def quat_rotate(q, v):
    """Rotates vector v by quaternion q."""
    x, y, z, w = q
    vx, vy, vz = v
    t = (2 * (y * vz - z * vy), 2 * (z * vx - x * vz), 2 * (x * vy - y * vx))
    return (vx + w * t[0] + (y * t[2] - z * t[1]),
            vy + w * t[1] + (z * t[0] - x * t[2]),
            vz + w * t[2] + (x * t[1] - y * t[0]))


def level_layout(project: Path) -> list[dict]:
    """Every sprite placed in the built Main scene, in world units (y up)."""
    import UnityPy  # only needed for this step

    # ignore_cleanup_errors: on Windows UnityPy keeps the files open.
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        with zipfile.ZipFile(project / "Build 2.5.zip") as z:
            for info in z.infolist():
                m = re.search(r"_Data/(level2|globalgamemanagers|sharedassets\d+\.assets)$", info.filename)
                if m:
                    (Path(tmp) / m.group(1)).write_bytes(z.read(info))
        env = UnityPy.load(tmp)
        level = next(f for n, f in env.files.items() if n.endswith("level2"))
        objects = list(level.objects.values()) if isinstance(level.objects, dict) else list(level.objects)
        transforms = {o.path_id: o.read() for o in objects if o.type.name in ("Transform", "RectTransform")}

        def world(tr):
            """
            World transform, with full 3D rotation maths. Unity artists often
            mirror a sprite by rotating it 180 degrees around the y axis rather
            than flipping it, and a mirrored parent mirrors its children's
            positions too, so only reading the z angle gets both wrong.
            Returns 2D position, rotation (radians), scale and whether it's mirrored.
            """
            chain = []
            while tr is not None:
                chain.append(tr)
                f = tr.m_Father
                tr = transforms.get(f.path_id) if f and f.path_id else None
            pos, rot, scale = (0.0, 0.0, 0.0), (0.0, 0.0, 0.0, 1.0), (1.0, 1.0, 1.0)
            for t in reversed(chain):
                p, q, s = t.m_LocalPosition, t.m_LocalRotation, t.m_LocalScale
                d = quat_rotate(rot, (p.x * scale[0], p.y * scale[1], p.z * scale[2]))
                pos = (pos[0] + d[0], pos[1] + d[1], pos[2] + d[2])
                rot = quat_multiply(rot, (q.x, q.y, q.z, q.w))
                scale = (scale[0] * s.x, scale[1] * s.y, scale[2] * s.z)
            # Project the sprite's x and y axes onto the screen.
            ax = quat_rotate(rot, (scale[0], 0, 0))
            ay = quat_rotate(rot, (0, scale[1], 0))
            mirrored = ax[0] * ay[1] - ax[1] * ay[0] < 0
            if mirrored:
                ax = (-ax[0], -ax[1], -ax[2])
            angle = math.atan2(ax[1], ax[0])
            return pos[0], pos[1], angle, math.hypot(ax[0], ax[1]), math.hypot(ay[0], ay[1]), mirrored

        placed = []
        for o in objects:
            if o.type.name != "SpriteRenderer":
                continue
            r = o.read()
            go = r.m_GameObject.read()
            if not go.m_IsActive or not r.m_Enabled or not r.m_Sprite.path_id:
                continue
            sprite = r.m_Sprite.read().m_Name
            sprite = "Sky" if sprite == "Sky_0" else sprite
            if sprite in SKIP_IN_LEVEL:
                continue
            tr = next(transforms[c.component.path_id] for c in go.m_Component if c.component.path_id in transforms)
            x, y, rot, sx, sy, mirrored = world(tr)
            placed.append({
                "frame": sprite,
                "x": round(x, 4), "y": round(y, 4),
                "rotation": round(math.degrees(rot), 2),
                "scaleX": round(sx, 4), "scaleY": round(sy, 4),
                "flipX": bool(r.m_FlipX) != mirrored,
                "layer": SORTING_LAYERS.get(r.m_SortingLayerID, 0),
                "order": r.m_SortingOrder,
                "name": go.m_Name,
            })
        placed.sort(key=lambda p: (p["layer"], p["order"]))
        return placed


def hold_point(project: Path) -> dict:
    """Where the ant's hand (the HoldPoint) is, relative to the ant sprite's pivot, art facing left."""
    ant = (project / "Assets" / "Resources" / "Ants" / "Ant_Red.prefab").read_text(encoding="utf-8")
    m = re.search(r"m_Name: HoldPoint.*?m_LocalPosition: \{x: (\S+), y: (\S+),", ant, re.S)
    return {"x": float(m.group(1)), "y": float(m.group(2))}


def leaf_holds(project: Path) -> dict:
    """Each leaf's offset from the hand (in the hand's own space) and its scale, from the prefabs."""
    holds = {}
    for n in range(1, 7):
        leaf = (project / "Assets" / "Resources" / "Items" / f"Leaf_{n}.prefab").read_text(encoding="utf-8")
        p = re.search(r"m_LocalPosition: \{x: (\S+), y: (\S+),", leaf)
        s = re.search(r"m_LocalScale: \{x: (\S+),", leaf)
        holds[n] = {"x": float(p.group(1)), "y": float(p.group(2)), "scale": float(s.group(1))}
    return holds


def pour_keys(project: Path) -> list:
    """
    The pour animation also moves and turns the hand (and so the item). Its
    keyframes, from the clip (the same in all four ants' clips): time, hand
    position and angle in degrees (counter-clockwise, art facing left).
    """
    clip = (project / "Assets" / "Sprites" / "Ant_Sprite" / "Ant_1" / "Pour.anim").read_text(encoding="utf-8")
    euler = clip[clip.index("m_EulerCurves:"):clip.index("m_PositionCurves:")]
    position = clip[clip.index("m_PositionCurves:"):clip.index("m_ScaleCurves:")]
    key = r"time: (\S+)\s+value: \{x: (\S+), y: (\S+), z: (\S+)\}"
    angles = re.findall(key, euler)
    places = re.findall(key, position)
    return [{"t": round(float(a[0]), 4), "x": float(p[1]), "y": float(p[2]), "angle": float(a[3])}
            for a, p in zip(angles, places)]


def animations() -> dict:
    """Frame order and timing, from the original .anim files (Ant_1 stands for all four)."""
    return {
        # Idle: 0,1,2,1 at 3 frames per second (keys every 1/3 s), looping.
        "idle": {"frames": ["idle0", "idle1", "idle2", "idle1"], "fps": 3, "loop": True},
        # Walk: 1,2,3,2 at 8.33 fps (keys every 0.12 s), looping.
        "walk": {"frames": ["walk0", "walk1", "walk2", "walk1"], "fps": 1 / 0.12, "loop": True},
        # Jump: crouch, push off, then float (the landing frame is used on landing).
        "jump": {"frames": ["land2", "land1", "float"], "fps": 12, "loop": False},
        "pour": {"frames": ["pour0", "pour1", "pour0"], "fps": 3, "loop": False},
        # Waves on the water surface: 4,3,2,3 every 0.5 s.
        "waves": {"frames": ["puddle_wave4", "puddle_wave3", "puddle_wave2", "puddle_wave3"], "fps": 2, "loop": True},
        "splash": {"frames": ["splash_1", "splash_2", "splash_3"], "fps": 6, "loop": False},
    }


def main() -> None:
    project = Path(sys.argv[1])
    sprites_dir = project / "Assets" / "Sprites"
    OUT_ART.mkdir(parents=True, exist_ok=True)
    OUT_AUDIO.mkdir(parents=True, exist_ok=True)
    OUT_FONTS.mkdir(parents=True, exist_ok=True)
    OUT_MANIFEST.parent.mkdir(parents=True, exist_ok=True)

    sprites = {name: load_sprite(name, sprites_dir / rel) for name, rel in SPRITES.items()}
    atlas, frames = pack(sprites)
    atlas.save(OUT_ART / "atlas.png", optimize=True)
    sheet = {"frames": frames, "meta": {"image": "atlas.png", "format": "RGBA8888", "size": {"w": atlas.width, "h": atlas.height}, "scale": "1"}}
    (OUT_ART / "atlas.json").write_text(json.dumps(sheet, indent=1) + "\n", encoding="utf-8", newline="\n")
    print(f"atlas {atlas.size}, {len(frames)} frames")

    # Standalone images for the HTML screens (the lobby's ant picker, the game-over panel).
    (OUT_ART / "ui").mkdir(exist_ok=True)
    for n in ANTS:
        sprites[f"ant{n}_idle0"]["image"].save(OUT_ART / "ui" / f"ant{n}.png", optimize=True)
    for n in range(1, 7):
        sprites[f"leaf{n}"]["image"].save(OUT_ART / "ui" / f"leaf{n}.png", optimize=True)
    sprites["flooded"]["image"].save(OUT_ART / "ui" / "flooded.png", optimize=True)

    title = Image.open(sprites_dir / "Flood This!!.png").convert("RGB")
    title.thumbnail((720, 1280), Image.LANCZOS)
    title.save(OUT_ART / "title.jpg", quality=85, optimize=True)

    layout = level_layout(project)
    print(f"level: {len(layout)} placed sprites")

    for wav, mp3 in [("BM0", "calm"), ("BM25", "tense"), ("BM45", "danger")]:
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(project / "Assets" / "Music" / f"{wav}.wav"),
                        "-codec:a", "libmp3lame", "-b:a", "128k", str(OUT_AUDIO / f"{mp3}.mp3")], check=True)
    shutil.copyfile(project / "Assets" / "Fonts" / "PixelGame-R9AZe.otf", OUT_FONTS / "PixelGame.otf")

    ppu = {name: s["ppu"] for name, s in sprites.items()}
    manifest = f"""// Generated by tools/export-art/export.py from the original Unity project.
// Don't edit by hand: re-run the exporter instead.

/** Pixels per world unit of each atlas frame (the originals vary from sprite to sprite). */
export const FRAME_PPU: Record<string, number> = {json.dumps(ppu, indent=2)};

/** A sprite placed in the original's Main scene. World units, y up, rotation in degrees. */
export interface PlacedSprite {{
  frame: string;
  x: number;
  y: number;
  rotation: number;
  scaleX: number;
  scaleY: number;
  flipX: boolean;
  /** 1 Background, 2 Midground, 3 Foreground: Unity's sorting layers, back to front. */
  layer: number;
  order: number;
  name: string;
}}

export const LEVEL_SPRITES: PlacedSprite[] = {json.dumps(layout, indent=2)};

export interface ArtAnimation {{
  frames: string[];
  fps: number;
  loop: boolean;
}}

/** The ant's hand (HoldPoint): offset from the ant sprite's pivot, world units, art facing left. */
export const HOLD_POINT = {json.dumps(hold_point(project))};

/** Each leaf (1-6): its offset from the hand, in the hand's own space, and its scale in the hand. */
export const LEAF_HOLDS: Record<number, {{ x: number; y: number; scale: number }}> = {json.dumps(leaf_holds(project), indent=2)};

/** The pour animation's hand keyframes: seconds, hand offset from the pivot, angle (degrees, CCW). */
export const POUR_HAND_KEYS: {{ t: number; x: number; y: number; angle: number }}[] = {json.dumps(pour_keys(project), indent=2)};

/** Size (texture pixels) and anchor of each frame, for composing art in HTML (the lobby picker). */
export const FRAME_BOXES: Record<string, {{ w: number; h: number; ax: number; ay: number }}> = {json.dumps({n: {"w": f["frame"]["w"], "h": f["frame"]["h"], "ax": f["anchor"]["x"], "ay": f["anchor"]["y"]} for n, f in frames.items() if n.startswith("leaf") or n.endswith("_idle0")}, indent=2)};

/** Ant frame names are prefixed with the ant (e.g. "ant2_" + "walk1"). */
export const ANIMATIONS: Record<string, ArtAnimation> = {json.dumps(animations(), indent=2)};
"""
    OUT_MANIFEST.write_text(manifest, encoding="utf-8", newline="\n")
    print("wrote", OUT_MANIFEST.relative_to(REPO))


if __name__ == "__main__":
    main()
