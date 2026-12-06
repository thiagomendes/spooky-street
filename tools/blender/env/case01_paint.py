"""Case 01's painted paper (docs/case01-lantern.md §13, the seed): June's old drawing. Plain Python with Pillow (no
Blender), all original and made by code:

    python3 tools/blender/env/case01_paint.py drawing <out.png> [width=1024]

A child's crayon drawing on an old sheet folded in four (yellowed, foxed at the edges, the folds a little darker): five
young friends side by side in front of a lantern stall, each with a hand puppet, and in the top corner a careful copy of
the Lantern Lane Players' owl crest (a paper lantern whose flame is a round owl's eye, ringed by five stars; the same
emblem `env_lib.crest` builds). The friends are generic children (round heads, dot eyes, no faces anyone could be
matched to, no words): the seed shows that there were five of them, not who they are. The image covers the sheet from
x -0.15 to 0.15 m and z -0.11 to 0.11 m (`case01.DRAWING_W`, `DRAWING_H`), so `case01.drawing_material` maps it by the
sheet's own coordinates.
"""
import math
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

W_M, H_M = 0.30, 0.22

PAPER = (233, 214, 172)
FOX = (196, 160, 104)
INK = (46, 40, 58)
NIGHT = (58, 48, 112)
ORANGE = (232, 122, 40)
BONE = (246, 236, 210)
CANDY = (242, 196, 64)
PLUM = (138, 64, 116)
GREEN = (96, 150, 70)
BLUE = (70, 104, 190)
RED = (200, 70, 60)
BROWN = (120, 80, 50)


