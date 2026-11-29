"""The side alley and the backyards (docs/living-street.md §2.2 "Side alley", "Backyards", §2.3, §3.4 rule 6, §6;
docs/living-street-backyards.md). Placed by `BackyardsLayout` (Core); one shared atlas, `Backyards`.

  SideAlley        origin at the ground on the alley's centre line (Unity x -31.2, z 0): flagstones 2.4 m wide from the
                   lane (z -4.4) to the backyards (z -17.9), raised planter boxes along both house walls with little
                   pumpkins and felt flowers, iron hooks on the walls and paper-lantern festoons strung across at 3.35 m
                   (the lanterns' lowest point 2.83 m: nothing in the camera band, D24), two lantern poles beyond the houses.
  GardenArch       a timber arch over a garden gateway (posts 2.8 m apart, beam at 3.0 m), felt ivy, a lantern under its
                   crown, a jack-o'-lantern at its foot. One in the alley's hedge gap, one at the east garden gate.
  YardFence        a 2 m board fence panel, post at its start, a flat bone-painted cap at 1.2 m (the route's walk: the
                   light caps read as "you can walk here"); YardFencePost closes a run.
  BackFence        the yards' tall boundary panel (2.0 m, dark stained boards); BackFencePost.
  YardGate         a yard gate's leaf, open and swung back along its fence.
  WashingLineA/B   two stout posts 4.4 m apart, a crossarm and a standable top board each, two sagging lines of felt
                   laundry (shirts, socks, towels; jumpers, pyjamas, a striped pillowcase).
  WashingLinePip   Pip's family's moving day: the curtains not yet hung (the house's front windows have none), a rolled
                   rug and a patchwork quilt airing.
  GardenShed       a sage-green clapboard shed with a pent roof (2.55 m at the back, 2.25 m at the door), a lit lantern by
                   the door, pots on a shelf, a rake. WaterButt: a hooped barrel with a lid (a step up).
  PumpkinPatch     a dark soil bed with timber edging, three rows of pumpkins of every size on their vines and felt leaves,
                   a lit jack-o'-lantern in each row, a garden fork, and a wheelbarrow of pumpkins beside it.
  CompostBins      two slatted bins with lids (standable) and a burlap sack in front (a step).
  BoxFort          Pip's moving-box fort: kraft boxes taped up, a doorway cut in one, a flat cardboard roof under a striped
                   blanket, a paper pennant, and a box step.
  SwingTree        an old tree with a long low limb; the `Swing` child (rope and a painted tyre) pivots on the limb.
  PipBackStoop     Pip's back door on her house's back wall: a green door with lit panes, a lamp, a two-step stoop, a
                   doormat, flattened boxes tied with string, a potted plant and a pair of small purple boots.
  GardenLantern    a paper lantern on a short iron post (the ground path's lights). GardenStones: a cluster of flat stones.

Reserved looks (§3.4 rule 6): no cloth silver, no lavender, no owl, fox, moth, moon, star, bell or bat motif, no lit high
window; nothing white and sheet-like that could read as a ghost costume (the laundry is warm colours and stripes). Glow
parts: `PaperLantern_Glow` (0.9), `Lamp_Glow` (1.3), `Face_Glow` (1.8), `RoomCard_Glow` (1.2), all under the attic window.
Conventions: metres, Z up, front toward -Y (Unity -Z), Unity x, z = Blender x, y.
"""
import math

from mathutils import Vector

import env_lib as el
import lane_houses as lh
import maple as mp
import props as pr
from env_lib import E, H, R, S, T, lc, shade

ATLAS = "Backyards"

# BackyardsLayout (Core) mirrored for the builders
ALLEY_X = -31.2
ALLEY_HALF = 1.2
ALLEY_NORTH, ALLEY_MOUTH = -4.4, -17.9
CEDAR_EAST, SALTBOX_WEST = -33.0, -29.6
HOUSE_BACK, ARCH_Z = -12.45, -13.5
FENCE_NORTH = -13.9
FESTOONS = (-5.5, -7.7, -9.9, -12.0, -15.6, -17.6)
FESTOON_Y, FESTOON_SAG, LANTERN_DROP = 3.35, 0.28, 0.24
POLE_W, POLE_E = -32.95, -29.45
PLANTER_N, PLANTER_S, PLANTER_TOP = -5.0, -12.2, 0.45
ARCH_HALF, ARCH_BEAM = 1.4, 3.0
FENCE_TOP, BACK_TOP, CAP_W, PANEL = 1.2, 2.0, 0.3, 2.0
POST_TOP, POST_CAP, LINE_HALF, LINE_Y = 2.2, 0.25, 2.2, 2.05
SHED_HX, SHED_HY, SHED_WALL = 1.35, 1.25, 2.2
SHED_ROOF = (-1.5, 1.5, -1.4, 1.4)  # x0, x1, y0 (front), y1 (back), relative to the shed's centre
ROOF_FRONT, ROOF_BACK = 2.25, 2.55
BUTT_TOP, BUTT_R = 0.95, 0.33
PATCH_HX, PATCH_HY = 3.75, 3.6
ROWS = (2.2, 0.0, -2.2)
BIN_HALF, BIN_GAP, BIN_TOP = 0.5, 0.1, 1.0
FORT_HX, FORT_HY, FORT_TOP, FORT_STEP = 0.75, 0.65, 1.15, 0.5
SWING_X, SWING_Z, ROPE = -2.3, 3.0, 2.25
TYRE_R = 0.4
FLOOR = 0.6
STOOP_HALF, STOOP_LANDING, STOOP_TREAD = 0.7, 0.9, 0.3
LANTERN_TOP = 1.15

# colours
FENCE_WOOD = H(0x8A5A3C)
CAP_PAINT = H(0xE6C27E)  # warm wheat: the walkable caps read gold under the moon, never silver
BACK_WOOD = H(0x4A3446)
SHED_GREEN = H(0x6F8F6A)
SOIL = H(0x3A2A2E)
KRAFT = H(0xC08A50)
DOOR_GREEN = H(0x5E9A3C)
LANTERN_COLOURS = (H(0xFFB561), H(0xFFD877), H(0xFF9A7A), H(0xC9E58A))
LAUNDRY = (E["orange"], H(0x7A3E6E), E["candy"], E["green"], H(0xC9442E), H(0x5B8FA8), H(0xD98AA0), H(0x5B3A7A))


def paints(craft):
    return {
        "wood": craft.timber(FENCE_WOOD, "Z", wear=0.35, bare=E["timber_dark"]),
        "wood_x": craft.timber(FENCE_WOOD, "X", wear=0.3, bare=E["timber_dark"]),
        "cap": craft.timber(CAP_PAINT, "X", wear=0.45, bare=E["timber"]),
        "back": craft.timber(BACK_WOOD, "Z", wear=0.15, bare=E["timber_dark"]),
        "back_x": craft.timber(BACK_WOOD, "X", wear=0.15, bare=E["timber_dark"]),
        "post": craft.timber(H(0x7A5236), "Z", wear=0.3, bare=E["timber_dark"]),
        "shed": craft.timber(SHED_GREEN, "X", wear=0.35, bare=E["timber"]),
        "shed_z": craft.timber(SHED_GREEN, "Z", wear=0.35, bare=E["timber"]),
        "trim": craft.timber(E["bone_dim"], "Z", wear=0.5, bare=E["timber_dark"]),
        "trim_x": craft.timber(E["bone_dim"], "X", wear=0.5, bare=E["timber_dark"]),
        "felt_roof": craft.tinted(H(0x3E3058), 0.92, 0.3, 6.0),
        "door": craft.timber(DOOR_GREEN, "Z", wear=0.35, bare=E["timber_dark"]),
        "stone": craft.tinted(H(0x6A5C72), 0.92, 0.35, 5.0),
        "flag": craft.tinted(H(0x6E6478), 0.9, 0.3, 4.0),
        "gravel": craft.tinted(H(0x4E4458), 0.95, 0.5, 18.0),
        "soil": craft.tinted(SOIL, 0.97, 0.4, 9.0),
        "grass": craft.tinted(H(0x2B4E46), 0.95, 0.3, 6.0),
        "felt": craft.tinted((1.0, 1.0, 1.0), 0.95, 0.22, 24.0, sheen=0.3),
        "paint": craft.paint(), "paper": craft.paper_white(),
        "iron": craft.tinted(E["ink"], 0.5, 0.1, 6.0),
        "kraft": craft.tinted(KRAFT, 0.9, 0.25, 7.0),
        "rubber": craft.tinted(H(0x2C2630), 0.7, 0.2, 8.0),
        "rope": craft.tinted(H(0xC9A36A), 0.9, 0.3, 30.0),
        "leaf_felt": craft.tinted(H(0x3F6B3A), 0.95, 0.3, 9.0),
        "burlap": craft.tinted(H(0x9C7A4E), 0.95, 0.4, 25.0),
        "lamp": craft.glow(H(0xFFC27A), 2.0),
        "pane": craft.glow(H(0xFFCF8A), 1.6),
    }


def _lantern_glow(craft, i):
    return craft.glow(LANTERN_COLOURS[i % len(LANTERN_COLOURS)], 1.8)


