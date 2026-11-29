"""The photo board's painted face (docs/living-street.md §4.6, docs/living-street-green.md): a lantern parade on a Halloween
evening, painted on the Green's face-in-hole board. Plain Python with Pillow (no Blender), all original and made by code:

    python3 tools/blender/env/photo_board_paint.py <out.png> [width=2048]

The image covers the board's front from x -1.4 to 1.4 m and from the ground (z 0) to 2.12 m (its cut-out top), so green.py
maps it by the board's own coordinates. Three children of the parade wear costumes from the crowd's allowed themes (a black
cat, a paper-crown queen, a bumblebee; living-street §3.4 rule 6 and §7), each with a face hole for a child's own face, and
each holds a paper lantern on a pole in an allowed shape (a leaf, a round lantern, a cat; never a bat, moon, star or
pumpkin, D35). Behind them: the street's lit houses on a far hill, a line of tiny lantern-carriers, paper clouds, and a
festoon of paper lanterns along the top. No moon, no stars, no owl, fox, moth or bell, no silver, no words.
"""
import math
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

W_M, H_M = 2.8, 2.12  # metres covered (board x -1.4..1.4, z 0..2.12)
HOLES = [(-0.78, 1.04), (0.0, 1.32), (0.78, 1.04)]  # GreenLayout.FaceHoles
HOLE_R = 0.13

INK = (30, 26, 38)
BONE = (244, 230, 200)
ORANGE = (238, 127, 45)
CANDY = (246, 211, 101)
PLUM = (122, 62, 110)
PURPLE = (91, 58, 122)
NIGHT = (42, 37, 80)
GREEN = (141, 191, 63)
HAZE = (176, 104, 140)


def lerp(a, b, t):
    return tuple(int(round(x + (y - x) * t)) for x, y in zip(a, b))


class Canvas:
    def __init__(self, width):
        self.s = width / W_M  # pixels per metre
        self.w, self.h = width, int(round(H_M * self.s))
        self.img = Image.new("RGB", (self.w, self.h), NIGHT)
        self.d = ImageDraw.Draw(self.img)

    dz = 0.0  # a figure drawn for its usual hole height is lifted by this to its hole

    def p(self, x, z):
        return ((x + W_M / 2) * self.s, (H_M - z - self.dz) * self.s)

    def poly(self, pts, fill, outline=None, width=0):
        self.d.polygon([self.p(x, z) for x, z in pts], fill=fill, outline=outline, width=int(width * self.s) if width else 0)

    def line(self, pts, fill, width):
        self.d.line([self.p(x, z) for x, z in pts], fill=fill, width=max(1, int(width * self.s)), joint="curve")

    def ellipse(self, x, z, rx, rz, fill, outline=None, width=0):
        a, b = self.p(x - rx, z + rz), self.p(x + rx, z - rz)
        self.d.ellipse([a, b], fill=fill, outline=outline, width=int(width * self.s) if width else 0)

    def circle(self, x, z, r, fill, outline=None, width=0):
        self.ellipse(x, z, r, r, fill, outline, width)


def blob(cx, cz, rx, rz, n=40, wobble=0.0, seed=0):
    rng = random.Random(seed)
    k = [rng.uniform(0, 2 * math.pi) for _ in range(3)]
    out = []
    for i in range(n):
        a = 2 * math.pi * i / n
        f = 1 + wobble * (math.sin(3 * a + k[0]) * 0.5 + math.sin(5 * a + k[1]) * 0.3 + math.sin(7 * a + k[2]) * 0.2)
        out.append((cx + math.cos(a) * rx * f, cz + math.sin(a) * rz * f))
    return out


def sky(c):
    """Graded evening sky in soft horizontal brush bands, with paper grain."""
    rng = random.Random(7)
    top, mid, low = NIGHT, PURPLE, HAZE
    for row in range(c.h):
        z = H_M - row / c.s
        t = max(0.0, min(1.0, (z - 0.85) / (H_M - 0.85)))
        col = lerp(low, mid, min(1.0, t * 1.8)) if t < 0.55 else lerp(mid, top, (t - 0.55) / 0.45)
        c.d.line([(0, row), (c.w, row)], fill=col)
    for k in range(260):  # brush strokes
        z = rng.uniform(0.9, H_M)
        x = rng.uniform(-1.5, 1.5)
        length = rng.uniform(0.15, 0.5)
        base = c.img.getpixel((int(min(c.w - 1, max(0, c.p(x, z)[0]))), int(min(c.h - 1, max(0, c.p(x, z)[1])))))
        col = lerp(base, (255, 255, 255) if k % 3 else INK, rng.uniform(0.03, 0.07))
        c.line([(x, z), (x + length, z + rng.uniform(-0.01, 0.01))], col, rng.uniform(0.008, 0.02))


