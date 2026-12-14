"""Crop the developer's Sprite Cook backgrounds to their usable band and grade them toward the street skyline's look:
dark navy fill, glowing lines and lights kept bright. Writes graded copies + a before/after preview.
Usage: python grade_backdrops.py <sourcepacks dir> <out dir>"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

src, out = Path(sys.argv[1]), Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)
NAVY = np.array([11, 10, 31], dtype=np.float32) / 255.0  # #0B0A1F

JOBS = {
    # name: (crop top, crop bottom, black point percentile, gamma, glow boost)
    "factory": (160, 840, 55, 1.9, 1.35),
    "foundry": (245, 775, 66, 2.1, 1.45),
}

def grade(img, black_pct, gamma, boost):
    a = np.asarray(img.convert("RGB"), dtype=np.float32) / 255.0
    lum = a.mean(axis=2)
    black = np.percentile(lum, black_pct)          # most of the fill falls below this
    white = np.percentile(lum, 99.7)
    t = np.clip((lum - black) / max(white - black, 1e-3), 0, 1) ** gamma  # 0 = fill, 1 = brightest lines
    # Keep each pixel's hue/saturation, rescale its brightness to the graded value; push the fill toward navy.
    chroma = a / np.maximum(lum[..., None], 1e-3)
    bright = np.clip(chroma * (t[..., None] * boost), 0, 1)
    graded = NAVY * (1 - t[..., None]) + bright
    return Image.fromarray((np.clip(graded, 0, 1) * 255).astype(np.uint8))

for name, (top, bottom, pct, gamma, boost) in JOBS.items():
    img = Image.open(src / f"{name}.png").convert("RGB")
    cropped = img.crop((0, top, img.width, bottom))
    graded = grade(cropped, pct, gamma, boost)
    graded.save(out / f"bg_{name}.png")
    lum_before = np.asarray(cropped.convert("L"), dtype=np.float32)
    lum_after = np.asarray(graded.convert("L"), dtype=np.float32)
    print(f"{name}: {cropped.size}, brightness {lum_before.mean():.0f} -> {lum_after.mean():.0f}, "
          f"contrast {lum_before.std():.0f} -> {lum_after.std():.0f}")
    # Preview: before above after.
    prev = Image.new("RGB", (cropped.width, cropped.height * 2 + 8), (0, 0, 0))
    prev.paste(cropped, (0, 0))
    prev.paste(graded, (0, cropped.height + 8))
    prev.save(out / f"preview_{name}.png")