def paper_lantern(b, craft, P, pos, i, s=1.0):
    """A round paper lantern hanging from `pos` (its hook): ink caps, a glowing ribbed body (`PaperLantern_Glow`)."""
    x, y, z = pos
    b.rod(P["iron"], (x, y, z), (x, y, z - 0.04 * s), 0.005, 4, 1.0)
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "PaperLantern"
    prof = [(0.0, -0.12), (0.075, -0.112), (0.115, -0.05), (0.12, 0.0), (0.115, 0.05), (0.075, 0.112), (0.0, 0.12)]
    b.lathe(_lantern_glow(craft, i), [(r * s, zz * s) for r, zz in prof], 8, T(x, y, z - 0.17 * s), radial=lambda a, k: 1 - 0.05 * abs(math.cos(4 * a)))
    b.glow_tag = prev
    for dz in (-0.04, -0.3):
        b.cyl(P["iron"], 0.045 * s, 0.025 * s, T(x, y, z + dz * s), segments=8, tint=1.0)


def festoon(b, craft, P, a, c, sag, count, start=0):
    """A line from `a` to `c` with paper lanterns hanging along it."""
    pts = el.catenary(a, c, sag, 10)
    for p, q in zip(pts, pts[1:]):
        b.rod(P["paint"], p, q, 0.007, 4, lc(E["bone_dim"]))
    for k in range(count):
        t = (k + 0.5) / count
        p = Vector(a).lerp(Vector(c), t) - Vector((0, 0, sag * 4 * t * (1 - t)))
        paper_lantern(b, craft, P, (p.x, p.y, p.z), start + k, 0.9 + 0.15 * ((k + start) % 2))


def felt_flower(b, P, x, y, z, rgb, r=0.06):
    for k in range(5):
        a = 2 * math.pi * k / 5
        b.box(P["felt"], (r, r * 0.55, 0.012), (x + math.cos(a) * r * 0.6, y + math.sin(a) * r * 0.6, z), bevel=0, rot=R("Z", math.degrees(a)), tint=lc(rgb))
    b.cyl(P["felt"], r * 0.32, 0.02, T(x, y, z + 0.008), segments=6, tint=lc(E["candy"]))


def planter(b, craft, P, x0, x1, y0, y1, seed):
    """A raised timber planter box with soil, little pumpkins, felt flowers and greenery (all under 0.75 m)."""
    rng = b.rng
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    for side in (-1, 1):
        b.box(P["wood_x"], (w, 0.05, PLANTER_TOP), (cx, cy + side * (d / 2 - 0.025), PLANTER_TOP / 2), bevel=0.01)
    n = max(2, round(d / 1.2))
    for k in range(n + 1):
        y = y0 + k * d / n
        b.box(P["wood"], (w, 0.06 if 0 < k < n else 0.05, PLANTER_TOP), (cx, min(max(y, y0 + 0.025), y1 - 0.025), PLANTER_TOP / 2), bevel=0.01, tint=b.vary(0.8, 1.0))
    for side in (-1, 1):
        b.box(P["wood"], (0.05, d, PLANTER_TOP), (cx + side * (w / 2 - 0.025), cy, PLANTER_TOP / 2), bevel=0.01)
    b.box(P["cap"], (w + 0.04, d + 0.04, 0.035), (cx, cy, PLANTER_TOP + 0.0175), bevel=0.008, drop=())
    b.box(P["soil"], (w - 0.06, d - 0.06, 0.02), (cx, cy, PLANTER_TOP - 0.03), bevel=0, drop=("-z",))
    y = y0 + 0.35
    k = seed
    while y < y1 - 0.3:
        kind = k % 4
        if kind == 0:
            pr.pumpkin(b, craft, rng.uniform(0.09, 0.13), 0.78, T(cx + rng.uniform(-0.05, 0.05), y, PLANTER_TOP - 0.03), style=None,
                       rgb=(E["orange"], H(0xF2A23A), H(0xE8C66A))[k % 3], per_lobe=2)
        elif kind == 1:
            for j in range(3):
                felt_flower(b, P, cx + rng.uniform(-0.08, 0.08), y + rng.uniform(-0.12, 0.12), PLANTER_TOP + rng.uniform(0.12, 0.26),
                            (E["orange"], H(0xC9442E), E["candy"], H(0xD98AA0))[(k + j) % 4])
                b.rod(P["leaf_felt"], (cx, y, PLANTER_TOP - 0.02), (cx + rng.uniform(-0.06, 0.06), y + rng.uniform(-0.1, 0.1), PLANTER_TOP + 0.2), 0.012, 4)
        elif kind == 2:
            for j in range(4):
                a = rng.uniform(0, 2 * math.pi)
                b.box(P["leaf_felt"], (0.16, 0.08, 0.012), (cx + math.cos(a) * 0.05, y + math.sin(a) * 0.05, PLANTER_TOP + 0.04 + j * 0.02), bevel=0,
                      rot=R("Z", math.degrees(a)) @ R("X", 25), tint=b.vary(0.8, 1.15))
        else:
            pr.pumpkin(b, craft, 0.12, 0.8, T(cx, y, PLANTER_TOP - 0.03) @ R("Z", 180 if cx > 0 else 0), style=k % 3, per_lobe=2, glow=1.2)
        y += rng.uniform(0.5, 0.75)
        k += 1


def build_alley(craft):
    """SideAlley: origin at the ground on the alley's centre line (world x -31.2, z 0)."""
    b = lh.Builder(201)
    P = paints(craft)
    rng = b.rng
    # flagstones in rows of three or four, a gravel strip at the planters' feet
    y = ALLEY_NORTH
    row = 0
    while y > ALLEY_MOUTH + 1e-3:
        depth = min(rng.uniform(0.55, 0.75), y - ALLEY_MOUTH)
        n = 3 + row % 2
        xs = [-ALLEY_HALF] + sorted(rng.uniform(-ALLEY_HALF + 0.45, ALLEY_HALF - 0.45) for _ in range(n - 1)) + [ALLEY_HALF]
        for a, c in zip(xs, xs[1:]):
            if c - a < 0.2:
                continue
            b.box(P["flag"], (c - a - 0.03, depth - 0.03, 0.04), ((a + c) / 2, y - depth / 2, 0.0), bevel=0.012, tint=b.vary(0.78, 1.12), drop=("-z",))
        y -= depth
        row += 1
    b.box(P["gravel"], (2 * ALLEY_HALF + 0.1, ALLEY_NORTH - ALLEY_MOUTH, 0.02), (0, (ALLEY_NORTH + ALLEY_MOUTH) / 2, -0.012), bevel=0, drop=("-z",), tint=0.9)
    # planters along both house walls
    wx = CEDAR_EAST - ALLEY_X
    ex = SALTBOX_WEST - ALLEY_X
    planter(b, craft, P, wx + 0.05, -ALLEY_HALF, PLANTER_S, PLANTER_N, 0)
    planter(b, craft, P, ALLEY_HALF, ex - 0.05, PLANTER_S, PLANTER_N, 2)
    # festoons: wall hooks between the houses, lantern poles beyond them
    for i, fy in enumerate(FESTOONS):
        if fy > HOUSE_BACK:
            a, c = (wx + 0.04, fy, FESTOON_Y), (ex - 0.04, fy, FESTOON_Y)
            for p, s in ((a, 1), (c, -1)):
                b.box(P["iron"], (0.12, 0.03, 0.03), (p[0] + s * 0.04, fy, FESTOON_Y + 0.02), bevel=0.005, tint=1.0)
                b.box(P["iron"], (0.02, 0.06, 0.1), (p[0] - s * 0.01, fy, FESTOON_Y + 0.02), bevel=0.004, tint=1.0)
        else:
            a, c = (POLE_W - ALLEY_X, fy, FESTOON_Y), (POLE_E - ALLEY_X, fy, FESTOON_Y)
            for p in (a, c):
                b.box(P["post"], (0.12, 0.12, FESTOON_Y + 0.1), (p[0], fy, (FESTOON_Y + 0.1) / 2), bevel=0.015)
                b.lathe(P["iron"], [(0.0, 0.0), (0.08, 0.0), (0.03, 0.08), (0.0, 0.1)], 6, T(p[0], fy, FESTOON_Y + 0.1), tint=1.0)
        festoon(b, craft, P, a, c, FESTOON_SAG, 3, start=i)
    # a couple of things by the house walls further on (low): a watering can and a stack of pots at the planters' ends
    for (px, py) in ((wx + 0.3, PLANTER_S - 0.35), (ex - 0.22, PLANTER_N + 0.0)):
        if py > PLANTER_N - 0.1:
            continue
        b.lathe(P["paint"], [(0.0, 0.0), (0.11, 0.0), (0.12, 0.2), (0.1, 0.22), (0.0, 0.22)], 10, T(px, py, 0), tint=lc(H(0x5B8FA8)))
        b.rod(P["paint"], (px + 0.1, py, 0.15), (px + 0.3, py, 0.3), 0.018, 6, lc(H(0x5B8FA8)))
    for k in range(3):
        b.lathe(craft.tinted(H(0xB8643E), 0.9, 0.2, 8.0), [(0.0, 0.0), (0.09, 0.0), (0.12, 0.13), (0.13, 0.15), (0.0, 0.15)], 10,
                T(ex - 0.2, PLANTER_N + 0.35, 0.13 * k))
    b.finish("SideAlley")


