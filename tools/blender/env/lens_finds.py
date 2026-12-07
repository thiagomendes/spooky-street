"""The eight magnifier finds (docs/progression-finds.md; progression plan P3, §3.4; D41) as tiny dioramas, made by code
in the street's felt-and-paper style. Each one reads only in its close shot (the camera at a hand's reach, framed by
the magnifier) and stays calm at play distance: small, low, in the colours of the ground it lies on, no glow, nothing
that sparkles. None carries a reserved look of case 01 or a Players' puppet motif before its case: no star, no silver
glitter, no pointy boot, no hat (no conical cap: the mushrooms have round umbrella caps), no bell, moon, fox, moth or
kite; no five-petal flower (it reads as a star); the snail's shell is a smooth spiral, never ribbed like a lantern.

Atlas `LensFinds` (1024, `Resources/Models/Season/`, `ModelKit.FallbackAtlas = "LensFinds"`). One model per spot
(`LensSpotsArt.Model(id)`), origin on the surface it lies on under the find's middle, front (the side the close shot
looks from) -Y. Each sits on its own small base, a few millimetres proud, with a skirt that sinks below the surface:
LensFindAnts       a broken piece of kerb stone; six ants (`Ant1..Ant6`, pivots at each ant's middle, marching along
                   -X) carrying crumbs from a dropped sweet in a twist of wrapper.
LensFindSnail      a flat pebble on the planter's coping; a snail asleep in its smooth spiral shell, its foot tucked.
LensFindLeafCup    a turf patch; a curly fallen leaf cupping a raindrop (a clear pale drop with a highlight).
LensFindOwlCrest   a weathered plank for the owl booth's old base (an overlay on its skirting, back face on +Y), with a
                   little owl carved in it: a recessed outline, two round eyes, a beak notch.
LensFindLadybird   a turf patch and a fallen leaf; a ladybird (`Ladybird`, pivot at its middle) on the leaf.
LensFindBee        a patch of planter soil; a flower of many rounded lilac petals on a stem, a bumblebee asleep on it.
LensFindMushrooms  a mossy turf patch; three little mushrooms with round umbrella caps.
LensFindFrog       a new step stone for the shed's door with a dark gap under its front edge; a little frog peeking
                   out under it, eyes open (`FrogEyesOpen`) or shut (`FrogEyesShut`: lids; show one or the other).
"""
import math

import bmesh
from mathutils import Matrix, Vector

import case01 as c1
import env_lib as el
from env_lib import E, H, R, T, Builder, lc

ATLAS = "LensFinds"
SPOTS = ("ants", "snail", "leaf_cup", "owl_crest", "ladybird", "bee", "mushrooms", "frog")


def model_name(spot):
    return "LensFind" + "".join(p.capitalize() for p in spot.split("_"))


INK = E["ink"]
STONE = H(0x5E5A68)
STONE_LIGHT = H(0x777090)
TURF = H(0x2E4A40)
TURF_LIGHT = H(0x3F5E4A)
SOIL = H(0x3A2A2E)
MOSS = H(0x4F6B3A)
WOOD = H(0x6B5446)
WOOD_DARK = H(0x45352E)
LEAF_RUST = H(0xA4532B)
LEAF_OCHRE = H(0xB98A3A)
LEAF_GREEN = H(0x6E8A3C)
LEAF_CUP = H(0xC9773A)  # a fallen maple-orange leaf, dulled by the night
CREAM = H(0xE8DCC0)


# --- small shared shapes ------------------------------------------------------------------------------------------

def blob(b, mat, centre, radii, tint, M=None, segs=10, rings=7, squash_top=1.0):
    """An ellipsoid (radii x, y, z) at centre; `squash_top` flattens the top half."""
    rx, ry, rz = radii
    prof = []
    for i in range(rings + 1):
        a = -math.pi / 2 + math.pi * i / rings
        z = math.sin(a) * rz * (squash_top if a > 0 else 1.0)
        prof.append((max(0.0, math.cos(a)), z))
    prof[0] = (0.0, prof[0][1])
    prof[-1] = (0.0, prof[-1][1])
    m = (M if M is not None else Matrix.Identity(4)) @ T(*centre) @ Matrix.Diagonal((rx, ry, 1.0, 1.0))
    b.lathe(mat, prof, segs, m, tint=tint)


def base(b, craft, rgb, rx, ry, top=0.008, skirt=0.03, rough=0.06, segs=18, mat=None, seed=0.0):
    """A low irregular patch: its top `top` over the surface, a skirt sloping down below it (hidden in the ground)."""
    mat = mat or craft.tinted(rgb, 0.95, 0.22, 26.0)
    bm = bmesh.new()
    rim_top, rim_low, centre = [], [], bm.verts.new((0.0, 0.0, top + 0.002))
    for i in range(segs):
        a = 2 * math.pi * i / segs
        k = 1.0 + rough * math.sin(3 * a + seed) + rough * 0.6 * math.cos(5 * a + 2 * seed)
        rim_top.append(bm.verts.new((rx * k * math.cos(a), ry * k * math.sin(a), top)))
        rim_low.append(bm.verts.new((rx * k * 1.18 * math.cos(a), ry * k * 1.18 * math.sin(a), -skirt)))
    for i in range(segs):
        j = (i + 1) % segs
        bm.faces.new((centre, rim_top[i], rim_top[j]))
        bm.faces.new((rim_top[i], rim_low[i], rim_low[j], rim_top[j]))
    bm.normal_update()
    for f in bm.faces:
        if f.normal.z < -0.2:
            f.normal_flip()
    b.add_bm(bm, mat, None, 1.0, smooth=True)


