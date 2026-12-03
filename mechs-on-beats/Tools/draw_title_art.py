"""Title art for itch.io / press (developer 2026-12-03): "MECHS ON BEATS" drawn exactly like the main menu's title
(MenuBuilder.Title: bold Arial, cyan #00F0FF, a magenta #FF2BD6 drop shadow down-right, a soft cyan halo; navy #0B0A1F
ground). Writes docs/press/:
  title_stacked_650x500.png      MECHS / ON / BEATS, 650 x 500
  title_landscape_1600x500.png   one line, like the menu
and _transparent versions of both. Drawn at 4x and scaled down for clean edges."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "docs" / "press"
FONT = r"C:\Windows\Fonts\arialbd.ttf"
NAVY = (11, 10, 31, 255)
CYAN = (0, 240, 255, 255)
MAGENTA = (255, 43, 214, 255)
HALO = (0, 240, 255, 89)  # 35% alpha, as in the menu
S = 4


def render(lines, size, font_px, line_gap, background):
    w, h = size[0] * S, size[1] * S
    img = Image.new("RGBA", (w, h), NAVY if background else (0, 0, 0, 0))
    font = ImageFont.truetype(FONT, font_px * S)
    # The menu's effects scale with the type: drop 5 px and halo 2 px at 104 px.
    k = font_px / 104.0
    drop = round(5 * k * S)
    halo = max(1, round(2 * k * S))
    d0 = ImageDraw.Draw(img)
    heights = [d0.textbbox((0, 0), ln, font=font)[3] - d0.textbbox((0, 0), ln, font=font)[1] for ln in lines]
    total = sum(heights) + line_gap * S * (len(lines) - 1)
    y = (h - total) / 2
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for ln, lh in zip(lines, heights):
        box = d.textbbox((0, 0), ln, font=font)
        x = (w - (box[2] - box[0])) / 2 - box[0]
        ty = y - box[1]
        d.text((x + drop, ty + drop), ln, font=font, fill=MAGENTA)          # magenta drop, down-right
        for dx, dy in ((halo, halo), (-halo, halo), (halo, -halo), (-halo, -halo)):
            d.text((x + dx, ty + dy), ln, font=font, fill=HALO)           # soft cyan halo
        d.text((x, ty), ln, font=font, fill=CYAN)
        y += lh + line_gap * S
    img = Image.alpha_composite(img, layer)
    return img.resize(size, Image.LANCZOS)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    stacked = (["MECHS", "ON", "BEATS"], (650, 500), 128, 22)
    landscape = (["MECHS ON BEATS"], (1600, 500), 150, 0)
    for name, (lines, size, px, gap) in (("title_stacked_650x500", stacked), ("title_landscape_1600x500", landscape)):
        render(lines, size, px, gap, True).save(OUT / f"{name}.png")
        render(lines, size, px, gap, False).save(OUT / f"{name}_transparent.png")
    print("wrote", OUT)