def build_arch(craft):
    """GardenArch: origin at the ground under the arch's centre, posts at x ±1.4, the gateway along y."""
    b = lh.Builder(211)
    P = paints(craft)
    rng = b.rng
    for sx in (-1, 1):
        x = sx * ARCH_HALF
        b.box(P["post"], (0.16, 0.16, ARCH_BEAM + 0.2), (x, 0, (ARCH_BEAM + 0.2) / 2), bevel=0.02)
        for sy in (-1, 1):  # trellis laths either side of each post
            b.box(P["trim"], (0.03, 0.03, ARCH_BEAM - 0.3), (x, sy * 0.12, (ARCH_BEAM - 0.3) / 2 + 0.15), bevel=0.006)
        for k in range(5):
            b.box(P["trim_x"], (0.03, 0.27, 0.03), (x, 0, 0.5 + k * 0.5), bevel=0.006)
    # the beams: two straight ones and a gentle arched board on each face
    for sy in (-1, 1):
        b.box(P["wood_x"], (2 * ARCH_HALF + 0.5, 0.06, 0.16), (0, sy * 0.1, ARCH_BEAM + 0.12), bevel=0.012)
        outline = [(-ARCH_HALF - 0.08, 0.0)] + [(ARCH_HALF * math.cos(math.radians(180 - 180 * i / 12)) * 1.06,
                                                 0.32 * math.sin(math.radians(180 * i / 12)) + 0.05) for i in range(13)] + [(ARCH_HALF + 0.08, 0.0), (ARCH_HALF + 0.08, -0.06), (-ARCH_HALF - 0.08, -0.06)]
        b.prism(P["cap"], outline, 0.04, T(0, sy * 0.1 - (0.04 if sy < 0 else 0), ARCH_BEAM + 0.22), bevel=0.008)
    for k in range(9):
        x = -ARCH_HALF + 0.15 + k * (2 * ARCH_HALF - 0.3) / 8
        b.box(P["wood"], (0.05, 0.36, 0.05), (x, 0, ARCH_BEAM + 0.23), bevel=0.008)
    # felt ivy climbing the posts and along the top
    for sx in (-1, 1):
        for k in range(16):
            z = 0.3 + k * 0.18
            a = rng.uniform(0, 360)
            b.box(P["leaf_felt"], (0.13, 0.11, 0.012), (sx * ARCH_HALF + rng.uniform(-0.1, 0.1), rng.choice((-0.1, 0.1)), z), bevel=0,
                  rot=R("Y", rng.uniform(-30, 30)) @ R("Z", a), tint=b.vary(0.75, 1.2))
    for k in range(22):
        x = rng.uniform(-ARCH_HALF - 0.2, ARCH_HALF + 0.2)
        b.box(P["leaf_felt"], (0.14, 0.12, 0.012), (x, rng.uniform(-0.18, 0.18), ARCH_BEAM + 0.3 + rng.uniform(0, 0.15)), bevel=0,
              rot=R("X", rng.uniform(-40, 40)) @ R("Z", rng.uniform(0, 360)), tint=b.vary(0.75, 1.2))
    # a lantern under the crown (its bottom 2.78 m) and two little ones on the posts
    b.rod(P["iron"], (0, 0, ARCH_BEAM + 0.05), (0, 0, ARCH_BEAM - 0.02), 0.006, 4, 1.0)
    paper_lantern(b, craft, P, (0, 0, ARCH_BEAM - 0.02), 0, 0.8)
    b.finish("GardenArch")


def _post(b, P, x, top, mat=None, cap=True):
    b.box(mat or P["post"], (0.11, 0.11, top + 0.03), (x, 0, (top + 0.03) / 2), bevel=0, drop=("-z",))
    if cap:
        b.lathe(P["cap"], [(0.07, 0.0), (0.07, 0.03), (0.0, 0.08)], 4, T(x, 0, top + 0.03) @ R("Z", 45))


def build_yard_fence(craft):
    """YardFence: a 2 m panel along +x from its post at the origin; boards both faces, a flat cap at 1.2 m."""
    b = lh.Builder(221)
    P = paints(craft)
    _post(b, P, 0.0, FENCE_TOP)
    for z in (0.25, 0.85):
        b.box(P["wood_x"], (PANEL - 0.1, 0.05, 0.08), (PANEL / 2, 0.05, z), bevel=0, drop=("-x", "+x"))
    n = 10
    w = (PANEL - 0.1) / n
    for k in range(n):
        x = 0.05 + (k + 0.5) * w
        top = FENCE_TOP - 0.05
        b.box(P["wood"], (w - 0.025, 0.025, top - 0.04), (x, -0.01, (top - 0.04) / 2 + 0.04), bevel=0, drop=("+z", "-z"), tint=b.vary(0.78, 1.12))
    b.box(P["cap"], (PANEL, CAP_W, 0.05), (PANEL / 2, 0.0, FENCE_TOP - 0.025), bevel=0, drop=("-x", "+x"), tint=b.vary(0.92, 1.04))
    b.finish("YardFence")


def build_yard_post(craft):
    b = lh.Builder(222)
    P = paints(craft)
    _post(b, P, 0.0, FENCE_TOP)
    b.box(P["cap"], (CAP_W, CAP_W, 0.05), (0, 0, FENCE_TOP - 0.025), bevel=0.012)
    b.finish("YardFencePost")


def build_back_fence(craft):
    """BackFence: the yards' tall boundary panel, dark stained boards with a narrow cap at 2.0 m."""
    b = lh.Builder(231)
    P = paints(craft)
    b.box(P["back"], (0.13, 0.13, BACK_TOP + 0.08), (0, 0, (BACK_TOP + 0.08) / 2), bevel=0, drop=("-z",))
    for z in (0.3, 1.0, 1.7):
        b.box(P["back_x"], (PANEL - 0.12, 0.05, 0.09), (PANEL / 2, 0.06, z), bevel=0, drop=("-x", "+x"))
    n = 9
    w = (PANEL - 0.12) / n
    for k in range(n):
        x = 0.06 + (k + 0.5) * w
        top = BACK_TOP - 0.02
        b.box(P["back"], (w - 0.012, 0.03, top), (x, -0.012, top / 2), bevel=0, drop=("-z", "+z"), tint=b.vary(0.78, 1.12))
    b.box(P["back_x"], (PANEL, 0.16, 0.05), (PANEL / 2, 0.0, BACK_TOP + 0.0), bevel=0, drop=("-x", "+x"))
    b.finish("BackFence")


def build_back_post(craft):
    b = lh.Builder(232)
    P = paints(craft)
    b.box(P["back"], (0.13, 0.13, BACK_TOP + 0.08), (0, 0, (BACK_TOP + 0.08) / 2), bevel=0, drop=("-z",))
    b.finish("BackFencePost")


def build_gate(craft):
    """YardGate: the leaf of an open yard gate, hinged at the opening's -x edge and swung back along the fence (-x)."""
    b = lh.Builder(241)
    P = paints(craft)
    gw = 1.2
    with b.at(T(-0.65, -0.1, 0.0) @ R("Z", 180)):
        for z in (0.22, 0.88):
            b.box(P["wood_x"], (gw - 0.04, 0.05, 0.08), (gw / 2, 0.0, z), bevel=0.01)
        n = 8
        for k in range(n):
            x = 0.04 + (k + 0.5) * (gw - 0.08) / n
            top = 1.0 + 0.12 * math.sin(math.pi * (k + 0.5) / n)
            out = [(-0.055, 0.0), (0.055, 0.0), (0.055, top - 0.05), (0.0, top), (-0.055, top - 0.05)]
            b.prism(P["cap"], out, 0.025, T(x, -0.04, 0.05), bevel=0.006)
        brace = math.degrees(math.atan2(0.6, gw - 0.12))
        b.box(P["wood_x"], (math.hypot(0.6, gw - 0.12), 0.04, 0.07), (gw / 2, 0.03, 0.55), bevel=0.01, rot=R("Y", -brace))
        # a little painted pumpkin on the leaf
        b.disc(P["paint"], 0.09, 0.008, T(gw / 2, -0.05, 0.6) @ R("X", 90) @ S(1.2, 1.0, 1.0), tint=lc(E["orange"]))
        b.box(P["paint"], (0.025, 0.008, 0.05), (gw / 2, -0.054, 0.71), bevel=0, tint=lc(H(0x5E7A32)))
        for z in (0.22, 0.88):
            b.box(P["iron"], (0.16, 0.015, 0.04), (0.06, -0.035, z), bevel=0.004, tint=1.0)
    b.finish("YardGate")


# --- washing lines ----------------------------------------------------------------------------------------------