def leaf_outline(length, width, n=10, point=0.18):
    """An oval leaf pointed at its tip (+X), stalk at -X: (x, y) in the leaf's plane."""
    pts = []
    for i in range(n + 1):
        t = i / n
        x = -length / 2 + length * t
        w = width / 2 * math.sin(math.pi * t) ** 0.75 * (1 - point * t)
        pts.append((x, w))
    return pts + [(x, -y) for x, y in pts[-2:0:-1]]


def curled_leaf(b, mat, length, width, M, cup=0.4, tint=1.0, curl=0.12, cols=9, rows=4):
    """A leaf bent into a cup: a grid over the outline, lifted at the sides (cup) and toward the tip (curl)."""
    bm = bmesh.new()
    grid = []
    for i in range(cols + 1):
        t = i / cols
        x = -length / 2 + length * t
        half = width / 2 * max(0.04, math.sin(math.pi * t) ** 0.75 * (1 - 0.18 * t))
        row = []
        for j in range(rows + 1):
            s = -1 + 2 * j / rows
            y = s * half
            z = cup * width * 0.5 * s * s + curl * length * t ** 3
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for i in range(cols):
        for j in range(rows):
            bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
    bm.normal_update()
    for f in bm.faces:
        if f.normal.z < 0:
            f.normal_flip()
    # a little thickness: a copy under it, looking down
    under = bmesh.new()
    for i in range(cols):
        for j in range(rows):
            vs = [grid[i][j].co, grid[i][j + 1].co, grid[i + 1][j + 1].co, grid[i + 1][j].co]
            under.faces.new([under.verts.new(v - Vector((0, 0, 0.0015))) for v in vs])
    under.normal_update()
    for f in under.faces:
        if f.normal.z > 0:
            f.normal_flip()
    b.add_bm(bm, mat, M, tint, smooth=True)
    b.add_bm(under, mat, M, el.shade(tint if isinstance(tint, tuple) else (tint,) * 3, 0.75), smooth=True)
    # the midrib and two veins as thin darker strips
    return grid


def legs(b, paint, centre, heading, length, n, rgb, lift=0.0, span=0.6):
    """n pairs of thin legs from `centre`, spread along `heading` (a unit vector in the ground plane)."""
    side = Vector((-heading.y, heading.x, 0.0))
    for k in range(n):
        f = (k - (n - 1) / 2) * span / max(1, n - 1)
        for s in (-1, 1):
            a = centre + heading * f * length * 0.6
            knee = a + side * s * length * 0.55 + heading * f * length * 0.4 + Vector((0, 0, length * 0.25 + lift))
            foot = a + side * s * length * 0.95 + heading * f * length * 0.8 - Vector((0, 0, centre.z - 0.0008))
            b.rod(paint, a, knee, length * 0.06, 4, lc(rgb))
            b.rod(paint, knee, foot, length * 0.05, 4, lc(rgb))


# --- ants -----------------------------------------------------------------------------------------------------------

ANT_LEN = 0.024
ANTS = 6
ANT_AT = [(-0.115 + 0.04 * i + 0.006 * math.sin(i * 1.7), 0.014 * math.sin(i * 1.3 + 0.4)) for i in range(ANTS)]


def ant_parts():
    return {f"Ant{i + 1}": T(x, y, 0.0) for i, (x, y) in enumerate(ANT_AT)}