def clouds(c):
    for (x, z, rx, rz, seed) in ((-0.95, 1.62, 0.32, 0.09, 1), (0.42, 1.75, 0.38, 0.1, 2), (1.15, 1.45, 0.24, 0.07, 3)):
        c.poly(blob(x, z, rx * 1.04, rz * 1.15, wobble=0.18, seed=seed), lerp(PURPLE, BONE, 0.35))
        c.poly(blob(x, z - 0.012, rx, rz, wobble=0.18, seed=seed), lerp(PURPLE, BONE, 0.16))


def far_hill(c):
    """The street on a far hill: house shapes with lit windows, and a line of tiny lantern-carriers."""
    pts = [(-1.5, 0.55)] + [(x / 20.0, 0.92 + 0.07 * math.sin(x / 20.0 * 2.3 + 0.6) + 0.04 * math.sin(x / 20.0 * 5.1)) for x in range(-30, 31)] + [(1.5, 0.55)]
    c.poly(pts, lerp(NIGHT, PURPLE, 0.25))
    rng = random.Random(11)
    x = -1.32
    while x < 1.3:
        w = rng.uniform(0.09, 0.15)
        base = 0.9 + 0.07 * math.sin((x + w / 2) * 2.3 + 0.6) + 0.04 * math.sin((x + w / 2) * 5.1) - 0.02
        h = rng.uniform(0.07, 0.12)
        wall = lerp(NIGHT, PLUM, rng.uniform(0.2, 0.5))
        c.poly([(x, base), (x + w, base), (x + w, base + h), (x, base + h)], wall)
        c.poly([(x - 0.01, base + h), (x + w + 0.01, base + h), (x + w / 2, base + h + rng.uniform(0.04, 0.07))], lerp(NIGHT, INK, 0.4))
        for k in range(rng.randint(1, 2)):
            wx = x + w * (0.3 + 0.4 * k)
            c.poly([(wx - 0.012, base + h * 0.35), (wx + 0.012, base + h * 0.35), (wx + 0.012, base + h * 0.7), (wx - 0.012, base + h * 0.7)],
                   lerp(CANDY, ORANGE, rng.uniform(0, 0.4)))
        x += w + rng.uniform(0.04, 0.12)
    # the near meadow's edge and the parade's line of little lanterns along a path
    c.poly([(-1.5, 0.0), (1.5, 0.0), (1.5, 0.62)] + [(x / 20.0, 0.66 + 0.05 * math.sin(x / 20.0 * 1.7 + 1.0)) for x in range(30, -31, -1)] + [(-1.5, 0.6)],
           lerp((43, 78, 70), NIGHT, 0.2))
    for k in range(16):
        x = -1.25 + k * 0.165
        z = 0.7 + 0.05 * math.sin(x * 1.7 + 1.0)
        c.line([(x, z - 0.01), (x, z + 0.045)], INK, 0.012)
        c.circle(x, z + 0.06, 0.011, INK)
        c.line([(x, z + 0.04), (x + 0.025, z + 0.07)], INK, 0.006)
        c.circle(x + 0.026, z + 0.06, 0.012, (ORANGE, CANDY, GREEN, (240, 160, 190))[k % 4])


def festoon(c):
    a, b, sag = (-1.36, 2.0), (1.36, 2.0), 0.2
    pts = []
    for i in range(41):
        t = i / 40
        pts.append((a[0] + (b[0] - a[0]) * t, a[1] - sag * 4 * t * (1 - t)))
    c.line(pts, INK, 0.008)
    for k in range(9):
        t = (k + 0.5) / 9
        x = a[0] + (b[0] - a[0]) * t
        z = a[1] - sag * 4 * t * (1 - t)
        col = (ORANGE, CANDY, PLUM, GREEN)[k % 4]
        c.line([(x, z), (x, z - 0.03)], INK, 0.006)
        c.ellipse(x, z - 0.085, 0.045, 0.055, lerp(col, BONE, 0.25), INK, 0.006)
        for dx in (-0.02, 0.0, 0.02):
            c.line([(x + dx, z - 0.035), (x + dx * 1.2, z - 0.135)], lerp(col, INK, 0.35), 0.004)
        c.poly([(x - 0.025, z - 0.14), (x + 0.025, z - 0.14), (x + 0.02, z - 0.155), (x - 0.02, z - 0.155)], INK)


