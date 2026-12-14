"""Draws Art/UI/StatusIcons/status_stunned.png: a five-pointed star in the same style as the other enemy status
icons (256 px, white fill, thick dark outline, transparent background; tinted per enemy in game).
Usage: python Tools/draw_status_star.py <output png>"""
import math
import sys
from PIL import Image, ImageDraw

SIZE, SCALE = 256, 4  # draw 4x and scale down for smooth edges
S = SIZE * SCALE
out = sys.argv[1]


def star(cx, cy, r_out, r_in, rotation=-90):
    pts = []
    for i in range(10):
        r = r_out if i % 2 == 0 else r_in
        a = math.radians(rotation + i * 36)
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
c = S / 2
outline = 22 * SCALE
pts = star(c, c + 6 * SCALE, 108 * SCALE, 46 * SCALE)
# An even dark stroke along every edge (round joints), then the white star on top covers its inner half.
d.line(pts + [pts[0], pts[1]], fill=(0, 0, 0, 255), width=outline, joint="curve")
for x, y in pts:
    r = outline / 2
    d.ellipse((x - r, y - r, x + r, y + r), fill=(0, 0, 0, 255))
d.polygon(pts, fill=(255, 255, 255, 255))
img = img.resize((SIZE, SIZE), Image.LANCZOS)
img.save(out)
print("wrote", out)