def _ant(b, craft, at, heading, crumb=None):
    paint = craft.paint()
    x, y, z = at
    h = Vector((heading[0], heading[1], 0.0)).normalized()
    c = Vector((x, y, z + ANT_LEN * 0.22))
    yaw = math.degrees(math.atan2(h.y, h.x))
    M = T(*c) @ R("Z", yaw)
    blob(b, paint, (-ANT_LEN * 0.36, 0, 0.0), (ANT_LEN * 0.24, ANT_LEN * 0.17, ANT_LEN * 0.17), lc(INK), M, 8, 5)  # gaster
    blob(b, paint, (-ANT_LEN * 0.02, 0, 0.0), (ANT_LEN * 0.14, ANT_LEN * 0.09, ANT_LEN * 0.1), lc(INK), M, 8, 5)  # thorax
    blob(b, paint, (ANT_LEN * 0.27, 0, ANT_LEN * 0.03), (ANT_LEN * 0.13, ANT_LEN * 0.12, ANT_LEN * 0.11), lc(INK), M, 8, 5)  # head
    legs(b, paint, c, h, ANT_LEN * 0.55, 3, INK)
    for s in (-1, 1):  # antennae
        p0 = M @ Vector((ANT_LEN * 0.36, s * ANT_LEN * 0.05, ANT_LEN * 0.08))
        p1 = M @ Vector((ANT_LEN * 0.5, s * ANT_LEN * 0.16, ANT_LEN * 0.28))
        p2 = M @ Vector((ANT_LEN * 0.66, s * ANT_LEN * 0.22, ANT_LEN * 0.2))
        b.rod(paint, p0, p1, ANT_LEN * 0.025, 4, lc(INK))
        b.rod(paint, p1, p2, ANT_LEN * 0.022, 4, lc(INK))
    if crumb:  # held up in its jaws
        blob(b, paint, (ANT_LEN * 0.55, 0, ANT_LEN * 0.22), (ANT_LEN * 0.2, ANT_LEN * 0.17, ANT_LEN * 0.15), lc(crumb), M, 7, 4)


def build_ants(craft):
    b = Builder(1101)
    b.part = None
    stone = craft.tinted(STONE, 0.9, 0.18, 40.0)
    paint = craft.paint()
    # a broken piece of kerb stone, a crack across it, lying a little proud of the ground
    out = [(-0.17, -0.07), (0.12, -0.075), (0.17, -0.03), (0.165, 0.07), (-0.14, 0.075), (-0.175, 0.02)]
    bm = bmesh.new()
    top = [bm.verts.new((x, y, 0.028)) for x, y in out]
    low = [bm.verts.new((x * 1.06, y * 1.1, -0.03)) for x, y in out]
    bm.faces.new(top)
    for i in range(len(out)):
        j = (i + 1) % len(out)
        bm.faces.new((top[i], low[i], low[j], top[j]))
    bm.normal_update()
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median()) < 0 and f.normal.z < 0.5:
            f.normal_flip()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    b.add_bm(bm, stone, None, 1.0, smooth=False)
    c1.ribbon(b, paint, [(0.05, -0.075), (0.035, -0.02), (0.06, 0.03), (0.045, 0.074)], 0.004, lc(el.shade(STONE, 0.6)), y=0.0)  # noqa
    # the dropped sweet at the near (+X) end: a round sweet in a twist of plum-and-orange striped wrapper, a corner
    # nibbled away, crumbs on the stone
    sx, sy, sz = 0.12, 0.02, 0.028
    wrap = craft.striped_cloth(E["plum"], E["orange"], 0.006, "X", 0.6)
    blob(b, wrap, (sx, sy, sz + 0.011), (0.017, 0.015, 0.011), 1.0, None, 12, 6)
    for s in (-1, 1):  # the wrapper's twisted ends
        b.prism(wrap, [(0.0, 0.0), (s * 0.016, 0.008), (s * 0.02, 0.0), (s * 0.016, -0.008)], 0.004, T(sx + s * 0.016, sy - 0.002, sz + 0.011), tint=1.0)
    for k, (dx, dy) in enumerate(((-0.026, -0.01), (-0.03, 0.014), (-0.04, 0.0), (0.0, -0.024))):
        blob(b, paint, (sx + dx, sy + dy, sz + 0.002), (0.0035, 0.003, 0.0022), lc(H(0xE7A64A)), None, 6, 3)
    # the ants, marching away from the sweet along -X, the first two carrying crumbs
    for i, (x, y) in enumerate(ANT_AT):
        b.part = f"Ant{i + 1}"
        nxt = ANT_AT[i - 1] if i > 0 else (x - 0.04, y)
        heading = (nxt[0] - x, nxt[1] - y)
        _ant(b, craft, (x, y, 0.028), heading, H(0xE7A64A) if i >= ANTS - 3 else None)
    b.part = None
    return b.finish(model_name("ants"))


# --- snail ----------------------------------------------------------------------------------------------------------

def _spiral_shell(b, mat, M, r0=0.024, turns=2.6, n=70, tint=1.0, line=None):
    """A smooth spiral shell: a tube winding inward round the Y axis (the shell's axis lies sideways, as a garden
    snail carries it), from the mouth (r0) to the apex."""
    bm = bmesh.new()
    rings = []
    segs = 10
    for i in range(n + 1):
        t = i / n
        a = 2 * math.pi * turns * t
        k = math.exp(-1.05 * turns * t)  # the coil and the tube shrink together
        rc = r0 * 1.15 * k  # coil radius
        rt = r0 * 0.82 * k + 0.0008  # tube radius
        cx, cz = rc * math.cos(a), rc * math.sin(a)
        centre = Vector((cx, 0.012 * t * 0.0, cz))
        normal = Vector((math.cos(a), 0.0, math.sin(a)))
        ring = []
        for s in range(segs):
            ang = 2 * math.pi * s / segs
            p = centre + normal * rt * math.cos(ang) + Vector((0, 1, 0)) * rt * math.sin(ang) * 1.08
            ring.append(bm.verts.new(p))
        rings.append(ring)
    for i in range(n):
        for s in range(segs):
            t_ = (s + 1) % segs
            bm.faces.new((rings[i][s], rings[i][t_], rings[i + 1][t_], rings[i + 1][s]))
    bm.faces.new(rings[0][::-1])
    bm.normal_update()
    b.add_bm(bm, mat, M, tint, smooth=True)