def _line_post(b, P, x):
    b.box(P["post"], (0.16, 0.16, POST_TOP - 0.06), (x, 0, (POST_TOP - 0.06) / 2), bevel=0.018)
    b.box(P["wood"], (0.12, 0.7, 0.1), (x, 0, LINE_Y), bevel=0.014)
    for sy in (-1, 1):  # braces under the arm
        b.box(P["wood"], (0.06, 0.36, 0.06), (x, sy * 0.14, LINE_Y - 0.17), bevel=0.008, rot=R("X", sy * 40))
    b.box(P["cap"], (2 * POST_CAP, 2 * POST_CAP, 0.06), (x, 0, POST_TOP - 0.03), bevel=0.014)
    b.box(P["post"], (0.22, 0.22, 0.12), (x, 0, 0.06), bevel=0.012, tint=0.8)  # the foot


def _garment(b, P, kind, pos, rgb, yaw=0.0, k=0):
    """One piece of felt laundry pegged on the line at `pos` (its top), hanging down (-z)."""
    shapes = {
        "shirt": [(-0.22, 0.0), (0.22, 0.0), (0.32, -0.12), (0.22, -0.2), (0.19, -0.56), (-0.19, -0.56), (-0.22, -0.2), (-0.32, -0.12)],
        "sock": [(-0.05, 0.0), (0.05, 0.0), (0.05, -0.26), (0.14, -0.32), (0.13, -0.38), (-0.04, -0.38), (-0.05, -0.32)],
        "towel": [(-0.26, 0.0), (0.26, 0.0), (0.26, -0.5), (-0.26, -0.5)],
        "trousers": [(-0.2, 0.0), (0.2, 0.0), (0.21, -0.62), (0.04, -0.62), (0.0, -0.22), (-0.04, -0.62), (-0.21, -0.62)],
        "jumper": [(-0.24, 0.0), (0.24, 0.0), (0.42, -0.08), (0.42, -0.22), (0.24, -0.16), (0.22, -0.52), (-0.22, -0.52), (-0.24, -0.16),
                   (-0.42, -0.22), (-0.42, -0.08)],
        "dress": [(-0.14, 0.0), (0.14, 0.0), (0.17, -0.2), (0.3, -0.6), (-0.3, -0.6), (-0.17, -0.2)],
        "pillow": [(-0.3, 0.0), (0.3, 0.0), (0.3, -0.4), (-0.3, -0.4)],
        "curtain": [(-0.36, 0.0), (0.36, 0.0), (0.38, -0.66), (-0.38, -0.66)],
    }
    out = shapes[kind]
    M = T(*pos) @ R("Z", yaw) @ R("X", b.rng.uniform(-6, 6))
    b.prism(P["felt"], out, 0.014, M @ T(0, -0.007, 0), tint=lc(rgb), bevel=0.004)
    if kind in ("towel", "pillow", "curtain", "jumper"):  # stripes
        bot = min(zz for _, zz in out)
        for j in range(3 if kind != "curtain" else 4):
            zz = -0.1 - j * (abs(bot) - 0.12) / (3 if kind != "curtain" else 4)
            hw = max(abs(x) for x, z_ in out) - 0.02
            b.box(P["felt"], (2 * hw, 0.018, 0.04), (0, 0.0, zz), M=M, bevel=0, tint=lc(shade(rgb, 0.6) if j % 2 == 0 else E["bone_dim"]))
    for s in (-1, 1):  # two pegs
        hw = min(0.18, max(abs(x) for x, _ in out) - 0.03)
        b.box(P["paint"], (0.02, 0.03, 0.08), (s * hw, -0.012, 0.015), M=M, bevel=0, tint=lc(H(0xC9A36A)))


def build_washing(craft, name, kind):
    """WashingLineA/B/Pip: origin at the line's centre on the ground, posts at x ±2.2, two lines at y ±0.25."""
    b = lh.Builder(251 + ("A", "B", "Pip").index(kind))
    P = paints(craft)
    rng = b.rng
    for sx in (-1, 1):
        _line_post(b, P, sx * LINE_HALF)
    sag = 0.24
    lines = []
    for sy in (-1, 1):
        a, c = (-LINE_HALF + 0.06, sy * 0.3, LINE_Y), (LINE_HALF - 0.06, sy * 0.3, LINE_Y)
        pts = el.catenary(a, c, sag, 12)
        for p, q in zip(pts, pts[1:]):
            b.rod(P["paint"], p, q, 0.007, 4, lc(E["bone_dim"]))
        lines.append((a, c))
    # a peg bag on the first post
    b.box(P["felt"], (0.2, 0.08, 0.22), (-LINE_HALF + 0.16, -0.12, LINE_Y - 0.25), bevel=0.02, tint=lc(H(0x7A3E6E)))
    b.rod(P["iron"], (-LINE_HALF + 0.08, -0.12, LINE_Y - 0.12), (-LINE_HALF + 0.24, -0.12, LINE_Y - 0.12), 0.006, 4, 1.0)

    def on(line, t):
        a, c = lines[line]
        p = Vector(a).lerp(Vector(c), t) - Vector((0, 0, sag * 4 * t * (1 - t)))
        return (p.x, p.y, p.z)
    if kind == "A":
        plan = [(0, 0.16, "shirt"), (0, 0.34, "sock"), (0, 0.44, "sock"), (0, 0.62, "towel"), (0, 0.84, "shirt"),
                (1, 0.2, "towel"), (1, 0.42, "trousers"), (1, 0.62, "sock"), (1, 0.8, "shirt")]
    elif kind == "B":
        plan = [(0, 0.2, "jumper"), (0, 0.46, "pillow"), (0, 0.72, "dress"), (0, 0.88, "sock"),
                (1, 0.14, "sock"), (1, 0.3, "trousers"), (1, 0.56, "jumper"), (1, 0.82, "towel")]
    else:
        plan = [(0, 0.2, "curtain"), (0, 0.42, "curtain"), (1, 0.78, "pillow"), (1, 0.18, "jumper")]
    for i, (line, t, garment) in enumerate(plan):
        _garment(b, P, garment, on(line, t), LAUNDRY[(i * 3 + ("A", "B", "Pip").index(kind)) % len(LAUNDRY)], rng.uniform(-4, 4))
    if kind == "Pip":
        # the curtains are the house's (orange and plum check), the quilt a patchwork, the rug rolled over both lines
        for t in (0.62, 0.66):
            pass
        qx = on(0, 0.66)
        cols = (E["orange"], H(0x7A3E6E), E["candy"], H(0x5B8FA8), E["green"], H(0xC9442E))
        for side in (-1, 1):  # the quilt folded over line 0: a patchwork on both faces
            for r in range(3):
                for cidx in range(4):
                    x = qx[0] - 0.36 + 0.18 * (cidx + 0.5)
                    z = qx[2] - 0.02 - 0.18 * (r + 0.5)
                    b.box(P["felt"], (0.17, 0.02, 0.17), (x, qx[1] + side * 0.03, z), bevel=0.004, tint=lc(cols[(r * 2 + cidx + (side > 0)) % len(cols)]))
        b.rod(P["felt"], (qx[0] - 0.37, qx[1], qx[2] + 0.005), (qx[0] + 0.37, qx[1], qx[2] + 0.005), 0.035, 8, lc(E["orange"]))
        # the rug, rolled and laid across both lines
        rx = on(1, 0.48)
        with b.at(T(rx[0], 0.0, rx[2] + 0.11) @ R("X", 90)):
            b.cyl(P["felt"], 0.11, 0.9, segments=12, tint=lc(H(0xC9442E)))
            for k in range(-2, 3):
                b.cyl(P["felt"], 0.113, 0.06, T(0, 0, k * 0.16), segments=12, tint=lc(E["candy"] if k % 2 else E["bone_dim"]))
    b.finish(name)


# --- the shed, the butt, the patch, the bins, the fort ------------------------------------------------------------

