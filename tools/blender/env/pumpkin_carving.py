"""Nana Pearl's pumpkin carving table on the living street (`docs/living-street.md` §4.5): the child picks one of four
friendly faces from pictures, Pip scoops the pumpkin and draws the face, Nana cuts it, and the pumpkin glows on Pip's
porch steps from then on.

CarvingPumpkin
    A round orange pumpkin with its top cut as a lid. Root mesh: the lobed shell, the cut rim and the hollow inside
    (flesh-coloured wall and floor, so the open top reads as a scooped pumpkin). Children:
      `Lid`                  the cut-off top with its stem; pivot at its seat, so the game lifts and sets it aside
      `Pulp`                 the stringy pulp and seeds inside (hidden once Pip has scooped)
      `Ink<Face><k>`         the marker line Pip draws round cut-out k of a face (k = 0 left eye, 1 right eye, 2 mouth)
      `Face<Face><k>_Glow`   cut-out k itself: the hole, lit by the candle inside (the game shows it dark until lit)
    Faces (stable IDs as `Core/LivingStreet/PumpkinCarving.cs`): happy, surprised, sleepy, cheeky. The game shows one
    face's pieces at a time. Origin: the floor under the pumpkin; the face looks along -Y (Unity -Z).
CarvingTable
    Nana's little garden table (painted top on four turned legs) with a sheet of brown craft paper, a plum enamel bowl
    for the scooped pulp (child `BowlPulp`, hidden until the first scoop) and a tea light in a tin. The pumpkin is
    placed on the paper by the game. Origin: the floor under the table's centre; front (Pip's side) toward -Y.
CarvingKnife / CarvingSpoon / CarvingPen
    Hand tools, each with its origin at the grip and its working end along +Z: Nana's little pumpkin saw (rounded tip,
    orange handle), Pip's big scoop (wooden handle, child `SpoonPulp`: a dollop of pulp in the bowl) and her chunky
    purple marker.

Never the reserved motifs (living-street §3.4 rule 6): no moon or star (no crescent shapes: eyes are ovals, half-discs
and a straight wink slit; mouths have teeth or are round), no owl, fox, moth or bell. Pumpkins are street decoration
here, like the shipped jack-o'-lanterns on every stoop, not a crowd costume. No silver: the saw blade is ink-painted.

Builders are plain `env_lib.Builder` code, exported by `env_export_pumpkin.py` (with `GameBuilder`) and reviewed from
the exported FBX by `pumpkin_carving_review.py`."""
import math

import bmesh
from mathutils import Matrix, Vector

import env_lib as el
from env_lib import E, H, R, S, T, Builder, lc

FACES = ("happy", "surprised", "sleepy", "cheeky")
PIECES = 3  # left eye, right eye, mouth (Core: PumpkinCraft.Cuts)
PUMPKIN, TABLE = "CarvingPumpkin", "CarvingTable"
KNIFE, SPOON, PEN = "CarvingKnife", "CarvingSpoon", "CarvingPen"
LID, PULP, BOWL_PULP, SPOON_PULP = "Lid", "Pulp", "BowlPulp", "SpoonPulp"

ORANGE = H(0xEE7F2D)
FLESH = H(0xF2A447)
FLESH_DEEP = H(0xD9822E)
PULP_RGB = H(0xF6C35A)
SEED = H(0xF4E6C8)
MARKER = H(0x4A2A6A)  # Pip's purple marker line
LIGHT = H(0xFFC64D)  # the candlelight through the cuts (as the street's jack-o'-lanterns)
INK = E["ink"]

# The pumpkin (metres): radius, squash, lobes; the lid is cut at LID_LAT degrees of latitude.
RADIUS = 0.165
SQUASH = 0.84
LOBES = 9
LID_LAT = 46.0
HZ = RADIUS * SQUASH
CENTRE_Z = HZ * 0.92  # the shell's centre over the origin
INK_WIDTH = 0.011
INK_LIFT, CUT_LIFT = 1.026, 1.034

# The table (Core: PumpkinCarvingLayout.TableTopHeight).
TABLE_W, TABLE_D, TABLE_TOP = 1.0, 0.56, 0.55


def ink_name(face, k):
    return f"Ink{face.capitalize()}{k}"