def build_snail(craft):
    b = Builder(1102)
    b.part = None
    pebble = craft.tinted(STONE_LIGHT, 0.85, 0.2, 30.0)
    paint = craft.paint()
    blob(b, pebble, (0.0, 0.0, 0.0), (0.085, 0.06, 0.022), 1.0, None, 16, 6, squash_top=0.9)  # a flat pebble
    # the snail: its foot tucked under the shell's mouth (asleep), the shell's mouth sealed pale
    body = H(0x8C7A68)
    blob(b, paint, (0.006, 0.0, 0.026), (0.03, 0.013, 0.009), lc(body), None, 10, 5)
    shell = craft.tinted(H(0x8A5A3A), 0.6, 0.18, 22.0, sheen=0.15)
    M = T(-0.004, 0.0, 0.052) @ R("Y", 15)
    _spiral_shell(b, shell, M, r0=0.024)
    # a cream band following the coil (its face toward -Y): a thin ribbon a hair proud of the shell's side
    line = []
    for i in range(46):
        t = i / 45
        a = 2 * math.pi * 2.3 * t
        k = math.exp(-1.05 * 2.6 * t * 2.3 / 2.6)
        rc = 0.024 * 1.15 * k
        line.append((rc * math.cos(a), rc * math.sin(a)))
    c1.ribbon(b, paint, line, 0.0028, lc(CREAM), M=M, y=-0.024 * 0.82 * 1.08 * 0.95, side=-1)
    c1.ribbon(b, paint, line, 0.0028, lc(CREAM), M=M, y=0.024 * 0.82 * 1.08 * 0.95, side=1)
    return b.finish(model_name("snail"))


# --- leaf cup -------------------------------------------------------------------------------------------------------

def build_leaf_cup(craft):
    b = Builder(1103)
    b.part = None
    base(b, craft, TURF, 0.14, 0.1, seed=1.0)
    paint = craft.paint()
    blades = craft.tinted(TURF_LIGHT, 0.9, 0.15, 30.0)
    rng = b.rng
    for k in range(16):  # a few short blades round the edge
        a = 2 * math.pi * k / 16 + rng.uniform(-0.2, 0.2)
        r = rng.uniform(0.07, 0.12)
        p = Vector((r * math.cos(a) * 1.1, r * math.sin(a) * 0.8, 0.006))
        tip = p + Vector((rng.uniform(-0.01, 0.01), rng.uniform(-0.01, 0.01), rng.uniform(0.025, 0.045)))
        b.rod(blades, p, tip, 0.002, 4, 1.0, r2=0.0004)
    leaf = craft.tinted(LEAF_CUP, 0.75, 0.2, 28.0, sheen=0.1)
    M = T(-0.005, 0.0, 0.012) @ R("Z", -18) @ R("Y", -4)
    curled_leaf(b, leaf, 0.13, 0.085, M, cup=0.6, curl=0.18)
    b.rod(paint, M @ Vector((-0.065, 0, 0.002)), M @ Vector((-0.09, 0.004, 0.01)), 0.0022, 4, lc(el.shade(LEAF_CUP, 0.55)))  # stalk
    # the raindrop sitting in the cup: clear and pale, a bright highlight, a darker rim where it meets the leaf
    drop = craft.tinted(H(0x9FB8D6), 0.08, 0.04, 6.0, sheen=0.4)
    blob(b, drop, (0.0, 0.0, 0.0), (0.018, 0.0155, 0.0105), 1.0, M @ T(-0.004, 0.0, 0.007), 16, 7, squash_top=0.85)
    blob(b, craft.tinted(H(0xD9E6F4), 0.1, 0.04, 6.0), (0.0, 0.0, 0.0), (0.011, 0.009, 0.004), 1.0, M @ T(-0.007, -0.003, 0.0135), 12, 4)
    blob(b, paint, (0.0, 0.0, 0.0), (0.0055, 0.004, 0.002), lc(H(0xFFFFFF)), M @ T(-0.011, -0.006, 0.0185), 8, 3)
    blob(b, paint, (0.0, 0.0, 0.0), (0.0022, 0.0018, 0.001), lc(H(0xFFFFFF)), M @ T(0.004, 0.007, 0.0175), 6, 3)
    return b.finish(model_name("leaf_cup"))


# --- owl crest ------------------------------------------------------------------------------------------------------