def build_shed(craft):
    """GardenShed: origin at the ground under the shed's centre, door (south) toward -y, the pent roof high at the back."""
    b = lh.Builder(261)
    P = paints(craft)
    hx, hy = SHED_HX, SHED_HY

    def wall_h(y):  # the wall top under the roof's slope
        return SHED_WALL + (y + hy) / (2 * hy) * (ROOF_BACK - ROOF_FRONT - 0.05)
    b.box(P["stone"], (2 * hx + 0.1, 2 * hy + 0.1, 0.12), (0, 0, 0.06), bevel=0.02, tint=0.8)
    # clapboards: the front and back as boards, the sides as tapering boards
    for side in (-1, 1):
        y = side * hy
        top = wall_h(y)
        k = 0
        z = 0.12
        while z < top - 0.05:
            h = min(0.19, top - z)
            b.box(P["shed"], (2 * hx, 0.04, h), (0, y + side * 0.01, z + h / 2), bevel=0.008, tint=b.vary(0.86, 1.08), rot=R("X", -side * 3))
            z += 0.17
            k += 1
    for side in (-1, 1):
        x = side * hx
        z = 0.12
        while z < wall_h(hy) - 0.03:
            # a board from front to back, cut to the roof line
            y0, y1 = -hy, hy
            if z > wall_h(-hy):
                y0 = -hy + (z - wall_h(-hy)) / (wall_h(hy) - wall_h(-hy)) * 2 * hy
            h = 0.19
            b.box(P["shed"], (0.04, y1 - y0, min(h, wall_h(hy) - z)), (x + side * 0.01, (y0 + y1) / 2, z + min(h, wall_h(hy) - z) / 2), bevel=0.008,
                  tint=b.vary(0.86, 1.08), rot=R("Y", side * 3))
            z += 0.17
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box(P["trim"], (0.1, 0.1, wall_h(sy * hy)), (sx * (hx + 0.02), sy * (hy + 0.02), wall_h(sy * hy) / 2), bevel=0.012)
    # the door with a little four-pane window (dark inside), a lantern beside it, a horseshoe? (no: a felt wreath of leaves)
    dw, dh = 0.86, 1.85
    b.box(P["trim"], (dw + 0.16, 0.06, dh + 0.1), (-0.25, -hy - 0.04, 0.12 + (dh + 0.1) / 2), bevel=0.012)
    b.box(P["door"], (dw, 0.05, dh), (-0.25, -hy - 0.07, 0.12 + dh / 2), bevel=0.012)
    for z in (0.5, 1.5):
        b.box(P["door"], (dw - 0.1, 0.04, 0.1), (-0.25, -hy - 0.1, 0.12 + z), bevel=0.01, tint=0.85)
    b.box(craft.tinted(H(0x1E2236), 0.3, 0.1, 6.0), (0.4, 0.02, 0.36), (-0.25, -hy - 0.1, 0.12 + 1.45), bevel=0)
    b.box(P["trim"], (0.44, 0.03, 0.04), (-0.25, -hy - 0.115, 0.12 + 1.45), bevel=0)
    b.box(P["trim"], (0.04, 0.03, 0.4), (-0.25, -hy - 0.115, 0.12 + 1.45), bevel=0)
    b.lathe(P["paint"], [(0.0, 0.0), (0.035, 0.0), (0.035, 0.02), (0.0, 0.025)], 8, T(0.08, -hy - 0.12, 1.0) @ R("X", 90), tint=lc(E["brass"]))
    # the lantern on a bracket right of the door (its glass is `Lamp_Glow`)
    lx = 0.6
    b.box(P["iron"], (0.03, 0.22, 0.03), (lx, -hy - 0.1, 1.95), bevel=0.004, tint=1.0)
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "Lamp"
    b.lathe(P["lamp"], [(0.0, -0.1), (0.07, -0.1), (0.085, -0.03), (0.08, 0.05), (0.0, 0.07)], 8, T(lx, -hy - 0.22, 1.78))
    b.glow_tag = prev
    b.lathe(P["iron"], [(0.0, 0.0), (0.1, 0.0), (0.03, 0.07), (0.0, 0.08)], 8, T(lx, -hy - 0.22, 1.85), tint=1.0)
    b.rod(P["iron"], (lx, -hy - 0.22, 1.93), (lx, -hy - 0.22, 1.86), 0.006, 4, 1.0)
    # a shelf of pots by the door and a rake leaning on the east wall
    b.box(P["wood_x"], (0.5, 0.2, 0.04), (-1.0, -hy - 0.14, 0.95), bevel=0.006)
    for k, rgb in enumerate((H(0xB8643E), H(0xA85A3A), H(0xC27048))):
        b.lathe(craft.tinted(rgb, 0.9, 0.2, 8.0), [(0.0, 0.0), (0.05, 0.0), (0.065, 0.1), (0.07, 0.11), (0.0, 0.11)], 8, T(-1.15 + k * 0.15, -hy - 0.14, 0.97))
        felt_flower(b, P, -1.15 + k * 0.15, -hy - 0.14, 1.12, (E["orange"], H(0xC9442E), E["candy"])[k], 0.05)
    with b.at(T(hx + 0.08, 0.3, 0.0) @ R("Y", -12)):
        b.rod(P["wood"], (0, 0, 0.0), (0, 0, 1.6), 0.018, 6)
        b.box(P["iron"], (0.04, 0.36, 0.04), (0, 0, 1.6), bevel=0.004, tint=1.0)
        for k in range(7):
            b.box(P["iron"], (0.02, 0.015, 0.09), (0, -0.16 + k * 0.053, 1.66), bevel=0, tint=1.0)
    # the pent roof: a felt-covered deck on rafters, battens across, a fascia; overhangs all round
    x0, x1, y0, y1 = SHED_ROOF
    run = y1 - y0
    pitch = math.degrees(math.atan2(ROOF_BACK - ROOF_FRONT, run))
    with b.at(T(0, (y0 + y1) / 2, (ROOF_FRONT + ROOF_BACK) / 2) @ R("X", pitch)):
        length = run / math.cos(math.radians(pitch))
        b.box(P["felt_roof"], (x1 - x0, length, 0.06), (0, 0, -0.03), bevel=0.012)
        for k in range(6):
            b.box(P["felt_roof"], (x1 - x0 + 0.02, 0.04, 0.025), (0, -length / 2 + 0.25 + k * (length - 0.5) / 5, 0.012), bevel=0.006, tint=0.85)
        for sx in (-1, 1):
            b.box(P["trim_x"], (0.06, length + 0.04, 0.14), (sx * ((x1 - x0) / 2 + 0.02), 0, -0.05), bevel=0.01)
        for sy in (-1, 1):
            b.box(P["trim_x"], (x1 - x0 + 0.08, 0.05, 0.14), (0, sy * (length / 2 + 0.02), -0.05), bevel=0.01)
    b.finish("GardenShed")


def build_butt(craft):
    b = lh.Builder(271)
    P = paints(craft)
    wood = craft.timber(H(0x7A5236), "Z", wear=0.2, bare=E["timber_dark"])
    prof = [(0.0, 0.0), (BUTT_R - 0.03, 0.0), (BUTT_R, 0.15), (BUTT_R + 0.02, BUTT_TOP / 2), (BUTT_R, BUTT_TOP - 0.15), (BUTT_R - 0.03, BUTT_TOP - 0.04),
            (0.0, BUTT_TOP - 0.04)]
    b.lathe(wood, prof, 14)
    for z in (0.12, BUTT_TOP / 2, BUTT_TOP - 0.14):
        r = BUTT_R + (0.025 if abs(z - BUTT_TOP / 2) < 0.1 else 0.008)
        b.ring(P["iron"], r - 0.01, r + 0.012, 0.05, T(0, 0, z - 0.025) @ R("X", 90), segs=16, tint=1.0)
    b.cyl(P["wood_x"], BUTT_R + 0.02, 0.05, T(0, 0, BUTT_TOP - 0.02), segments=14)
    b.box(P["iron"], (0.16, 0.04, 0.03), (0, 0, BUTT_TOP + 0.015), bevel=0.006, tint=1.0)
    b.rod(P["paint"], (BUTT_R - 0.02, 0, 0.2), (BUTT_R + 0.08, 0, 0.2), 0.02, 6, lc(E["brass"]))
    b.finish("WaterButt")