def cut_tag(face, k):
    """Glow tag of a cut-out: the exported child is `<tag>_Glow`."""
    return f"Face{face.capitalize()}{k}"


# --- the shell ---------------------------------------------------------------------------------------------

def radial(a):
    return 1 - 0.1 * (1 - abs(math.cos(LOBES * a / 2))) ** 0.8


def surf(dx, dz, lift=1.0):
    """A point on the pumpkin's front (-Y) at `dx` across and `dz` up from its centre, `lift` times the radius out."""
    phi = math.asin(max(-0.95, min(0.95, dz / HZ)))
    a = -math.pi / 2 + dx / (RADIUS * math.cos(phi))
    rad = RADIUS * math.cos(phi) * radial(a) * lift
    return Vector((rad * math.cos(a), rad * math.sin(a), CENTRE_Z + dz))


def raw_lathe(b, mat, profile, segments, lobed, tint=None, M=None):
    """Rings (r, z) around Z with explicit winding (no normal recalculation): a profile that climbs faces outward, one
    that runs inward faces up, one that descends inside faces the axis. `lobed(i)` says whether ring i follows the lobes.
    r = 0 at either end closes with a pole."""
    bm = bmesh.new()
    rings = []
    for i, (r, z) in enumerate(profile):
        if r <= 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
            continue
        ring = []
        for s in range(segments):
            a = 2 * math.pi * s / segments
            k = radial(a) if lobed(i) else 1.0
            ring.append(bm.verts.new((r * k * math.cos(a), r * k * math.sin(a), z)))
        rings.append(ring)
    for lo, hi in zip(rings, rings[1:]):
        for s in range(segments):
            t = (s + 1) % segments
            if len(lo) == 1 and len(hi) == 1:
                continue
            if len(lo) == 1:
                bm.faces.new((lo[0], hi[t], hi[s]))
            elif len(hi) == 1:
                bm.faces.new((lo[s], lo[t], hi[0]))
            else:
                bm.faces.new((lo[s], lo[t], hi[t], hi[s]))
    b.add_bm(bm, mat, M, tint)


def _shell_profile(lat0, lat1, n):
    out = []
    for i in range(n + 1):
        phi = math.radians(lat0 + (lat1 - lat0) * i / n)
        out.append((RADIUS * math.cos(phi), CENTRE_Z + HZ * math.sin(phi)))
    return out


def lid_seat():
    """Height of the cut (the lid's seat) over the origin, and the rim's radius there (without lobes)."""
    phi = math.radians(LID_LAT)
    return CENTRE_Z + HZ * math.sin(phi), RADIUS * math.cos(phi)


def build_shell(b, craft):
    skin = craft.tinted(ORANGE, 0.6, 0.2, 6.0, sheen=0.25)
    flesh = craft.tinted(FLESH, 0.8, 0.25, 14.0)
    seat_z, rim_r = lid_seat()
    wall = 0.016
    # The outer skin from the bottom pole up to the cut.
    outer = [(0.0, CENTRE_Z - HZ * 0.9)] + _shell_profile(-80, LID_LAT, 12)
    raw_lathe(b, skin, outer, LOBES * 3, lambda i: True, tint=b.vary(0.94, 1.04))
    # The cut rim (inward, facing up) and the hollow: the wall down inside and the floor in to the centre.
    inside = [(rim_r, seat_z), (rim_r - wall, seat_z - 0.003), (rim_r - wall, seat_z - 0.02),
              (RADIUS * 0.86, CENTRE_Z + HZ * 0.25), (RADIUS * 0.8, CENTRE_Z - HZ * 0.2),
              (RADIUS * 0.55, CENTRE_Z - HZ * 0.52), (0.0, CENTRE_Z - HZ * 0.6)]
    lobed = lambda i: i == 0  # noqa: E731 (the rim's outer ring meets the lobed skin)
    raw_lathe(b, flesh, inside[:2], LOBES * 3, lobed, tint=1.05)
    raw_lathe(b, flesh, inside[1:], LOBES * 3, lambda i: False, tint=b.vary(0.82, 0.92))