def pole_lantern(c, x0, z0, x1, z1, shape, col):
    """A paper lantern on a stick from the hand (x0, z0) up to (x1, z1), its light glowing round it."""
    c.line([(x0, z0), (x1, z1)], (120, 78, 50), 0.018)
    gx, gz = c.p(x1, z1 - 0.12)
    r = 0.2 * c.s
    box = (int(gx - 2 * r), int(gz - 2 * r), int(gx + 2 * r), int(gz + 2 * r))
    glow = Image.new("RGBA", (box[2] - box[0], box[3] - box[1]), col + (0,))
    ImageDraw.Draw(glow).ellipse([r, r, 3 * r, 3 * r], fill=col + (120,))
    glow = glow.filter(ImageFilter.GaussianBlur(0.07 * c.s))
    patch = c.img.crop(box).convert("RGBA")
    c.img.paste(Image.alpha_composite(patch, glow).convert("RGB"), box[:2])
    c.line([(x1, z1), (x1, z1 - 0.05)], INK, 0.006)
    cx, cz = x1, z1 - 0.13
    light = lerp(col, BONE, 0.35)
    if shape == "leaf":
        # a rounded autumn leaf with a pointed tip, its midrib and veins (never a star's points)
        out = []
        for i in range(25):
            t = i / 24
            a = math.pi * t
            r = 0.075 * math.sin(a) * (1.0 - 0.25 * t)
            out.append((cx + r, cz - 0.1 + 0.21 * t + 0.01 * math.sin(a)))
        out += [(cx - x + cx, z) for x, z in reversed(out)][1:-1]
        c.poly(out, light, INK, 0.006)
        c.line([(cx, cz - 0.12), (cx, cz + 0.09)], lerp(col, INK, 0.45), 0.006)
        for k in range(3):
            zz = cz - 0.05 + k * 0.045
            for s2 in (-1, 1):
                c.line([(cx, zz), (cx + s2 * 0.045, zz + 0.03)], lerp(col, INK, 0.35), 0.004)
    elif shape == "cat":
        c.ellipse(cx, cz, 0.08, 0.07, light, INK, 0.006)
        c.poly([(cx - 0.075, cz + 0.02), (cx - 0.06, cz + 0.11), (cx - 0.02, cz + 0.06)], light, INK, 0.005)
        c.poly([(cx + 0.075, cz + 0.02), (cx + 0.06, cz + 0.11), (cx + 0.02, cz + 0.06)], light, INK, 0.005)
        for s in (-1, 1):
            c.ellipse(cx + s * 0.028, cz + 0.008, 0.01, 0.016, INK)
            c.line([(cx + s * 0.03, cz - 0.03), (cx + s * 0.1, cz - 0.02)], INK, 0.003)
        c.poly([(cx - 0.008, cz - 0.015), (cx + 0.008, cz - 0.015), (cx, cz - 0.025)], INK)
    else:
        c.ellipse(cx, cz, 0.075, 0.085, light, INK, 0.006)
        for dx in (-0.045, -0.015, 0.015, 0.045):
            c.line([(cx + dx * 0.6, cz + 0.08), (cx + dx, cz), (cx + dx * 0.6, cz - 0.08)], lerp(col, INK, 0.3), 0.004)
        c.poly([(cx - 0.04, cz + 0.085), (cx + 0.04, cz + 0.085), (cx + 0.035, cz + 0.1), (cx - 0.035, cz + 0.1)], INK)
        c.poly([(cx - 0.04, cz - 0.085), (cx + 0.04, cz - 0.085), (cx + 0.035, cz - 0.1), (cx - 0.035, cz - 0.1)], INK)