class Crayon:
    """Draws in metres (x right, z up, centre origin) with a waxy, streaky crayon."""

    def __init__(self, width, seed=3):
        self.s = width / W_M
        self.w, self.h = width, int(round(H_M * self.s))
        self.img = Image.new("RGB", (self.w, self.h), PAPER)
        self.rng = random.Random(seed)

    def p(self, x, z):
        return ((x + W_M / 2) * self.s, (H_M / 2 - z) * self.s)

    def _layer(self):
        return Image.new("L", (self.w, self.h), 0)

    def _apply(self, mask, rgb, strength=0.92):
        """Lay the colour through the mask, broken by the paper's tooth (wax skips the low spots)."""
        tooth = self.tooth.point(lambda v: 255 if v > 92 else int(v * 2.4))
        m = ImageChops.multiply(mask, tooth).point(lambda v: int(v * strength))
        self.img.paste(Image.new("RGB", self.img.size, rgb), (0, 0), m)

    def stroke(self, pts, rgb, width=0.0016, passes=2, wobble=0.0005):
        mask = self._layer()
        d = ImageDraw.Draw(mask)
        for _ in range(passes):
            j = [(x + self.rng.uniform(-wobble, wobble), z + self.rng.uniform(-wobble, wobble)) for x, z in pts]
            d.line([self.p(x, z) for x, z in j], fill=255, width=max(1, int(width * self.s)), joint="curve")
        self._apply(mask, rgb)

    def fill(self, pts, rgb, hatch=0.0011, angle=None, strength=0.85):
        """Scribbled fill: back-and-forth strokes at a slant, clipped to the shape (a child colours inside the lines,
        nearly)."""
        shape = self._layer()
        ImageDraw.Draw(shape).polygon([self.p(x, z) for x, z in pts], fill=255)
        shape = shape.filter(ImageFilter.MaxFilter(3))
        lines = self._layer()
        d = ImageDraw.Draw(lines)
        a = math.radians(self.rng.uniform(25, 40) if angle is None else angle)
        xs = [x for x, _ in pts]
        zs = [z for _, z in pts]
        cx, cz = (min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2
        reach = math.hypot(max(xs) - min(xs), max(zs) - min(zs))
        k = -reach / 2
        while k < reach / 2:
            ox, oz = -math.sin(a) * k, math.cos(a) * k
            p0 = (cx + ox - math.cos(a) * reach, cz + oz - math.sin(a) * reach)
            p1 = (cx + ox + math.cos(a) * reach, cz + oz + math.sin(a) * reach)
            d.line([self.p(*p0), self.p(*p1)], fill=255, width=max(1, int(hatch * self.s * 1.25)))
            k += hatch * self.rng.uniform(1.1, 1.7)
        self._apply(ImageChops.multiply(shape, lines), rgb, strength)

    def outline(self, pts, rgb, width=0.0014):
        self.stroke(pts + [pts[0]], rgb, width)


def circle(cx, cz, r, n=36, rz=None, wob=0.0, rng=None):
    rz = r if rz is None else rz
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n
        w = 1.0 + (rng.uniform(-wob, wob) if rng else 0.0)
        out.append((cx + r * w * math.cos(a), cz + rz * w * math.sin(a)))
    return out


def star(cx, cz, r, inner=0.45, turn=0.0):
    return [(cx + (r if i % 2 == 0 else r * inner) * math.sin(math.pi * i / 5 + turn),
             cz + (r if i % 2 == 0 else r * inner) * math.cos(math.pi * i / 5 + turn)) for i in range(10)]


def tooth(c):
    """The paper's grain as a grey map (bright = raised fibre the crayon catches)."""
    rng = random.Random(9)
    small = Image.new("L", (c.w // 3, c.h // 3))
    small.putdata([int(150 + rng.gauss(0, 50)) for _ in range(small.size[0] * small.size[1])])
    g = small.resize((c.w, c.h), Image.BILINEAR).filter(ImageFilter.GaussianBlur(0.8))
    fine = Image.new("L", (c.w, c.h))
    fine.putdata([int(128 + rng.gauss(0, 40)) for _ in range(c.w * c.h)])
    return ImageChops.add(g, fine, scale=1.0, offset=-128)


def stall(c):
    """A lantern stall behind the children: a striped awning on two poles, a counter, lanterns along the awning."""
    rng = c.rng
    top, under, left, right = 0.062, 0.04, -0.125, 0.06
    c.fill([(left - 0.006, under), (right + 0.006, under), (right - 0.004, top), (left + 0.004, top)], ORANGE, angle=80)
    for k in range(6):  # bone stripes, drawn by hand
        x0 = left + (right - left) * (k + 0.3) / 6.2
        c.fill([(x0, under), (x0 + 0.012, under), (x0 + 0.011, top), (x0 + 0.001, top)], BONE, angle=75, strength=0.95)
    scallop = []
    for k in range(9):
        x = left - 0.006 + (right - left + 0.012) * k / 8
        scallop += [(x, under), (x + (right - left + 0.012) / 16, under - 0.008)]
    c.stroke([(left - 0.006, under)] + scallop + [(right + 0.006, under), (right - 0.004, top), (left + 0.004, top), (left - 0.006, under)],
             INK, 0.0012)
    for x in (left + 0.002, right - 0.002):
        c.stroke([(x, under - 0.004), (x + rng.uniform(-0.001, 0.001), -0.045)], BROWN, 0.0022)
    c.fill([(left - 0.004, -0.012), (right + 0.004, -0.012), (right + 0.004, -0.045), (left - 0.004, -0.045)], PLUM, angle=10, strength=0.6)
    c.outline([(left - 0.004, -0.012), (right + 0.004, -0.012), (right + 0.004, -0.045), (left - 0.004, -0.045)], INK, 0.0011)
    for k, col in enumerate((CANDY, ORANGE, BONE, CANDY, ORANGE)):  # little lanterns hanging under the awning
        x = left + 0.012 + (right - left - 0.024) * k / 4
        z = under - 0.018 - 0.004 * math.sin(k * 1.7)
        c.stroke([(x, under - 0.006), (x, z + 0.008)], INK, 0.0008, passes=1)
        body = circle(x, z, 0.0055, 16, 0.0078)
        c.fill(body, col, angle=60)
        c.outline(body, INK, 0.0009)


def child(c, x, z, height, shirt, hair, puppet, puppet_left=True):
    """A crayon child: a round head with dot eyes and a smile, a triangle body, stick legs, one arm up with a puppet on
    its hand, the other reaching out sideways (to hold the next friend's hand)."""
    rng = c.rng
    head_r = height * 0.15
    hz = z + height - head_r
    body = [(x, hz - head_r * 1.05), (x + height * 0.2, z + height * 0.3), (x - height * 0.2, z + height * 0.3)]
    for s in (-1, 1):  # legs and shoes
        c.stroke([(x + s * height * 0.08, z + height * 0.3), (x + s * height * 0.1, z + 0.002)], INK, 0.0012)
        c.stroke([(x + s * height * 0.1, z + 0.002), (x + s * height * 0.15, z + 0.002)], INK, 0.0018)
    c.fill(body, shirt, angle=rng.uniform(20, 70))
    c.outline(body, INK, 0.0011)
    head = circle(x, hz, head_r, 24, wob=0.04, rng=rng)
    c.fill(head, (240, 196, 160), strength=0.55)
    c.outline(head, INK, 0.0011)
    c.fill([(x - head_r * 1.05, hz + head_r * 0.2)] + [(x + head_r * math.cos(a) * 1.05, hz + head_r * math.sin(a) * 1.05)
                                                       for a in [math.radians(d) for d in range(0, 181, 20)]], hair, angle=80)
    for s in (-1, 1):
        c.stroke([(x + s * head_r * 0.38, hz + head_r * 0.05), (x + s * head_r * 0.38 + 0.0003, hz + head_r * 0.05)], INK, 0.0018, passes=1)
    c.stroke([(x - head_r * 0.35, hz - head_r * 0.3), (x, hz - head_r * 0.5), (x + head_r * 0.35, hz - head_r * 0.3)], INK, 0.0009, passes=1)
    shoulder = (x, hz - head_r * 1.4)
    s = -1 if puppet_left else 1
    hand = (x + s * height * 0.28, hz + head_r * 0.6)
    c.stroke([shoulder, (x + s * height * 0.2, hz - head_r * 0.6), hand], INK, 0.0012)
    puppet(c, hand[0], hand[1], height * 0.22)
    return shoulder  # the free arm starts here (drawn by the caller, toward the next friend's hand)


def puppet_cat(c, x, z, s):
    pts = [(x - s * 0.4, z), (x + s * 0.4, z), (x + s * 0.4, z + s * 0.7), (x + s * 0.45, z + s * 1.05), (x + s * 0.18, z + s * 0.8),
           (x - s * 0.18, z + s * 0.8), (x - s * 0.45, z + s * 1.05), (x - s * 0.4, z + s * 0.7)]
    c.fill(pts, INK, strength=0.8)
    c.stroke([(x - s * 0.15, z + s * 0.5), (x - s * 0.1, z + s * 0.5)], CANDY, 0.0012, passes=1)
    c.stroke([(x + s * 0.1, z + s * 0.5), (x + s * 0.15, z + s * 0.5)], CANDY, 0.0012, passes=1)


def puppet_ghost(c, x, z, s):
    pts = [(x - s * 0.4, z), (x - s * 0.2, z + s * 0.1), (x, z), (x + s * 0.2, z + s * 0.1), (x + s * 0.4, z)] + \
          [(x + s * 0.4 * math.cos(a), z + s * 0.55 + s * 0.45 * math.sin(a)) for a in [math.radians(d) for d in range(0, 181, 20)]]
    c.fill(pts, BONE, strength=0.95)
    c.outline(pts, INK, 0.0009)
    for d in (-1, 1):
        c.stroke([(x + d * s * 0.14, z + s * 0.6), (x + d * s * 0.14, z + s * 0.62)], INK, 0.0016, passes=1)


def puppet_bird(c, x, z, s):
    body = circle(x, z + s * 0.5, s * 0.42, 18, s * 0.5)
    c.fill(body, RED)
    c.outline(body, INK, 0.0009)
    c.fill([(x + s * 0.35, z + s * 0.62), (x + s * 0.7, z + s * 0.55), (x + s * 0.35, z + s * 0.48)], CANDY)
    c.stroke([(x + s * 0.12, z + s * 0.7), (x + s * 0.14, z + s * 0.7)], INK, 0.0016, passes=1)


def puppet_frog(c, x, z, s):
    body = circle(x, z + s * 0.45, s * 0.48, 18, s * 0.42)
    c.fill(body, GREEN)
    c.outline(body, INK, 0.0009)
    for d in (-1, 1):
        eye = circle(x + d * s * 0.22, z + s * 0.85, s * 0.14, 10)
        c.fill(eye, BONE)
        c.outline(eye, INK, 0.0008)
    c.stroke([(x - s * 0.25, z + s * 0.35), (x, z + s * 0.25), (x + s * 0.25, z + s * 0.35)], INK, 0.0009, passes=1)


def puppet_dragon(c, x, z, s):
    pts = [(x - s * 0.35, z), (x + s * 0.35, z), (x + s * 0.4, z + s * 0.6), (x + s * 0.75, z + s * 0.7), (x + s * 0.7, z + s * 0.9),
           (x + s * 0.2, z + s * 1.0), (x, z + s * 1.2), (x - s * 0.15, z + s * 1.0), (x - s * 0.35, z + s * 1.1), (x - s * 0.4, z + s * 0.6)]
    c.fill(pts, PLUM)
    c.outline(pts, INK, 0.0009)
    c.stroke([(x + s * 0.3, z + s * 0.8), (x + s * 0.33, z + s * 0.8)], CANDY, 0.0016, passes=1)


def crest(c, cx, cz, r):
    """The Players' owl crest, copied by a careful child: the night disc with a bone rim, the orange lantern with bone
    outline, ribs and caps, its flame a round owl's eye, and the ring of five candy stars."""
    rng = c.rng
    disc = circle(cx, cz, r, 48, wob=0.015, rng=rng)
    c.fill(disc, NIGHT, angle=35, strength=0.92)
    c.fill(disc, NIGHT, angle=-50, strength=0.6)
    c.stroke(disc + [disc[0]], BONE, r * 0.12)
    c.outline(disc, INK, 0.0011)
    hw, hh, lz = 0.37 * r, 0.42 * r, cz - 0.04 * r
    body = [(cx + hw * math.copysign(abs(math.cos(a)) ** 0.75, math.cos(a)), lz + hh * math.copysign(abs(math.sin(a)) ** 0.75, math.sin(a)))
            for a in [2 * math.pi * k / 32 for k in range(32)]]
    c.fill(body, ORANGE, angle=30)
    c.outline(body, BONE, 0.0022)
    for s in (-1, 1):
        c.stroke([(cx - hw * 0.9, lz + s * hh * 0.58), (cx, lz + s * hh * 0.68), (cx + hw * 0.9, lz + s * hh * 0.58)], BONE, 0.0011, passes=1)
        cap = [(cx - 0.2 * r, lz + s * hh), (cx + 0.2 * r, lz + s * hh), (cx + 0.17 * r, lz + s * (hh + 0.09 * r)), (cx - 0.17 * r, lz + s * (hh + 0.09 * r))]
        c.fill(cap, BONE, angle=0)
    c.stroke([(cx + 0.1 * r * math.cos(a), lz + hh + 0.16 * r + 0.1 * r * math.sin(a)) for a in [math.radians(d) for d in range(-30, 211, 20)]], BONE, 0.0012)
    eye = circle(cx, lz, 0.25 * r, 24)
    c.fill(eye, BONE, strength=0.97)
    c.fill(circle(cx, lz, 0.18 * r, 18), INK, strength=0.95)
    c.fill(circle(cx, lz, 0.09 * r, 12), CANDY, strength=0.97)
    c.fill(circle(cx + 0.08 * r, lz + 0.08 * r, 0.035 * r, 8), BONE)
    for k in range(5):
        a = math.radians(54 + 72 * k)
        sx, sz = cx + 0.68 * r * math.cos(a), cz + 0.68 * r * math.sin(a)
        pts = star(sx, sz, 0.14 * r, turn=rng.uniform(-0.15, 0.15))
        c.fill(pts, CANDY, strength=0.97)
        c.outline(pts, ORANGE, 0.0007)


def ground(c):
    c.stroke([(-0.14, -0.072), (-0.05, -0.07), (0.05, -0.074), (0.14, -0.071)], GREEN, 0.0018)
    for k in range(30):
        x = -0.14 + 0.28 * k / 29 + c.rng.uniform(-0.002, 0.002)
        c.stroke([(x, -0.072), (x + c.rng.uniform(-0.002, 0.002), -0.064 - 0.003 * c.rng.random())], GREEN, 0.0008, passes=1)
    for k in range(5):  # a sky of crayon stars along the top, as children draw them
        x, z = -0.13 + 0.035 * k + c.rng.uniform(-0.005, 0.005), 0.088 + c.rng.uniform(-0.006, 0.006)
        if x < 0.02:
            pts = star(x, z, 0.0045, 0.42, c.rng.uniform(-0.3, 0.3))
            c.outline(pts, CANDY, 0.0008)


def age(c):
    """Old paper: a warm vignette and foxing at the edges, the two folds a little darker, a soft wear on the crease."""
    img = c.img
    w, h = c.w, c.h
    rng = random.Random(17)
    vig = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(vig)
    for k in range(40):
        t = k / 40
        d.rectangle([t * w * 0.08, t * h * 0.08, w - t * w * 0.08, h - t * h * 0.08], outline=int(110 * (1 - t) ** 2), width=int(w * 0.0025) + 1)
    for _ in range(26):  # foxing spots near the edges
        ex = rng.choice((rng.uniform(0, 0.12), rng.uniform(0.88, 1.0), rng.uniform(0, 1)))
        ez = rng.uniform(0, 1) if ex < 0.12 or ex > 0.88 else rng.choice((rng.uniform(0, 0.1), rng.uniform(0.9, 1)))
        r = rng.uniform(0.004, 0.014) * w
        d.ellipse([ex * w - r, ez * h - r, ex * w + r, ez * h + r], fill=rng.randint(40, 90))
    for x0, y0, x1, y1 in ((w / 2, 0, w / 2, h), (0, h / 2, w, h / 2)):  # the folds
        d.line([(x0, y0), (x1, y1)], fill=120, width=max(2, int(w * 0.004)))
    vig = vig.filter(ImageFilter.GaussianBlur(w * 0.006))
    img.paste(Image.new("RGB", img.size, FOX), (0, 0), vig)
    crease = Image.new("L", (w, h), 0)
    cd = ImageDraw.Draw(crease)
    for x0, y0, x1, y1 in ((w / 2, 0, w / 2, h), (0, h / 2, w, h / 2)):
        cd.line([(x0, y0), (x1, y1)], fill=150, width=max(1, int(w * 0.0015)))
    img.paste(Image.new("RGB", img.size, (250, 240, 218)), (0, 0), crease.filter(ImageFilter.GaussianBlur(1.2)))


def drawing(width=1024):
    c = Crayon(width)
    c.tooth = tooth(c)
    ground(c)
    stall(c)
    xs = (-0.112, -0.068, -0.024, 0.02, 0.064)
    shirts = (BLUE, ORANGE, PLUM, GREEN, RED)
    hairs = (BROWN, INK, CANDY, BROWN, ORANGE)
    heights = (0.07, 0.064, 0.068, 0.06, 0.072)
    puppets = (puppet_cat, puppet_ghost, puppet_bird, puppet_frog, puppet_dragon)
    hands = []
    for k, x in enumerate(xs):
        hands.append(child(c, x, -0.07, heights[k], shirts[k], hairs[k], puppets[k], puppet_left=(k % 2 == 0)))
    for k in (0, 2):  # holding hands: each pair's free arms meet in a little round fist between them
        a, b = hands[k], hands[k + 1]
        m = ((a[0] + b[0]) / 2, min(a[1], b[1]) - 0.016)
        c.stroke([a, ((a[0] + m[0]) / 2 + 0.002, (a[1] + m[1]) / 2 - 0.004), m], INK, 0.0012)
        c.stroke([b, ((b[0] + m[0]) / 2 - 0.002, (b[1] + m[1]) / 2 - 0.004), m], INK, 0.0012)
        fist = circle(m[0], m[1], 0.0028, 10)
        c.fill(fist, (240, 196, 160), strength=0.7)
        c.outline(fist, INK, 0.0008)
    a = hands[4]  # the last friend waves her free hand
    c.stroke([a, (a[0] + 0.012, a[1] - 0.006), (a[0] + 0.02, a[1] + 0.004)], INK, 0.0012)
    crest(c, 0.105, 0.05, 0.036)
    age(c)
    return c.img


def main():
    args = sys.argv[1:]
    if not args or args[0] != "drawing" or len(args) < 2:
        sys.exit("usage: case01_paint.py drawing <out.png> [width]")
    width = int(args[2]) if len(args) > 2 else 1024
    drawing(width).save(args[1])


if __name__ == "__main__":
    main()