def build_lid(b, craft):
    """The cut-off top: its skin to the pole, its flesh underside, and the stem (pivot at the seat's centre)."""
    skin = craft.tinted(ORANGE, 0.6, 0.2, 6.0, sheen=0.25)
    flesh = craft.tinted(FLESH_DEEP, 0.85, 0.2, 14.0)
    seat_z, rim_r = lid_seat()
    b.part = LID
    under = [(0.0, seat_z - 0.012), (rim_r - 0.022, seat_z - 0.012), (rim_r - 0.004, seat_z + 0.001)]
    raw_lathe(b, flesh, under, LOBES * 3, lambda i: i == 2, tint=1.0)
    cap = [(rim_r - 0.004, seat_z + 0.001)] + [(r, z + 0.0015) for r, z in _shell_profile(LID_LAT + 2, 84, 5)] + \
        [(0.0, CENTRE_Z + HZ * 0.84)]
    raw_lathe(b, skin, cap, LOBES * 3, lambda i: i < len(cap) - 1, tint=b.vary(0.94, 1.04))
    green = lc(H(0x5E7A32))
    top = CENTRE_Z + HZ * 0.8
    p0, p1 = Vector((0, 0, top)), Vector((0.006, 0.004, top + 0.05))
    p2 = p1 + Vector((0.026, 0.008, 0.02))
    b.rod(craft.paint(), p0, p1, 0.017, 7, green, r2=0.011)
    b.rod(craft.paint(), p1, p2, 0.011, 7, el.shade(green, 0.85), r2=0.008)
    b.part = None


def build_pulp(b, craft):
    """Stringy pulp and seeds heaped on the floor inside (hidden once Pip has scooped it out)."""
    mat = craft.tinted(PULP_RGB, 0.9, 0.35, 30.0)
    b.part = PULP
    floor = CENTRE_Z - HZ * 0.6
    mound = [(RADIUS * 0.74, floor + 0.012), (RADIUS * 0.6, floor + 0.05), (RADIUS * 0.3, floor + 0.075), (0.0, floor + 0.082)]
    raw_lathe(b, mat, [(RADIUS * 0.6, floor + 0.0)] + mound, 14, lambda i: False, tint=1.0)
    _seeds(b, craft, floor + 0.07, RADIUS * 0.5, 9)
    b.part = None


def _seeds(b, craft, z, spread, n):
    seed = craft.tinted(SEED, 0.7, 0.1, 20.0)
    for k in range(n):
        a = 2.4 * k
        rho = spread * math.sqrt((k + 0.5) / n)
        m = T(rho * math.cos(a), rho * math.sin(a), z - 0.012 * (rho / spread) ** 2) @ R("Z", 40 * k) @ S(1.0, 0.6, 0.28)
        b.lathe(seed, [(0.0, -0.008), (0.008, -0.004), (0.008, 0.004), (0.0, 0.008)], 6, M=m, tint=1.0)


# --- the faces ---------------------------------------------------------------------------------------------

def _ellipse(cx, cz, rx, rz, n=16, a0=0.0, a1=360.0):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cz + rz * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n if abs(a1 - a0) >= 360 else n + 1)]


def _mouth(x0, x1, top, thick, teeth=(), n=30):
    """A mouth: the loop along `top(x)` left to right (square teeth hang from it: (centre x, half width, depth)), back
    along `top(x) - thick(x)`. The teeth are exact rectangles, so the cut edge stays clean."""
    xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    upper = [(x, top(x)) for x in xs if not any(abs(x - c) <= w for c, w, _d in teeth)]
    for c, w, d in teeth:
        corner = [(c - w, top(c - w)), (c - w, top(c - w) - d), (c + w, top(c + w) - d), (c + w, top(c + w))]
        at = next((i for i, (x, _z) in enumerate(upper) if x > c), len(upper))
        upper[at:at] = corner
    lower = [(x, top(x) - thick(x)) for x in reversed(xs[1:-1])]
    return upper + lower