def owl_outline(h=0.07):
    """A small round owl seen from the front: an egg of a body, a crown dipping between two ear tufts: (x, z),
    counter-clockwise from the bottom."""
    rx, rz = 0.31 * h, 0.5 * h

    def at(deg):
        a = math.radians(deg)
        return (rx * math.cos(a), rz * math.sin(a) * (1.0 if deg < 0 or deg > 180 else 0.92))
    pts = [at(a) for a in range(-90, 41, 10)]
    pts += [(rx * 0.66, rz * 1.16), (rx * 0.36, rz * 0.86), (0.0, rz * 0.8), (-rx * 0.36, rz * 0.86), (-rx * 0.66, rz * 1.16)]
    pts += [at(a) for a in range(140, 261, 10)]
    return pts


def build_owl_crest(craft):
    b = Builder(1104)
    b.part = None
    wood = craft.timber(WOOD, grain="X", wear=0.6)
    paint = craft.paint()
    # a weathered board: 0.32 x 0.15, 2 cm thick, its back on y = 0 (the skirting it is fixed to), front -Y
    W, Hh, D = 0.32, 0.15, 0.02
    b.box(wood, (W, D, Hh), (0.0, -D / 2, 0.0), bevel=0.004, tint=1.0)
    for x in (-0.13, 0.13):  # two old nail heads
        b.cyl(paint, 0.0045, 0.003, T(x, -D - 0.0012, 0.045) @ R("X", 90), segments=8, tint=lc(H(0x3A3036)))
    # the carving: the owl's outline cut in (a dark recess with a lighter cut edge), its face disc, eyes, beak, wings
    owl = owl_outline(0.075)
    cx, cz = 0.04, -0.005
    pts = [(cx + x, cz + z) for x, z in owl]
    c1.flat_poly(b, paint, pts, -D - 0.0008, -1, lc(WOOD_DARK))
    inner = [(cx + x * 0.84, cz + z * 0.86 - 0.002) for x, z in owl]
    c1.flat_poly(b, paint, inner, -D - 0.0012, -1, lc(el.shade(WOOD, 0.92)))  # the carved body, a shade under the board
    for s in (-1, 1):  # two round eyes cut deep, rings round them
        ex, ez = cx + s * 0.0115, cz + 0.012
        c1.flat_poly(b, paint, c1.disc_pts(ex, ez, 0.0095, 14), -D - 0.0016, -1, lc(el.shade(WOOD, 1.12)))
        c1.flat_poly(b, paint, c1.disc_pts(ex, ez, 0.0048, 12), -D - 0.002, -1, lc(WOOD_DARK))
        wing = [(cx + s * 0.022, cz - 0.004), (cx + s * 0.019, cz - 0.022), (cx + s * 0.01, cz - 0.03), (cx + s * 0.016, cz - 0.012)]
        c1.flat_poly(b, paint, wing if s < 0 else wing[::-1], -D - 0.0016, -1, lc(WOOD_DARK))
    beak = [(cx - 0.004, cz + 0.004), (cx + 0.004, cz + 0.004), (cx, cz - 0.006)]
    c1.flat_poly(b, paint, beak, -D - 0.0018, -1, lc(WOOD_DARK))
    # a few grain scratches and a knot elsewhere on the board (it is old)
    c1.flat_poly(b, paint, c1.disc_pts(-0.09, -0.02, 0.012, 12, 0.008), -D - 0.0008, -1, lc(el.shade(WOOD_DARK, 1.1)))
    for z, x0, x1 in ((0.05, -0.15, -0.02), (-0.052, -0.06, 0.15), (0.03, 0.09, 0.15)):
        c1.ribbon(b, paint, [(x0, z), (x1, z + 0.003)], 0.0018, lc(el.shade(WOOD, 0.75)), y=-D - 0.0006)
    return b.finish(model_name("owl_crest"))


# --- ladybird -------------------------------------------------------------------------------------------------------

def ladybird(b, craft, M, size=0.022):
    paint = craft.paint()
    red = craft.tinted(H(0xC8342C), 0.35, 0.08, 20.0, sheen=0.2)
    ink = craft.tinted(INK, 0.5, 0.04, 20.0)
    with b.at(M):
        blob(b, red, (0, 0, 0), (size * 0.62, size * 0.5, size * 0.42), 1.0, None, 14, 6, squash_top=1.0)
        blob(b, paint, (size * 0.6, 0, -size * 0.04), (size * 0.22, size * 0.27, size * 0.2), lc(INK), None, 10, 5)  # head
        for s in (-1, 1):
            blob(b, paint, (size * 0.64, s * size * 0.15, size * 0.08), (size * 0.07, size * 0.06, size * 0.05), lc(CREAM), None, 6, 3)
        # the split between the wing cases and seven round black spots
        c1.ribbon(b, paint, [(-size * 0.6, 0.0), (size * 0.42, 0.0)], size * 0.05, lc(INK),
                  M=T(0, 0, size * 0.43) @ R("X", -90), y=0.0, side=-1)
        for (u, v, r) in ((0.0, 0.0, 0.17), (0.2, 0.28, 0.12), (-0.25, 0.3, 0.12), (0.2, -0.28, 0.12), (-0.25, -0.3, 0.12), (-0.48, 0.15, 0.09), (-0.48, -0.15, 0.09)):
            x, y = u * size, v * size
            zz = size * 0.42 * math.sqrt(max(0.0, 1 - (x / (size * 0.62)) ** 2 - (y / (size * 0.5)) ** 2)) + 0.0004
            if u == 0.0:
                continue  # the middle spot would sit on the split
            n = Vector((x / (size * 0.62) ** 2, y / (size * 0.5) ** 2, zz / (size * 0.42) ** 2)).normalized()
            c1._dot(b, ink, Vector((x, y, zz)), n, Vector((1, 0, 0)), r * size)
        legs(b, paint, Vector((0, 0, size * 0.05)), Vector((1, 0, 0)), size * 0.45, 3, INK)