def figure_cat(c, x, hz):
    """A child in a black-cat costume: ears and a headband over the hole, painted whiskers, a white tummy, a curly tail."""
    body = (36, 32, 46)
    c.poly(blob(x + 0.2, 0.34, 0.12, 0.05, wobble=0.1, seed=5), body)  # tail base
    c.line([(x + 0.16, 0.36), (x + 0.3, 0.42), (x + 0.33, 0.55), (x + 0.27, 0.62), (x + 0.22, 0.58)], body, 0.035)
    c.poly([(x - 0.17, 0.32), (x + 0.17, 0.32), (x + 0.15, 0.72), (x + 0.1, 0.78), (x - 0.1, 0.78), (x - 0.15, 0.72)], body)
    c.poly(blob(x, 0.5, 0.075, 0.13, wobble=0.05, seed=6), BONE)
    for s in (-1, 1):  # legs with orange striped socks, shoes
        lx = x + s * 0.07
        c.poly([(lx - 0.045, 0.08), (lx + 0.045, 0.08), (lx + 0.045, 0.33), (lx - 0.045, 0.33)], body)
        for k in range(3):
            c.poly([(lx - 0.046, 0.1 + k * 0.05), (lx + 0.046, 0.1 + k * 0.05), (lx + 0.046, 0.125 + k * 0.05), (lx - 0.046, 0.125 + k * 0.05)], ORANGE)
        c.ellipse(lx + s * 0.015, 0.065, 0.06, 0.03, INK)
    c.ellipse(x, hz, HOLE_R + 0.06, HOLE_R + 0.05, body)  # the hood round the face
    for s in (-1, 1):  # ears
        c.poly([(x + s * 0.06, hz + HOLE_R + 0.02), (x + s * 0.17, hz + HOLE_R + 0.17), (x + s * 0.18, hz + HOLE_R - 0.01)], body)
        c.poly([(x + s * 0.09, hz + HOLE_R + 0.02), (x + s * 0.16, hz + HOLE_R + 0.12), (x + s * 0.16, hz + HOLE_R + 0.0)], (230, 150, 170))
        for k in range(3):  # whiskers beside the face
            c.line([(x + s * (HOLE_R + 0.02), hz - 0.02 + k * 0.02), (x + s * (HOLE_R + 0.13), hz - 0.04 + k * 0.035)], BONE, 0.005)
    # the arm up to the lantern pole
    c.line([(x - 0.13, 0.7), (x - 0.24, 0.62), (x - 0.27, 0.72)], body, 0.05)
    c.circle(x - 0.27, 0.73, 0.03, BONE)
    pole_lantern(c, x - 0.27, 0.6, x - 0.36, 1.42, "leaf", CANDY)


def figure_queen(c, x, hz):
    """A grown-up or older child as a paper-crown queen: a crown over the hole, a plum robe with bone trim."""
    robe = PLUM
    c.poly([(x - 0.3, 0.06), (x + 0.3, 0.06), (x + 0.2, 0.75), (x + 0.12, 1.0), (x - 0.12, 1.0), (x - 0.2, 0.75)], robe)
    for k in range(14):  # bone trim dots down the front and along the hem
        c.circle(x - 0.29 + k * 0.045, 0.085, 0.012, BONE)
    c.poly([(x - 0.035, 0.08), (x + 0.035, 0.08), (x + 0.03, 0.98), (x - 0.03, 0.98)], lerp(robe, BONE, 0.7))
    c.ellipse(x, 1.02, 0.2, 0.06, BONE)  # the collar
    for k in range(5):
        c.circle(x - 0.16 + k * 0.08, 1.0, 0.012, PLUM)
    c.ellipse(x, hz, HOLE_R + 0.05, HOLE_R + 0.04, lerp(robe, INK, 0.25))
    # the paper crown: triangular points, painted jewels (round), a band
    top = hz + HOLE_R + 0.02
    pts = [(x - 0.15, top), (x + 0.15, top)]
    crown = [(x - 0.16, top - 0.01), (x + 0.16, top - 0.01), (x + 0.17, top + 0.06)]
    for k in range(5, -1, -1):
        px = x - 0.17 + k * 0.068
        crown += [(px, top + 0.06), (px - 0.034, top + 0.15)] if k > 0 else [(px, top + 0.06)]
    c.poly(crown, CANDY, lerp(CANDY, INK, 0.5), 0.005)
    for k, col in enumerate((ORANGE, GREEN, ORANGE)):
        c.circle(x - 0.08 + k * 0.08, top + 0.03, 0.017, col)
    del pts
    # the arm holding a round lantern high on a pole
    c.line([(x + 0.14, 0.88), (x + 0.28, 0.82), (x + 0.33, 0.92)], robe, 0.06)
    c.circle(x + 0.33, 0.93, 0.03, BONE)
    pole_lantern(c, x + 0.33, 0.78, x + 0.44, 1.78, "round", ORANGE)