def face_pieces(face):
    """The three cut-outs of a face as loops of (x, z) in metres on the pumpkin's front, from its centre."""
    r, h = RADIUS, HZ
    if face == "happy":
        eyes = [_ellipse(s * 0.34 * r, 0.24 * h, 0.13 * r, 0.21 * h) for s in (-1, 1)]
        w = 0.56 * r
        top = lambda x: (-0.3 + 0.3 * (x / w) ** 2) * h  # noqa: E731
        thick = lambda x: (0.3 * max(0.0, 1 - (x / w) ** 2) ** 0.7 + 0.015) * h  # noqa: E731
        return eyes + [_mouth(-w, w, top, thick, [(-0.17 * r, 0.055 * r, 0.1 * h), (0.17 * r, 0.055 * r, 0.1 * h)])]
    if face == "surprised":
        eyes = [_ellipse(s * 0.33 * r, 0.27 * h, 0.15 * r, 0.23 * h) for s in (-1, 1)]
        return eyes + [_ellipse(0.0, -0.42 * h, 0.14 * r, 0.22 * h)]
    if face == "sleepy":
        # Drooping lids: the lower half of an oval, flat on top (never a crescent).
        eyes = [_ellipse(s * 0.33 * r, 0.2 * h, 0.15 * r, 0.15 * h, 12, 180.0, 360.0) for s in (-1, 1)]
        return eyes + [_ellipse(0.04 * r, -0.44 * h, 0.09 * r, 0.14 * h)]
    if face == "cheeky":
        left = _ellipse(-0.33 * r, 0.25 * h, 0.13 * r, 0.2 * h)
        # The wink: a straight slit with round ends.
        wink = _ellipse(0.0, 0.0, 0.035 * r, 0.04 * h, 8, 90.0, 270.0)
        wink = [(x - 0.12 * r, z) for x, z in wink] + [(-x + 0.12 * r, -z) for x, z in wink]
        wink = [(0.34 * r + x, 0.2 * h + z + 0.08 * x) for x, z in wink]
        u = lambda x: (x - 0.05 * r) / (0.5 * r)  # noqa: E731
        top = lambda x: (-0.36 + 0.22 * u(x) ** 2 + 0.12 * u(x)) * h  # noqa: E731
        thick = lambda x: (0.26 * max(0.0, 1 - u(x) ** 2) ** 0.7 * (1 + 0.25 * u(x)) + 0.015) * h  # noqa: E731
        return [left, wink, _mouth(-0.45 * r, 0.55 * r, top, thick, [(0.22 * r, 0.05 * r, 0.09 * h)])]
    raise ValueError(face)


def _ccw(loop):
    area = sum(x0 * z1 - x1 * z0 for (x0, z0), (x1, z1) in zip(loop, loop[1:] + loop[:1]))
    return loop if area > 0 else loop[::-1]


def _ear_clip(loop):
    """Triangles of a simple polygon (counter-clockwise loop of (x, z))."""
    pts = list(range(len(loop)))
    tris = []

    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    def inside(p, a, b, c):
        return cross(a, b, p) >= 0 and cross(b, c, p) >= 0 and cross(c, a, p) >= 0
    guard = 0
    while len(pts) > 3 and guard < 10000:
        guard += 1
        n = len(pts)
        for i in range(n):
            ia, ib, ic = pts[(i - 1) % n], pts[i], pts[(i + 1) % n]
            a, b, c = loop[ia], loop[ib], loop[ic]
            if cross(a, b, c) <= 1e-12:
                continue
            if any(inside(loop[j], a, b, c) for j in pts if j not in (ia, ib, ic)):
                continue
            tris.append((ia, ib, ic))
            pts.pop(i)
            break
        else:
            break  # degenerate rest: fan it
    for i in range(1, len(pts) - 1):
        tris.append((pts[0], pts[i], pts[i + 1]))
    return tris


def _subdivide(tri, edge):
    """Splits a 2D triangle into four (by its edge midpoints) until every edge is shorter than `edge`."""
    a, b, c = tri
    longest = max(math.dist(a, b), math.dist(b, c), math.dist(c, a))
    if longest <= edge:
        return [tri]
    ab, bc, ca = [((p[0] + q[0]) / 2, (p[1] + q[1]) / 2) for p, q in ((a, b), (b, c), (c, a))]
    out = []
    for t in ((a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)):
        out += _subdivide(t, edge)
    return out


def _offset(loop, d):
    """The loop moved `d` outward (counter-clockwise loop: outward is the right of each edge's direction)."""
    n = len(loop)
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(loop[i - 1]), Vector(loop[i]), Vector(loop[(i + 1) % n])
        e0, e1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((e0.y, -e0.x)), Vector((e1.y, -e1.x))
        m = (n0 + n1)
        m = m.normalized() if m.length > 1e-6 else n1
        k = 1.0 / max(0.35, m.dot(n1))
        q = p1 + m * d * k
        out.append((q.x, q.y))
    return out