def build_ladybird(craft):
    b = Builder(1105)
    b.part = None
    base(b, craft, TURF, 0.13, 0.095, seed=2.0)
    leaf = craft.tinted(LEAF_OCHRE, 0.75, 0.22, 26.0)
    paint = craft.paint()
    M = T(0.0, 0.0, 0.012) @ R("Z", 24)
    curled_leaf(b, leaf, 0.16, 0.08, M, cup=0.25, curl=0.08)
    c1.ribbon(b, paint, [(-0.075, 0.0), (0.07, 0.0)], 0.0028, lc(el.shade(LEAF_OCHRE, 0.65)), M=M @ R("X", 90), y=-0.0012)
    for t in (-0.03, 0.0, 0.03):
        for s in (-1, 1):
            c1.ribbon(b, paint, [(t, 0.0), (t + 0.022, s * 0.022)], 0.0018, lc(el.shade(LEAF_OCHRE, 0.75)), M=M @ R("X", 90), y=-0.0012 - 0.002 * abs(t))
    b.rod(paint, M @ Vector((-0.08, 0, 0.002)), M @ Vector((-0.105, -0.006, 0.006)), 0.0022, 4, lc(el.shade(LEAF_OCHRE, 0.5)))
    b.part = "Ladybird"
    ladybird(b, craft, M @ T(0.015, 0.004, 0.0035) @ R("Z", 150))
    b.part = None
    return b.finish(model_name("ladybird"))


def ladybird_parts():
    M = T(0.0, 0.0, 0.012) @ R("Z", 24) @ T(0.015, 0.004, 0.0035)
    return {"Ladybird": T(*M.translation)}


# --- bee ------------------------------------------------------------------------------------------------------------

def build_bee(craft):
    b = Builder(1106)
    b.part = None
    paint = craft.paint()
    stem = craft.tinted(LEAF_GREEN, 0.8, 0.15, 30.0)
    # it grows from the planter through its cap, like the planter's own felt flowers: a low clump of felt leaves
    for k, a in enumerate((20, 100, 170, 250, 320)):
        M = T(0.0, 0.0, 0.004 + 0.003 * k) @ R("Z", a) @ R("Y", -12) @ T(0.032, 0, 0)
        curled_leaf(b, craft.felt(el.shade(LEAF_GREEN, 0.8 + 0.06 * (k % 3))), 0.07, 0.034, M, cup=0.35, curl=0.15)
    top = Vector((0.0, 0.0, 0.11))
    b.rod(stem, (0.0, 0.006, 0.0), (0.004, 0.003, 0.06), 0.003, 6, 1.0)
    b.rod(stem, (0.004, 0.003, 0.06), top, 0.0028, 6, 1.0)
    for s, h_ in ((-1, 0.03), (1, 0.05)):  # two leaves on the stem
        M = T(0.002, 0.004, h_) @ R("Z", 90 + s * 70) @ R("X", s * 35) @ T(0.03, 0, 0)
        curled_leaf(b, stem, 0.055, 0.022, M, cup=0.5, curl=0.25)
    # the flower: eleven rounded lilac petals in two rings (never five: a five-petal flower reads as a star), a
    # yellow-ochre middle, tilted a little toward the front
    F = T(*top) @ R("X", 30)  # its face turned toward the front (-Y), where the close shot looks from
    petal = craft.felt(H(0xB79AD6))
    with b.at(F):
        for ring, (n, r0, lift, k) in enumerate(((11, 0.018, 0.0, 1.0), (11, 0.012, 0.003, 0.82))):
            for i in range(n):
                a = 360.0 * (i + 0.5 * ring) / n
                out = [(0.0, -0.006 * k), (0.016 * k, -0.0075 * k), (0.026 * k, 0.0), (0.016 * k, 0.0075 * k), (0.0, 0.006 * k)]
                bm = bmesh.new()
                vs = [bm.verts.new((x, y, lift + 0.15 * x)) for x, y in out]
                f = bm.faces.new(vs)
                bm.normal_update()
                if f.normal.z < 0:
                    f.normal_flip()
                b.add_bm(bm, petal, R("Z", a) @ T(r0 * 0.35, 0, 0), el.shade((1, 1, 1), 0.92 + 0.08 * ((i * 7) % 3) / 2), smooth=False)
        blob(b, craft.felt(H(0xD8A43A)), (0, 0, 0.004), (0.011, 0.011, 0.006), 1.0, None, 12, 5)
        # the bumblebee asleep on the flower's middle: a fuzzy round body in ochre and ink bands, folded wings
        bee = T(0.002, 0.0, 0.016) @ R("Z", 30)
        fuzz = craft.felt(H(0xE0B23E))
        blob(b, fuzz, (0, 0, 0), (0.014, 0.0105, 0.0095), 1.0, bee, 12, 6)
        for x in (-0.004, 0.0065):
            blob(b, craft.felt(INK), (x, 0, 0), (0.0026, 0.0108, 0.0098), 1.0, bee, 12, 6)
        blob(b, craft.felt(INK), (0.0145, 0, -0.001), (0.006, 0.0065, 0.006), 1.0, bee, 10, 5)  # head
        wing = craft.tinted(H(0xDDE4EE), 0.3, 0.05, 6.0, sheen=0.3)
        for s in (-1, 1):
            out = [(0.002, 0.0), (-0.004, s * 0.005), (-0.014, s * 0.007), (-0.016, s * 0.003), (-0.006, 0.0)]
            bm = bmesh.new()
            f = bm.faces.new([bm.verts.new((x, y, 0.0098)) for x, y in out])
            bm.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
            b.add_bm(bm, wing, bee, 1.0, smooth=False)
    return b.finish(model_name("bee"))


