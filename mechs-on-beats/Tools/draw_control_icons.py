"""Draws the control map's two icons (developer 2026-12-03: silhouettes, an obviously-Xbox gamepad, colour only on
the A/B/X/Y buttons). Light solid shapes for the dark menus; details are cut out in the menu's navy.
Writes Assets/_Project/Resources/ControlIcons/{keyboard,gamepad}.png (loaded at runtime by UI/ControlsOverlay).
Drawn at 4x and scaled down for smooth edges."""
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "Assets/_Project/Resources/ControlIcons"
INK = (233, 236, 246, 255)
CUT = (11, 10, 31, 255)  # the menu's navy, for details cut into the silhouette
S = 4


def keyboard():
    w, h = 256, 150
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    s = lambda v: int(round(v * S))
    d.line([(s(64), s(40)), (s(64), s(12)), (s(150), s(12))], fill=INK, width=s(8), joint="curve")
    d.rounded_rectangle([s(6), s(38), s(250), s(146)], radius=s(16), fill=INK)
    def key(x0, y0, x1, y1):
        d.rounded_rectangle([s(x0), s(y0), s(x1), s(y1)], radius=s(3), fill=CUT)
    for y in (54, 80):
        for i in range(9):
            x = 22 + i * 24
            key(x, y, x + 16, y + 16)
    key(22, 106, 38, 122)
    key(46, 106, 62, 122)
    key(70, 106, 182, 122)  # space bar
    key(190, 106, 206, 122)
    key(214, 106, 230, 122)
    return img.resize((w, h), Image.LANCZOS)


def gamepad():
    w, h = 256, 180
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    s = lambda v: int(round(v * S))
    # Xbox silhouette: a broad top with bumpers, two long grips sweeping down and out.
    d.rounded_rectangle([s(26), s(28), s(230), s(112)], radius=s(42), fill=INK)
    d.polygon([(s(40), s(80)), (s(96), s(100)), (s(80), s(160)), (s(30), s(168))], fill=INK)
    d.polygon([(s(216), s(80)), (s(160), s(100)), (s(176), s(160)), (s(226), s(168))], fill=INK)
    d.ellipse([s(6), s(100), s(76), s(176)], fill=INK)
    d.ellipse([s(180), s(100), s(250), s(176)], fill=INK)
    d.rounded_rectangle([s(70), s(100), s(186), s(126)], radius=s(12), fill=INK)
    # Bumpers
    d.rounded_rectangle([s(40), s(16), s(96), s(38)], radius=s(10), fill=INK)
    d.rounded_rectangle([s(160), s(16), s(216), s(38)], radius=s(10), fill=INK)
    # Left stick (top-left), d-pad (lower-left), right stick (lower-right): Xbox's offset layout.
    d.ellipse([s(50), s(52), s(86), s(88)], fill=CUT)
    d.ellipse([s(58), s(60), s(78), s(80)], fill=INK)
    d.rounded_rectangle([s(91), s(88), s(103), s(122)], radius=s(2), fill=CUT)
    d.rounded_rectangle([s(80), s(99), s(114), s(111)], radius=s(2), fill=CUT)
    d.ellipse([s(150), s(86), s(182), s(118)], fill=CUT)
    d.ellipse([s(157), s(93), s(175), s(111)], fill=INK)
    # Xbox button with its X, and the small View / Menu buttons either side.
    d.ellipse([s(116), s(36), s(140), s(60)], fill=CUT)
    d.line([(s(122), s(42)), (s(134), s(54))], fill=INK, width=s(3))
    d.line([(s(134), s(42)), (s(122), s(54))], fill=INK, width=s(3))
    d.ellipse([s(104), s(64), s(114), s(74)], fill=CUT)
    d.ellipse([s(142), s(64), s(152), s(74)], fill=CUT)
    # A / B / X / Y in their colours: Y top, B right, A bottom, X left.
    for (cx, cy), col in (((198, 50), (255, 210, 63)), ((215, 67), (255, 90, 90)),
                          ((198, 84), (91, 212, 91)), ((181, 67), (79, 163, 255))):
        d.ellipse([s(cx - 9), s(cy - 9), s(cx + 9), s(cy + 9)], fill=col)
    return img.resize((w, h), Image.LANCZOS)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    keyboard().save(OUT / "keyboard.png")
    # gamepad.png is the developer's own picture (2026-12-03); gamepad() is kept only as a fallback drawing.
    print("wrote", OUT)