def build_faces(b, craft):
    marker = craft.tinted(MARKER, 0.45, 0.05, 20.0)
    glow = craft.glow(LIGHT, 2.4)
    for face in FACES:
        for k, loop in enumerate(face_pieces(face)):
            loop = _ccw(loop)
            # The hole (a glow part, shown dark until the candle is lit).
            b.glow_tag = cut_tag(face, k)
            for i, j, m in _ear_clip(loop):
                # Small triangles, so the flat pieces follow the curved skin instead of sinking under it between corners.
                for tri in _subdivide((loop[i], loop[j], loop[m]), 0.028):
                    b.poly(glow, [surf(*p, CUT_LIFT) for p in tri], tint=1.0, smooth=True)
            b.glow_tag = None
            # The marker line round it.
            b.part = ink_name(face, k)
            outer, inner = _offset(loop, INK_WIDTH * 0.5), _offset(loop, -INK_WIDTH * 0.5)
            n = len(loop)
            for i in range(n):
                j = (i + 1) % n
                b.poly(marker, [surf(*inner[i], INK_LIFT), surf(*outer[i], INK_LIFT), surf(*outer[j], INK_LIFT),
                                surf(*inner[j], INK_LIFT)], tint=1.0, smooth=True)
            b.part = None


def build_pumpkin(craft):
    b = Builder(11)
    build_shell(b, craft)
    build_lid(b, craft)
    build_pulp(b, craft)
    build_faces(b, craft)
    b.finish(PUMPKIN)


def lid_pivot():
    seat_z, _ = lid_seat()
    return T(0, 0, seat_z)


# --- the table and the tools -------------------------------------------------------------------------------

def build_table(craft):
    b = Builder(12)
    top_paint = craft.tinted(H(0x5E9A3A), 0.6, 0.18, 8.0)  # garden-table green
    leg_paint = craft.tinted(H(0xF4E6C8), 0.6, 0.12, 8.0)
    t = 0.035
    b.box(top_paint, (TABLE_W, TABLE_D, t), (0, 0, TABLE_TOP - t / 2), bevel=0.01, tint=1.0)
    b.box(top_paint, (TABLE_W - 0.08, TABLE_D - 0.08, 0.05), (0, 0, TABLE_TOP - t - 0.025), bevel=0.004, tint=0.85,
          drop=("+z",))
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (TABLE_W / 2 - 0.07), sy * (TABLE_D / 2 - 0.07)
            prof = [(0.0, 0.0), (0.022, 0.0), (0.026, 0.03), (0.018, 0.08), (0.02, 0.3), (0.028, 0.42), (0.022, TABLE_TOP - t - 0.05),
                    (0.0, TABLE_TOP - t - 0.05)]
            b.lathe(leg_paint, prof, 10, M=T(x, y, 0), tint=b.vary(0.95, 1.03))
    # Brown craft paper under the pumpkin (a little turned), never newspaper: no printed words.
    paper = craft.tinted(H(0xC89A62), 0.95, 0.2, 30.0)
    s = 0.27
    with b.at(T(-0.02, -0.01, TABLE_TOP + 0.002) @ R("Z", 6)):
        b.poly(paper, [(-s * 1.2, -s, 0), (s * 1.2, -s, 0), (s * 1.2, s, 0), (-s * 1.2, s, 0)], tint=1.0)
    # The plum enamel bowl for the pulp (right end, from the front), its rim ink.
    with b.at(T(0.36, 0.06, TABLE_TOP)):
        enamel = craft.tinted(E["plum"], 0.35, 0.06, 10.0)
        b.lathe(enamel, [(0.0, 0.0), (0.05, 0.0), (0.085, 0.03), (0.105, 0.07), (0.099, 0.072), (0.078, 0.034), (0.046, 0.008),
                         (0.0, 0.008)], 20, tint=1.0)
        b.lathe(craft.paint(), [(0.105, 0.07), (0.109, 0.074), (0.103, 0.077), (0.099, 0.072)], 20, tint=lc(INK))
        b.part = BOWL_PULP
        mat = craft.tinted(PULP_RGB, 0.9, 0.35, 30.0)
        b.lathe(mat, [(0.0, 0.012), (0.075, 0.03), (0.06, 0.05), (0.03, 0.062), (0.0, 0.065)], 14, tint=1.0)
        _seeds(b, craft, 0.058, 0.05, 6)
        b.part = None
    # A tea light in its tin (the candle that goes inside), unlit, at the left end.
    with b.at(T(-0.38, 0.1, TABLE_TOP)):
        tin = craft.tinted(H(0x8A8494), 0.5, 0.08, 10.0)
        b.lathe(tin, [(0.0, 0.0), (0.02, 0.0), (0.02, 0.016), (0.018, 0.016), (0.0, 0.015)], 14, tint=1.0)
        b.lathe(craft.tinted(H(0xF4E6C8), 0.8, 0.05, 10.0), [(0.0, 0.015), (0.017, 0.015), (0.0, 0.0151)], 14, tint=1.0)
        b.rod(craft.paint(), (0, 0, 0.014), (0, 0, 0.024), 0.0015, 5, lc(INK))
    b.finish(TABLE)