# --- mushrooms ------------------------------------------------------------------------------------------------------

def mushroom(b, craft, at, h, r, cap_rgb, lean=0.0, turn=0.0):
    """A little mushroom: a cream stem, a round umbrella cap (a low dome, never a cone), pale gills under it."""
    paint = craft.paint()
    M = T(*at) @ R("Z", turn) @ R("Y", lean)
    b.lathe(paint, [(0.0, 0.0), (r * 0.3, 0.0), (r * 0.24, h * 0.5), (r * 0.2, h), (0.0, h)], 10, M, tint=lc(CREAM))
    cap = craft.felt(cap_rgb)
    prof = [(0.0, h + r * 0.55), (r * 0.45, h + r * 0.5), (r * 0.8, h + r * 0.34), (r, h + r * 0.1), (r * 1.02, h - r * 0.02), (r * 0.9, h - r * 0.05)]
    b.lathe(cap, prof, 16, M, tint=1.0)
    b.lathe(paint, [(r * 0.9, h - r * 0.05), (r * 0.5, h - r * 0.02), (r * 0.2, h + r * 0.02)], 16, M, tint=lc(H(0xD9C9A8)))  # gills


def build_mushrooms(craft):
    b = Builder(1107)
    b.part = None
    base(b, craft, el.blend(MOSS, TURF, 0.45), 0.12, 0.09, top=0.005, seed=4.0)
    blob(b, craft.tinted(WOOD_DARK, 0.9, 0.2, 18.0), (0.04, 0.03, 0.006), (0.06, 0.018, 0.014), 1.0, R("Z", -20), 10, 4)  # a bit of old twig
    mushroom(b, craft, (-0.02, -0.005, 0.006), 0.045, 0.026, H(0xA0583A), lean=-6, turn=20)
    mushroom(b, craft, (0.022, -0.02, 0.006), 0.03, 0.019, H(0xB8703F), lean=10, turn=-30)
    mushroom(b, craft, (-0.045, -0.032, 0.006), 0.018, 0.012, H(0xA6623E), lean=-14, turn=60)
    rng = b.rng
    paint = craft.paint()
    for k in range(9):  # moss tufts
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.03, 0.1)
        blob(b, paint, (r * math.cos(a), r * math.sin(a) * 0.75, 0.008), (0.012, 0.01, 0.006), lc(el.shade(MOSS, rng.uniform(0.85, 1.2))), None, 8, 3)
    return b.finish(model_name("mushrooms"))


# --- frog -----------------------------------------------------------------------------------------------------------

STEP_W, STEP_D, STEP_H = 0.56, 0.34, 0.09  # the new step stone in front of the shed door
STEP_GAP = 0.035  # how high its front edge stands on two small stones (the frog's hollow under it)


def frog_parts():
    return {"FrogEyesOpen": T(0.05, -STEP_D / 2 - 0.005, 0.03), "FrogEyesShut": T(0.05, -STEP_D / 2 - 0.005, 0.03)}