def build_patch(craft):
    """PumpkinPatch: origin at the bed's centre; rows along x at y +2.2, 0, -2.2; the wheelbarrow beyond its east end."""
    b = lh.Builder(281)
    P = paints(craft)
    rng = b.rng
    b.box(P["soil"], (2 * PATCH_HX - 0.1, 2 * PATCH_HY - 0.1, 0.06), (0, 0, 0.0), bevel=0.02, drop=("-z",))
    for side in (-1, 1):  # timber edging
        b.box(P["wood_x"], (2 * PATCH_HX, 0.08, 0.14), (0, side * PATCH_HY, 0.05), bevel=0.012)
        b.box(P["wood"], (0.08, 2 * PATCH_HY, 0.14), (side * PATCH_HX, 0, 0.05), bevel=0.012)
    greens = craft.tinted(H(0x4E7A3A), 0.92, 0.3, 8.0)
    for r, ry in enumerate(ROWS):
        # the vine wandering along the row, big felt leaves on it
        pts = [Vector((-PATCH_HX + 0.4 + k * (2 * PATCH_HX - 0.8) / 10, ry + 0.18 * math.sin(k * 1.7 + r), 0.05)) for k in range(11)]
        for p, q in zip(pts, pts[1:]):
            b.rod(greens, p, q, 0.025, 5)
        for k in range(14):
            p = pts[0].lerp(pts[-1], (k + 0.5) / 14) + Vector((0, rng.uniform(-0.35, 0.35), 0.06))
            size = rng.uniform(0.26, 0.38)
            leaf = [(0.0, 0.0), (0.5 * size, 0.25 * size), (0.42 * size, 0.7 * size), (0.0, size), (-0.42 * size, 0.7 * size), (-0.5 * size, 0.25 * size)]
            b.prism(P["leaf_felt"], leaf, 0.012, T(*p) @ R("Z", rng.uniform(0, 360)) @ R("X", 70 + rng.uniform(-10, 20)), tint=b.vary(0.7, 1.15))
        # pumpkins of every size; one jack-o'-lantern per row, looking toward the path (-y)
        xs = [-PATCH_HX + 0.55 + k * (2 * PATCH_HX - 1.1) / 7 for k in range(8)]
        jack_at = (2, 5, 3)[r]
        for k, x in enumerate(xs):
            rr = rng.uniform(0.14, 0.33)
            rgb = (E["orange"], H(0xF2A23A), E["orange"], H(0xE07A22), H(0xD9C27A), H(0x8DA855))[(k + r) % 6]
            M = T(x + rng.uniform(-0.12, 0.12), ry + rng.uniform(-0.15, 0.15), 0.03) @ R("Z", rng.uniform(-30, 30))
            if k == jack_at:
                prev = getattr(b, "glow_tag", None)
                b.glow_tag = "Face"
                pr.pumpkin(b, craft, 0.27, 0.8, T(x, ry - 0.05, 0.03) @ R("Z", rng.uniform(-15, 15)), style=r, rgb=E["orange"], per_lobe=2, glow=1.6)
                b.glow_tag = prev
            else:
                pr.pumpkin(b, craft, rr, rng.uniform(0.7, 0.85), M, style=None, rgb=rgb, per_lobe=2)
    # a garden fork stuck in the soil
    with b.at(T(PATCH_HX - 0.5, -PATCH_HY + 0.5, 0.0) @ R("Y", 12)):
        b.rod(P["wood"], (0, 0, 0.3), (0, 0, 1.15), 0.016, 6)
        b.box(P["wood_x"], (0.14, 0.03, 0.03), (0, 0, 1.15), bevel=0.004)
        b.box(P["iron"], (0.16, 0.02, 0.04), (0, 0, 0.3), bevel=0.003, tint=1.0)
        for k in range(4):
            b.box(P["iron"], (0.012, 0.012, 0.28), (-0.06 + k * 0.04, 0, 0.15), bevel=0, tint=1.0)
    # the wheelbarrow beyond the east edge (WheelbarrowWood: x PatchHalfX+0.35..+1.05, y -0.95..+0.35)
    wx, wy = PATCH_HX + 0.7, -0.3
    with b.at(T(wx, wy, 0.0)):
        tray = [(-0.32, 0.0), (0.32, 0.0), (0.42, 0.3), (-0.42, 0.3)]
        b.box(craft.tinted(H(0x8E3A30), 0.6, 0.15, 6.0), (0.62, 0.9, 0.06), (0, 0.0, 0.32), bevel=0.02)
        for sx in (-1, 1):
            b.prism(craft.tinted(H(0x8E3A30), 0.6, 0.15, 6.0), [(-0.45, 0.0), (0.45, 0.0), (0.5, 0.28), (-0.5, 0.28)], 0.04,
                    T(sx * 0.31, 0, 0.33) @ R("Z", 90), tint=0.9)
        for sy in (-1, 1):
            b.box(craft.tinted(H(0x8E3A30), 0.6, 0.15, 6.0), (0.62, 0.04, 0.28), (0, sy * 0.45, 0.47), bevel=0.01, tint=0.9)
        with b.at(T(0, -0.62, 0.18) @ R("Y", 90)):
            b.ring(P["rubber"], 0.05, 0.17, 0.08, T(0, -0.04, 0), segs=14, tint=1.0)
        for sx in (-1, 1):
            b.rod(P["wood"], (sx * 0.22, -0.45, 0.3), (sx * 0.28, 0.65, 0.55), 0.025, 6)
            b.rod(P["iron"], (sx * 0.2, 0.25, 0.3), (sx * 0.2, 0.3, 0.0), 0.015, 4, 1.0)
        for k, (px, py) in enumerate(((-0.12, -0.15), (0.14, 0.1), (-0.05, 0.25), (0.1, -0.25))):
            pr.pumpkin(b, craft, (0.17, 0.14, 0.12, 0.13)[k], 0.8, T(px, py, 0.35), style=None, rgb=(E["orange"], H(0xF2A23A), H(0xD9C27A), E["orange"])[k], per_lobe=2)
    b.finish("PumpkinPatch")


def build_bins(craft):
    """CompostBins: origin between the two bins; lids at 1.0 m (standable), a burlap sack in front of the west one."""
    b = lh.Builder(291)
    P = paints(craft)
    rng = b.rng
    for s in (-1, 1):
        cx = s * (BIN_GAP / 2 + BIN_HALF)
        for sy in (-1, 1):
            for k in range(6):
                z = 0.06 + k * 0.155
                b.box(P["wood_x"], (2 * BIN_HALF, 0.04, 0.12), (cx, sy * (BIN_HALF - 0.02), z + 0.06), bevel=0.01, tint=b.vary(0.75, 1.1))
        for sx in (-1, 1):
            for k in range(6):
                z = 0.06 + k * 0.155
                b.box(P["wood"], (0.04, 2 * BIN_HALF - 0.08, 0.12), (cx + sx * (BIN_HALF - 0.02), 0, z + 0.06), bevel=0.01, tint=b.vary(0.75, 1.1))
            for sy in (-1, 1):
                b.box(P["post"], (0.08, 0.08, BIN_TOP - 0.04), (cx + sx * (BIN_HALF - 0.04), sy * (BIN_HALF - 0.04), (BIN_TOP - 0.04) / 2), bevel=0.01)
        # the lid: boards across, with a handle
        for k in range(5):
            b.box(P["cap"], (2 * BIN_HALF + 0.04, 0.2, 0.04), (cx, -BIN_HALF + 0.1 + k * 0.2, BIN_TOP - 0.02), bevel=0.008, tint=b.vary(0.85, 1.05))
        b.box(P["wood_x"], (0.3, 0.05, 0.05), (cx, -BIN_HALF + 0.2, BIN_TOP + 0.02), bevel=0.008)
    # fallen leaves spilling at the bins' feet
    for k in range(18):
        a = rng.uniform(0, 360)
        x = rng.uniform(-1.2, 1.2)
        y = rng.choice((-1, 1)) * rng.uniform(BIN_HALF + 0.02, BIN_HALF + 0.3)
        b.box(P["felt"], (0.1, 0.08, 0.01), (x, y, 0.012), bevel=0, rot=R("Z", a), tint=lc(mp.COLOURS[k % len(mp.COLOURS)]))
    # the sack (CompostSackStep: x -1.1+0.15 .. -0.3, y -0.95 .. -0.5, 0.45 high)
    sx, sy = -0.68, -0.73
    b.lathe(P["burlap"], [(0.0, 0.0), (0.24, 0.0), (0.3, 0.1), (0.3, 0.3), (0.25, 0.42), (0.12, 0.47), (0.0, 0.48)], 10, T(sx, sy, 0.0) @ S(1.35, 0.75, 0.95),
            radial=lambda a, i: 1 + 0.06 * math.cos(3 * a + i))
    b.ring(P["rope"], 0.1, 0.13, 0.04, T(sx, sy, 0.43) @ R("X", 90) @ S(1.3, 1.0, 0.75), segs=10)
    b.finish("CompostBins")


def _box(b, P, size, centre, rot=0.0, tape=True, arrow=False, flap=False):
    """One moving box: kraft card, a tape strip over its top and down its faces, a drawn arrow."""
    w, d, h = size
    x, y, z = centre
    M = T(x, y, z) @ R("Z", rot)
    b.box(P["kraft"], (w, d, h), (0, 0, h / 2), M=M, bevel=0.012, tint=b.vary(0.85, 1.08))
    if tape:
        b.box(P["paint"], (0.07, d + 0.006, 0.004), (0, 0, h + 0.001), M=M, bevel=0, tint=lc(H(0xE8D4A2)))
        for sy in (-1, 1):
            b.box(P["paint"], (0.07, 0.004, 0.18), (0, sy * (d / 2 + 0.002), h - 0.09), M=M, bevel=0, tint=lc(H(0xE8D4A2)))
    if arrow:  # "this way up", drawn in marker
        b.prism(P["paint"], [(-0.03, 0.0), (0.03, 0.0), (0.03, 0.1), (0.07, 0.1), (0.0, 0.18), (-0.07, 0.1), (-0.03, 0.1)], 0.004,
                M @ T(-w * 0.2, -d / 2 - 0.004, h * 0.3), tint=lc(E["ink"]))