def build_knife(craft):
    """Nana's little pumpkin saw: an orange handle, a short ink-painted blade with a rounded tip and fine teeth."""
    b = Builder(13)
    handle = craft.tinted(E["orange"], 0.45, 0.08, 10.0)
    b.lathe(handle, [(0.0, -0.05), (0.011, -0.049), (0.014, -0.03), (0.013, 0.0), (0.015, 0.03), (0.012, 0.042), (0.0, 0.043)], 10,
            tint=1.0)
    steel = craft.tinted(H(0x3A3446), 0.4, 0.05, 10.0)
    w, z0, z1 = 0.007, 0.04, 0.115
    outline = [(-w, z0), (w, z0), (w, z1)]
    outline += [(w * math.cos(math.radians(a)), z1 + w * math.sin(math.radians(a))) for a in range(30, 180, 30)]
    outline.append((-w, z1))
    for i in range(6):  # the saw's fine teeth down the back edge
        z = z1 - 0.008 - i * 0.011
        outline += [(-w - 0.0025, z), (-w, z - 0.004)]
    b.prism(steel, outline, 0.0025, M=T(0, -0.00125, 0), tint=1.0)
    b.finish(KNIFE)


def build_spoon(craft):
    """Pip's big scoop: a wooden handle and a deep plum bowl, with a dollop of pulp in it (`SpoonPulp`)."""
    b = Builder(14)
    wood = craft.timber(E["timber"], "Z", 0.3)
    b.rod(wood, (0, 0, -0.05), (0, 0, 0.09), 0.009, 8, 1.0, r2=0.007)
    enamel = craft.tinted(E["plum"], 0.35, 0.06, 10.0)
    with b.at(T(0, -0.012, 0.115) @ R("X", -70) @ S(1.0, 1.25, 1.0)):
        b.lathe(enamel, [(0.0, -0.018), (0.02, -0.016), (0.03, -0.006), (0.032, 0.004), (0.028, 0.004), (0.026, -0.005), (0.017, -0.012),
                         (0.0, -0.013)], 14, tint=1.0)
        b.part = SPOON_PULP
        b.lathe(craft.tinted(PULP_RGB, 0.9, 0.35, 30.0), [(0.0, -0.012), (0.025, -0.006), (0.02, 0.004), (0.0, 0.01)], 10, tint=1.0)
        b.part = None
    b.finish(SPOON)


def build_pen(craft):
    """Pip's chunky purple marker, cap off: a round body, a bone grip band and a felt tip."""
    b = Builder(15)
    body = craft.tinted(H(0x7A3E9A), 0.4, 0.06, 10.0)
    b.lathe(body, [(0.0, -0.055), (0.012, -0.054), (0.013, 0.04), (0.0105, 0.05), (0.0, 0.05)], 12, tint=1.0)
    b.lathe(craft.tinted(H(0xF4E6C8), 0.6, 0.06, 10.0), [(0.0131, -0.012), (0.0137, -0.01), (0.0137, 0.02), (0.0131, 0.022)], 12,
            tint=1.0)
    b.lathe(craft.tinted(MARKER, 0.6, 0.05, 10.0), [(0.0045, 0.049), (0.0045, 0.062), (0.0, 0.068)], 8, tint=1.0)
    b.finish(PEN)