def build_frog(craft):
    b = Builder(1108)
    b.part = None
    stone = craft.tinted(STONE, 0.9, 0.2, 36.0)
    paint = craft.paint()
    # the step: a slab whose back rests on the ground and whose front edge sits on two small stones, a dark hollow under
    bm = bmesh.new()
    w, d, h = STEP_W, STEP_D, STEP_H
    pts = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
    zf, zb = STEP_GAP, 0.0
    lo = [bm.verts.new((x, y, zf if y < 0 else zb)) for x, y in pts]
    hi = [bm.verts.new((x, y, (zf if y < 0 else zb) + h)) for x, y in pts]
    bm.faces.new(hi)
    bm.faces.new(lo[::-1])
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((lo[i], lo[j], hi[j], hi[i]))
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.008, offset_type="OFFSET", segments=1, profile=0.5, affect="EDGES")
    b.add_bm(bm, stone, None, 1.0, smooth=False)
    for x in (-w / 2 + 0.07, w / 2 - 0.07):
        blob(b, craft.tinted(STONE_LIGHT, 0.9, 0.2, 30.0), (x, -d / 2 + 0.05, 0.016), (0.05, 0.035, 0.022), 1.0, None, 10, 4)
    # the hollow's dark floor and back wall (never seen as a hole in the ground)
    b.box(paint, (w - 0.2, d * 0.7, 0.004), (0.0, -0.02, 0.002), bevel=0.0, tint=lc(H(0x161118)))
    b.box(paint, (w - 0.2, 0.004, STEP_GAP + 0.01), (0.0, 0.06, STEP_GAP / 2), bevel=0.0, tint=lc(H(0x161118)))
    # the frog: under the front edge, its head and front feet out, its body back in the hollow
    green = craft.felt(H(0x74A64A))
    belly = craft.felt(H(0xC9C07A))
    fx, fy = 0.05, -d / 2 + 0.01
    blob(b, green, (fx, fy + 0.03, 0.014), (0.028, 0.035, 0.014), 1.0, None, 12, 5)  # back
    blob(b, green, (fx, fy - 0.012, 0.012), (0.024, 0.02, 0.012), 1.0, None, 12, 5)  # head
    blob(b, belly, (fx, fy - 0.018, 0.006), (0.02, 0.014, 0.006), 1.0, None, 10, 4)  # chin
    c1.ribbon(b, paint, [(fx - 0.016, 0.0085), (fx, 0.0065), (fx + 0.016, 0.0085)], 0.0016, lc(H(0x2E4A26)), y=fy - 0.0305)  # mouth
    for s in (-1, 1):  # front feet, toes splayed on the ground
        foot = Vector((fx + s * 0.024, fy - 0.022, 0.002))
        b.rod(green, (fx + s * 0.018, fy - 0.006, 0.008), foot, 0.0035, 6, 1.0)
        for t in (-30, 0, 30):
            a = math.radians(t + (90 if s < 0 else 90))
            tip = foot + Vector((math.cos(a) * 0.0 + s * math.sin(math.radians(t)) * 0.008, -0.009 * math.cos(math.radians(t)), 0.0))
            b.rod(green, foot, tip, 0.0016, 4, 1.0)
            blob(b, green, tip, (0.0022, 0.0022, 0.0015), 1.0, None, 6, 3)
    # the eyes: two round bumps on top of the head, open (dark pupils on gold) or shut (green lids)
    ex, ey, ez = fx, fy - 0.008, 0.026
    for s in (-1, 1):
        blob(b, green, (ex + s * 0.012, ey, ez - 0.002), (0.0085, 0.0085, 0.0075), 1.0, None, 10, 5)
    b.part = "FrogEyesOpen"
    for s in (-1, 1):
        blob(b, paint, (ex + s * 0.0125, ey - 0.0045, ez + 0.001), (0.0074, 0.0052, 0.0074), lc(H(0xE8C452)), None, 12, 5)
        blob(b, paint, (ex + s * 0.0125, ey - 0.0094, ez + 0.001), (0.0048, 0.0016, 0.0024), lc(INK), None, 8, 3)
        blob(b, paint, (ex + s * 0.0125 - 0.0018, ey - 0.0106, ez + 0.0028), (0.0013, 0.0007, 0.0013), lc(H(0xFFFFFF)), None, 6, 3)
    b.part = "FrogEyesShut"
    for s in (-1, 1):
        blob(b, green, (ex + s * 0.0125, ey - 0.0045, ez + 0.001), (0.0076, 0.0054, 0.0076), 1.0, None, 10, 5)
        c1.ribbon(b, paint, [(ex + s * 0.0125 - 0.006, ez + 0.0012), (ex + s * 0.0125 + 0.006, ez + 0.0012)], 0.0014, lc(H(0x2E4A26)),
                  y=ey - 0.0102)
    b.part = None
    return b.finish(model_name("frog"))


# --- the export list -------------------------------------------------------------------------------------------------

BUILDERS = {"ants": build_ants, "snail": build_snail, "leaf_cup": build_leaf_cup, "owl_crest": build_owl_crest,
            "ladybird": build_ladybird, "bee": build_bee, "mushrooms": build_mushrooms, "frog": build_frog}


def parts_of(spot):
    return {"ants": ant_parts(), "ladybird": ladybird_parts(), "frog": frog_parts()}.get(spot, {})


def models(Model):
    return [Model(model_name(s), ATLAS, BUILDERS[s], 18.0, ground=False, pivots=parts_of(s)) for s in SPOTS]