def build_fort(craft):
    """BoxFort: origin at the ground under the fort's centre (1.5 x 1.3 m, top 1.15 m), its box step on the south (-y)."""
    b = lh.Builder(301)
    P = paints(craft)
    hx, hy = FORT_HX, FORT_HY
    # the walls: big boxes two high, leaving a doorway on the east side
    lower = [((0.7, 0.62, 0.55), (-0.38, -0.32, 0.0), 2), ((0.7, 0.62, 0.55), (0.38, -0.32, 0.0), -1), ((0.72, 0.62, 0.55), (-0.38, 0.33, 0.0), 1),
             ((0.6, 0.6, 0.55), (0.42, 0.34, 0.0), -2)]
    for size, c, rot in lower:
        _box(b, P, size, c, rot, arrow=c[0] < 0)
    upper = [((0.72, 0.6, 0.52), (-0.38, -0.3, 0.56), -1), ((0.7, 0.62, 0.52), (-0.37, 0.33, 0.56), 2), ((0.66, 0.6, 0.52), (0.4, 0.33, 0.56), 1),
             ((0.66, 0.58, 0.52), (0.4, -0.31, 0.56), -2)]
    for size, c, rot in upper:
        _box(b, P, size, c, rot)
    # a doorway cut in the east lower box: a dark opening with its flap folded out
    b.box(craft.tinted(H(0x2A2030), 0.95, 0.1, 6.0), (0.02, 0.36, 0.42), (0.74, -0.32, 0.21), bevel=0)
    b.box(P["kraft"], (0.02, 0.36, 0.38), (0.86, -0.5, 0.2), rot=R("Z", 60), bevel=0.004)
    # the roof: flattened boxes laid flat, a striped blanket over half of it (the top is level: a place to stand)
    b.box(P["kraft"], (2 * hx + 0.05, 2 * hy + 0.05, 0.04), (0, 0, FORT_TOP - 0.04), bevel=0.01, tint=0.92)
    stripe = craft.striped_cloth(E["orange"], H(0x7A3E6E), 0.18, "Y")
    b.box(stripe, (0.9, 2 * hy + 0.12, 0.02), (-0.33, 0, FORT_TOP - 0.008), bevel=0.006)
    for sy in (-1, 1):
        b.box(stripe, (0.9, 0.02, 0.3), (-0.33, sy * (hy + 0.065), FORT_TOP - 0.15), bevel=0.004, rot=R("X", sy * 8))
    # the pennant on a stick at the north-east corner
    b.rod(P["wood"], (hx - 0.05, hy - 0.05, FORT_TOP - 0.3), (hx - 0.05, hy - 0.05, FORT_TOP + 0.55), 0.012, 5)
    b.prism(P["felt"], [(0.0, 0.0), (0.0, 0.2), (0.32, 0.1)], 0.01, T(hx - 0.05, hy - 0.05, FORT_TOP + 0.33), tint=lc(E["green"]))
    # the box step on the south
    _box(b, P, (0.6, 0.6, FORT_STEP), (0.0, -hy - 0.3, 0.0), 0.0, arrow=True)
    b.finish("BoxFort")


# --- the swing tree ----------------------------------------------------------------------------------------------

def build_swing_tree(craft):
    """SwingTree: origin at the trunk's base; the limb reaches west (-x) to the rope at (-2.3, 0, 3.0); the `Swing`
    child (rope and tyre) turns on that pivot."""
    b = lh.Builder(311)
    P = paints(craft)
    rng = b.rng
    trunk = mp.bark(craft, "trunk")
    limb = mp.bark(craft, "limb")
    # the trunk: a slight lean east, flared at the foot
    prof = [(0.46, -0.05), (0.38, 0.15), (0.32, 0.5), (0.29, 1.2), (0.27, 2.0), (0.25, 2.7), (0.23, 3.3), (0.2, 3.9), (0.15, 4.5), (0.08, 4.9)]
    bm_pts = []
    b.lathe(trunk, prof, 14, T(0.0, 0.0, 0.0) @ R("Y", 3), radial=lambda a, i: 1 + (0.25 if i == 0 else 0.0) * max(0.0, math.cos(3 * a)) ** 4)
    # the long low limb west, rising a little at its end; the rope hangs from it at x -2.3
    pts = [Vector((0.0, 0.0, 2.55)), Vector((-0.7, 0.03, 2.85)), Vector((-1.5, 0.0, 3.02)), Vector((-2.3, -0.02, 3.12)), Vector((-3.0, 0.05, 3.35)),
           Vector((-3.4, 0.1, 3.7))]
    radii = [0.17, 0.14, 0.12, 0.1, 0.07, 0.035]
    mp._tube(b, limb, pts, radii, (0.95, 0.95, 0.95))
    # branches into the crown
    for start, end, r0 in (((0.05, 0.0, 3.3), (1.2, 0.4, 4.6), 0.12), ((0.0, 0.0, 3.9), (-0.8, -0.5, 5.2), 0.1), ((0.1, 0.05, 4.3), (0.6, -0.6, 5.6), 0.08),
                           ((-1.4, 0.0, 3.0), (-1.9, 0.6, 4.2), 0.06), ((0.0, 0.0, 2.9), (1.0, -0.6, 3.8), 0.08)):
        s, e = Vector(start), Vector(end)
        mid = s.lerp(e, 0.5) + Vector((0, 0, 0.2))
        mp._tube(b, limb, [s, mid, e], [r0, r0 * 0.7, r0 * 0.3], (0.95, 0.95, 0.95))
    # a crown of cut-paper maple leaves in a few lobes (kept above the rope and the tyre)
    lobes = [((0.6, 0.1, 4.9), (1.5, 1.2, 0.9)), ((-0.8, -0.3, 5.1), (1.2, 1.1, 0.8)), ((0.3, -0.4, 5.8), (1.0, 0.9, 0.6)),
             ((-2.0, 0.4, 4.1), (0.8, 0.7, 0.5)), ((1.3, -0.5, 3.9), (0.7, 0.7, 0.5))]
    mat = mp.leaf_paper(craft)
    if hasattr(b, "card"):
        prev = (b.card, b.sheet)
        b.card = b.sheet = True
    for (cx, cy, cz), (rx, ry, rz) in lobes:
        n = int(55 * rx * ry)
        for k in range(n):
            while True:
                v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
                if v.length <= 1.0:
                    break
            p = Vector((cx + v.x * rx, cy + v.y * ry, cz + v.z * rz))
            if p.z < 3.45 and abs(p.x - SWING_X) < 0.8:
                continue
            shape = k % 3
            colour = rng.randrange(len(mp.COLOURS))
            size = rng.uniform(0.3, 0.42)
            M = T(*p) @ R("Z", rng.uniform(0, 360)) @ R("X", rng.uniform(-50, 50)) @ S(size / mp.KIT_SIZE)
            b.add_bm(mp.leaf_bm(shape, mp.KIT_SIZE), mat, M, tint=mp._leaf_tint(colour, shape), smooth=False)
    if hasattr(b, "card"):
        b.card, b.sheet = prev
    # a few fallen leaves at the foot
    for k in range(14):
        a = rng.uniform(0, 2 * math.pi)
        r = rng.uniform(0.6, 2.2)
        b.box(P["felt"], (0.11, 0.09, 0.01), (math.cos(a) * r, math.sin(a) * r, 0.012), bevel=0, rot=R("Z", rng.uniform(0, 360)),
              tint=lc(mp.COLOURS[k % len(mp.COLOURS)]))
    # the swing: a knot round the limb, the rope, the tyre (painted candy stripes by its new owner)
    b.part = "Swing"
    top = Vector((SWING_X, 0.0, SWING_Z))
    b.ring(P["rope"], 0.1, 0.14, 0.08, T(SWING_X, -0.04, SWING_Z + 0.12) @ R("Z", 90), segs=10)
    tyre_c = Vector((SWING_X, 0.0, SWING_Z - ROPE))
    b.rod(P["rope"], top + Vector((0, 0, 0.02)), tyre_c + Vector((0, 0, TYRE_R + 0.04)), 0.02, 5)
    for sx in (-1, 1):
        b.rod(P["rope"], tyre_c + Vector((0, 0, TYRE_R + 0.04)), tyre_c + Vector((sx * 0.16, 0, TYRE_R - 0.06)), 0.016, 5)
    with b.at(T(*tyre_c)):
        b.ring(P["rubber"], TYRE_R - 0.21, TYRE_R, 0.2, T(0, -0.1, 0), segs=16, tint=1.0, chamfer=0.05)
        for s in range(8):  # painted candy stripes round its face (its new owner's work)
            a = 2 * math.pi * (s + 0.5) / 8
            col = E["orange"] if s % 2 else E["candy"]
            for face in (-1, 1):
                b.box(P["paint"], (0.09, 0.012, 0.13), (math.cos(a) * (TYRE_R - 0.1), face * 0.101, math.sin(a) * (TYRE_R - 0.1)), bevel=0,
                      rot=R("Y", -math.degrees(a)), tint=lc(col))
    b.part = None
    b.finish("SwingTree")


# --- Pip's back door ---------------------------------------------------------------------------------------------