def figure_bee(c, x, hz):
    """A child as a bumblebee: striped body, small round cream wings, antennae with pompoms over the hole."""
    for s in (-1, 1):  # wings behind
        c.ellipse(x + s * 0.2, 0.68, 0.1, 0.14, lerp(BONE, CANDY, 0.25), lerp(BONE, INK, 0.4), 0.005)
    c.poly(blob(x, 0.5, 0.17, 0.26, wobble=0.04, seed=8), CANDY)
    for k, z in enumerate((0.34, 0.46, 0.58)):
        c.poly([(x - 0.17, z), (x + 0.17, z), (x + 0.16, z + 0.055), (x - 0.16, z + 0.055)], INK)
    for s in (-1, 1):
        lx = x + s * 0.07
        c.poly([(lx - 0.04, 0.08), (lx + 0.04, 0.08), (lx + 0.04, 0.27), (lx - 0.04, 0.27)], INK)
        c.ellipse(lx + s * 0.015, 0.065, 0.06, 0.03, lerp(ORANGE, INK, 0.3))
    c.ellipse(x, hz, HOLE_R + 0.055, HOLE_R + 0.045, INK)
    for s in (-1, 1):  # antennae
        c.line([(x + s * 0.06, hz + HOLE_R + 0.02), (x + s * 0.11, hz + HOLE_R + 0.12), (x + s * 0.15, hz + HOLE_R + 0.16)], INK, 0.012)
        c.circle(x + s * 0.155, hz + HOLE_R + 0.17, 0.028, ORANGE)
    c.line([(x - 0.15, 0.62), (x - 0.24, 0.55), (x - 0.29, 0.64)], CANDY, 0.05)
    c.circle(x - 0.29, 0.65, 0.03, BONE)
    pole_lantern(c, x - 0.29, 0.52, x - 0.12, 1.5, "cat", ORANGE)


def meadow(c):
    rng = random.Random(21)
    c.poly([(-1.5, 0.0), (1.5, 0.0), (1.5, 0.28)] + [(x / 20.0, 0.3 + 0.03 * math.sin(x / 20.0 * 3.1)) for x in range(30, -31, -1)] + [(-1.5, 0.28)],
           (52, 96, 74))
    for k in range(90):  # grass tufts and fallen leaves
        x = rng.uniform(-1.38, 1.38)
        z = rng.uniform(0.03, 0.28)
        if k % 3 == 0:
            col = (ORANGE, (201, 68, 46), CANDY)[k % 3 // 1 % 3]
            r = 0.018
            c.poly([(x, z + r), (x + r, z), (x, z - r), (x - r, z)], col)
        else:
            col = lerp((52, 96, 74), (141, 191, 63), rng.uniform(0.2, 0.5))
            for dx in (-0.01, 0.0, 0.01):
                c.line([(x, z), (x + dx * 2, z + 0.04)], col, 0.004)


def frame(c):
    """A bone border with orange running stitches, and the face holes' bone rims."""
    t = 0.045
    for pts in ([(-1.4, 0.0), (1.4, 0.0), (1.4, t), (-1.4, t)], [(-1.4, 0.0), (-1.4 + t, 0.0), (-1.4 + t, 2.12), (-1.4, 2.12)],
                [(1.4 - t, 0.0), (1.4, 0.0), (1.4, 2.12), (1.4 - t, 2.12)]):
        c.poly(pts, BONE)
    for k in range(60):
        x = -1.37 + k * 0.047
        c.line([(x, 0.022), (x + 0.025, 0.022)], ORANGE, 0.007)
    for k in range(45):
        z = 0.06 + k * 0.047
        for x in (-1.378, 1.378):
            c.line([(x, z), (x, z + 0.025)], ORANGE, 0.007)
    for (hx, hz) in HOLES:
        c.circle(hx, hz, HOLE_R + 0.022, BONE)
        c.circle(hx, hz, HOLE_R + 0.004, INK)


def paper_grain(img, s):
    """Fine paper grain and soft brush mottling over everything."""
    from PIL import ImageChops
    w, h = img.size
    grain = Image.effect_noise((w // 3, h // 3), 40).resize((w, h), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1.0))
    grain = grain.point(lambda v: 200 + v * 55 // 255).convert("RGB")
    return Image.blend(img, ImageChops.multiply(img, grain), 0.6)


def paint(width=2048):
    c = Canvas(width * 2)
    sky(c)
    clouds(c)
    far_hill(c)
    festoon(c)
    meadow(c)
    # Each figure is drawn for a child's face at 0.92 m (the queen 1.2 m) and lifted to its hole (Pip's face is 0.94-1.16 m).
    for draw, (hx, hz), base in ((figure_cat, HOLES[0], 0.92), (figure_queen, HOLES[1], 1.2), (figure_bee, HOLES[2], 0.92)):
        c.dz = hz - base
        draw(c, hx, base)
    c.dz = 0.0
    frame(c)
    img = c.img.resize((width, int(round(width * H_M / W_M))), Image.LANCZOS)
    return paper_grain(img, c.s / 2)


if __name__ == "__main__":
    out = sys.argv[1]
    width = int(sys.argv[2]) if len(sys.argv) > 2 else 2048
    paint(width).save(out)
    print("photo board paint ->", out)