def build_stoop(craft):
    """PipBackStoop: origin at the foot of the house's back wall under the door's centre, front (the yard) toward -y."""
    b = lh.Builder(321)
    P = paints(craft)
    rng = b.rng
    hw = STOOP_HALF
    deck = craft.timber(H(0x8E6A48), "X", wear=0.3, bare=E["timber_dark"])
    # the landing at the house's floor and two steps down
    n = 6
    for k in range(n):
        y = -STOOP_LANDING + (k + 0.5) * STOOP_LANDING / n
        b.box(deck, (2 * hw, STOOP_LANDING / n - 0.012, 0.04), (0, y, FLOOR - 0.02), bevel=0.006, tint=b.vary(0.82, 1.08))
    b.box(deck, (2 * hw, STOOP_LANDING, FLOOR - 0.04), (0, -STOOP_LANDING / 2, (FLOOR - 0.04) / 2), bevel=0.01, tint=0.6)
    for k in (1, 2):
        y0 = -STOOP_LANDING - STOOP_TREAD * (k - 1)
        top = FLOOR - 0.2 * k
        b.box(deck, (2 * hw - 0.1, STOOP_TREAD, 0.04), (0, y0 - STOOP_TREAD / 2, top - 0.02), bevel=0.006)
        b.box(deck, (2 * hw - 0.1, STOOP_TREAD, top - 0.04), (0, y0 - STOOP_TREAD / 2, (top - 0.04) / 2), bevel=0.008, tint=0.62)
    for sx in (-1, 1):  # a little rail each side of the landing, from the wall to a post at its front
        b.box(P["trim"], (0.08, 0.08, 0.95), (sx * (hw - 0.04), -STOOP_LANDING + 0.04, FLOOR + 0.47), bevel=0.01)
        b.box(P["trim"], (0.07, STOOP_LANDING - 0.04, 0.06), (sx * (hw - 0.04), -STOOP_LANDING / 2, FLOOR + 0.92), bevel=0.008)
        for k in range(1, 4):
            b.box(P["trim"], (0.03, 0.03, 0.88), (sx * (hw - 0.04), -STOOP_LANDING + 0.04 + k * 0.21, FLOOR + 0.46), bevel=0.004)
    # the back door on the wall: casing, a green door with four lit panes, its knob; a lamp beside it
    dw, dh = 0.92, 2.0
    b.box(P["trim"], (dw + 0.2, 0.05, dh + 0.12), (0, -0.03, FLOOR + (dh + 0.12) / 2), bevel=0.012)
    b.box(P["door"], (dw, 0.05, dh), (0, -0.06, FLOOR + dh / 2), bevel=0.012)
    for z in (0.35, 0.8):
        b.box(P["door"], (dw - 0.18, 0.03, 0.32), (0, -0.09, FLOOR + z), bevel=0.012, tint=0.85)
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "RoomCard"
    for px in (-0.17, 0.17):
        for pz in (1.42, 1.74):
            b.box(P["pane"], (0.26, 0.012, 0.26), (px, -0.088, FLOOR + pz), bevel=0)
    b.glow_tag = prev
    b.box(P["trim"], (dw - 0.2, 0.025, 0.05), (0, -0.095, FLOOR + 1.58), bevel=0)
    b.box(P["trim"], (0.05, 0.025, 0.66), (0, -0.095, FLOOR + 1.58), bevel=0)
    b.lathe(P["paint"], [(0.0, 0.0), (0.035, 0.0), (0.035, 0.02), (0.0, 0.03)], 8, T(0.33, -0.09, FLOOR + 1.0) @ R("X", 90), tint=lc(E["brass"]))
    lx = dw / 2 + 0.3
    b.box(P["iron"], (0.1, 0.1, 0.2), (lx, -0.04, FLOOR + 1.9), bevel=0.01, tint=1.0)
    b.glow_tag = "Lamp"
    b.lathe(P["lamp"], [(0.0, -0.12), (0.075, -0.12), (0.09, -0.04), (0.085, 0.05), (0.0, 0.07)], 8, T(lx, -0.16, FLOOR + 1.72))
    b.glow_tag = prev
    b.box(P["iron"], (0.03, 0.14, 0.03), (lx, -0.1, FLOOR + 1.86), bevel=0.004, tint=1.0)
    b.lathe(P["iron"], [(0.0, 0.0), (0.11, 0.0), (0.03, 0.07), (0.0, 0.08)], 8, T(lx, -0.16, FLOOR + 1.8), tint=1.0)
    # a new doormat, flattened boxes tied with string, a potted plant and Pip's small purple boots
    b.box(P["burlap"], (0.7, 0.45, 0.015), (0, -0.4, FLOOR + 0.008), bevel=0.004)
    b.box(P["felt"], (0.5, 0.25, 0.004), (0, -0.4, FLOOR + 0.017), bevel=0, tint=lc(E["orange"]))
    for k in range(4):
        b.box(P["kraft"], (0.62, 0.025, 0.72), (-hw - 0.45 + k * 0.035, -0.12 - k * 0.03, 0.36), bevel=0.004, rot=R("X", -8), tint=b.vary(0.85, 1.05))
    b.box(P["rope"], (0.66, 0.16, 0.015), (-hw - 0.4, -0.18, 0.5), bevel=0, rot=R("X", -8))
    pot = craft.tinted(H(0xB8643E), 0.9, 0.2, 8.0)
    b.lathe(pot, [(0.0, 0.0), (0.12, 0.0), (0.16, 0.24), (0.17, 0.27), (0.0, 0.27)], 10, T(hw - 0.2, -0.25, FLOOR))
    for k in range(7):
        a = 2 * math.pi * k / 7
        b.box(P["leaf_felt"], (0.18, 0.07, 0.012), (hw - 0.2 + math.cos(a) * 0.08, -0.25 + math.sin(a) * 0.08, FLOOR + 0.34 + 0.02 * (k % 3)), bevel=0,
              rot=R("Z", math.degrees(a)) @ R("Y", 35), tint=b.vary(0.8, 1.15))
    boots = craft.tinted(H(0x6E3A8A), 0.6, 0.2, 8.0)
    for k, sx in enumerate((0.38, 0.55)):
        with b.at(T(sx, -STOOP_LANDING - 2 * STOOP_TREAD - 0.25, 0.0) @ R("Z", 12 + 8 * k)):
            b.box(boots, (0.1, 0.2, 0.05), (0, 0.03, 0.025), bevel=0.02)
            b.lathe(boots, [(0.0, 0.0), (0.05, 0.0), (0.052, 0.2), (0.058, 0.22), (0.0, 0.22)], 8, T(0, -0.04, 0.0))
    b.finish("PipBackStoop")


# --- the ground path ---------------------------------------------------------------------------------------------

def build_garden_lantern(craft):
    b = lh.Builder(331)
    P = paints(craft)
    b.rod(P["iron"], (0, 0, -0.05), (0, 0, LANTERN_TOP), 0.025, 6, 1.0)
    b.lathe(P["iron"], [(0.0, 0.0), (0.05, 0.0), (0.035, 0.05), (0.0, 0.06)], 6, T(0, 0, LANTERN_TOP), tint=1.0)
    b.rod(P["iron"], (0, 0, LANTERN_TOP - 0.05), (0.18, 0, LANTERN_TOP + 0.02), 0.012, 4, 1.0)
    b.rod(P["iron"], (0.18, 0, LANTERN_TOP + 0.02), (0.22, 0, LANTERN_TOP - 0.03), 0.008, 4, 1.0)
    paper_lantern(b, craft, P, (0.22, 0, LANTERN_TOP - 0.03), 0, 0.85)
    for k in range(3):  # a ring of felt leaves at its foot
        a = 2 * math.pi * k / 3
        b.box(P["leaf_felt"], (0.14, 0.07, 0.012), (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.04), bevel=0, rot=R("Z", math.degrees(a)) @ R("Y", 30))
    b.finish("GardenLantern")


def build_stones(craft):
    b = lh.Builder(341)
    P = paints(craft)
    for k, (x, y, r) in enumerate(((-0.2, 0.05, 0.24), (0.22, -0.08, 0.2), (0.02, 0.28, 0.14))):
        n = 9
        out = [(r * (1 + 0.12 * math.sin(3 * i + k)) * math.cos(2 * math.pi * i / n), r * (0.85 + 0.1 * math.cos(2 * i)) * math.sin(2 * math.pi * i / n)) for i in range(n)]
        b.prism(P["flag"], out, 0.04, T(x, y, 0.035) @ R("X", -90), tint=b.vary(0.8, 1.1), bevel=0.0)
    b.finish("GardenStones")


def models(Model):
    """The backyards' models for env_export_backyards.py (one atlas)."""
    a = ATLAS
    return [
        Model("SideAlley", a, build_alley, 0.9, min_size=0.012, glow="PaperLantern", ground=False),
        Model("GardenArch", a, build_arch, 1.1, min_size=0.012, glow="PaperLantern", ground=False),
        Model("YardFence", a, build_yard_fence, 1.6, ground=False, min_bevel=0.05),
        Model("YardFencePost", a, build_yard_post, 1.6, ground=False),
        Model("BackFence", a, build_back_fence, 0.9, ground=False, min_bevel=0.05),
        Model("BackFencePost", a, build_back_post, 0.9, ground=False),
        Model("YardGate", a, build_gate, 1.4, ground=False),
        Model("WashingLineA", a, lambda c: build_washing(c, "WashingLineA", "A"), 1.3, min_size=0.012, ground=False),
        Model("WashingLineB", a, lambda c: build_washing(c, "WashingLineB", "B"), 1.3, min_size=0.012, ground=False),
        Model("WashingLinePip", a, lambda c: build_washing(c, "WashingLinePip", "Pip"), 1.4, min_size=0.012, ground=False),
        Model("GardenShed", a, build_shed, 1.0, min_size=0.012, glow="Lamp"),
        Model("WaterButt", a, build_butt, 1.4),
        Model("PumpkinPatch", a, build_patch, 0.9, min_size=0.012, glow="Face", ground=False),
        Model("CompostBins", a, build_bins, 1.0, min_size=0.012),
        Model("BoxFort", a, build_fort, 1.4, min_size=0.012),
        Model("SwingTree", a, build_swing_tree, 0.8, min_size=0.012, ground=False, pivots={"Swing": T(SWING_X, 0.0, SWING_Z)}),
        Model("PipBackStoop", a, build_stoop, 1.4, min_size=0.008, glow="Lamp", ground=False),
        Model("GardenLantern", a, build_garden_lantern, 1.6, glow="PaperLantern", ground=False),
        Model("GardenStones", a, build_stones, 1.0, ground=False),
    ]
