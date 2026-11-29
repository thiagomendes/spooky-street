"""The Green, the corner pocket park at the east end of Lantern Lane (docs/living-street.md §2.2, §2.3, §4.4, §4.6;
docs/living-street-green.md). Placed by `GreenLayout` (Core); one shared atlas, `Green`, and the photo board's own
textures, `PhotoBoard` (its painted face needs its own texels).

  GreenPath      origin at the plaza's centre on the ground (Unity x 55, z 0): flagstones on the lane's axis from the lane's
                 end (x 45.6) to the park gate (x 63.6), 2.6 m wide, and a round plaza of three stone rings (r 3.2).
  PhotoBoard     origin at the ground under the board's centre, front toward -Y (the path): a jig-sawn plywood board 2.8 m wide
                 with a wavy top, three face holes (two at a child's height, one taller), its painted face a lantern parade
                 (photo_board_paint.py) as lit paint (`PhotoPaint_Glow`), two A-frame legs behind it with sandbags.
  AppleTub       origin at the ground under the tub's centre, front toward -Y: a hooped wooden half-barrel of water on a
                 little trestle, six apples floating (children `Apple_0`..`Apple_5`, each pivoted at its centre, for the later
                 bobbing), a striped towel on the rail, a kneeling mat in front and a crate of spare apples to its right.
  GreenWall      origin at the wall's centre, along x: a low fieldstone wall with a flat slab cap at 0.55 m (to sit on), a
                 felt flower bed behind it with little pumpkins and two small lanterns.
  ParkGate       origin at the gate's centre on the ground, the opening along x, front toward -Y (the Green): two dressed
                 stone pillars, a pair of closed iron leaves (children `GateLeafNorth`, `GateLeafSouth`, pivoted on their
                 hinges) with a chain and a little padlock, and the lantern on the north pillar (`Lamp_Glow`).
  ParkRailing    a 2 m panel of iron railings along +x from its post at the origin, on a low stone plinth, spiked tips at
                 1.8 m (never inviting a climb); ParkRailingPost closes a run.
  HollowPark     origin at the railings' line on the ground (Unity x 64, z 0): the park's dark hill rising beyond the railings
                 to its crest (x 80) and the one old tree on it, shrubs at its foot, a path of stones climbing toward the
                 crest, and rows of cut-paper trees beyond the Green's hedges north and south (the park's edge).
  GreenLights    origin as GreenPath: the string lights' posts and festoons (`PaperLantern_Glow` bulbs), the Green's first
                 corner's three posts included, every bulb above the camera band.

Reserved looks (§3.4 rule 6, §6 rule 1): no cloth silver, no lavender foil, no owl, fox, moth, moon, star or bell motif,
no bats, no kites and no wind wheel (case 03's), no lit high window. Glow parts: `PhotoPaint_Glow` (0.55, lit paint),
`Lamp_Glow` (1.3), `PaperLantern_Glow` (0.9), `Face_Glow` (1.8) - all under the attic window.
Conventions: metres, Z up, front toward -Y (Unity -Z), Unity x, z = Blender x, y.
"""
import math
import os
import subprocess
import sys

import bmesh
import bpy
from mathutils import Vector, geometry

import backyards as by
import env_lib as el
import lane_houses as lh
import maple as mp
import props as pr
import west_bend as wb
from env_lib import E, H, R, S, T, lc

HERE = os.path.dirname(os.path.abspath(__file__))
ATLAS = "Green"
BOARD_ATLAS = "PhotoBoard"

# GreenLayout (Core) mirrored for the builders
ORIGIN_X = 55.0
PATH_START, PATH_END, PATH_HALF, PLAZA_R = 45.6, 63.6, 1.3, 3.2
BOARD_HALF, BOARD_TOP, BOARD_T, BOARD_LIFT = 1.4, 2.0, 0.05, 0.06
HOLES = [(-0.78, 1.04), (0.0, 1.32), (0.78, 1.04)]
HOLE_R = 0.13
LEG_DEPTH, LEG_HALF = 0.75, 0.06
PAINT_W, PAINT_H = 2.8, 2.12  # photo_board_paint.py's image covers x -1.4..1.4, z 0..2.12
TUB_R, TUB_RIM, WATER, STAND_TOP, STAND_HALF = 0.45, 0.84, 0.76, 0.42, 0.55
CRATE = (1.05, -0.1)  # local (yaw 180 puts it at GreenLayout.CrateX = TubX - 1.05)
CRATE_TOP = 0.42
WALL_X0, WALL_X1, WALL_HALF, WALL_TOP = 47.4, 62.6, 0.25, 0.55
BED_DEPTH = 0.9
GATE_HALF, PILLAR_HALF, PILLAR_TOP, LEAF_TOP, LANTERN_Y = 1.5, 0.3, 2.55, 2.1, 2.95
RAIL_TOP, RAIL_PANEL = 1.8, 2.0
RAILING_X = 64.0
LIGHTS_Y = 3.6
LIGHT_POSTS = [(39.4, -7.6), (44.4, -7.9), (44.6, -1.0), (47.8, 11.7), (55.0, 11.7), (62.4, 11.7), (47.8, -8.6), (55.0, -8.6),
               (62.4, -8.6)]
LIGHT_SPANS = [(0, 1, 0.3), (1, 2, 0.35), (2, 0, 0.4), (2, 3, 0.5), (2, 6, 0.4), (1, 6, 0.25), (3, 4, 0.35), (4, 5, 0.35), (6, 7, 0.35),
               (7, 8, 0.35), (3, 8, 0.55), (6, 5, 0.55), (4, 7, 0.5)]
BULB_SPACING, BULB_DROP = 0.6, 0.14
HILL_FOOT, HILL_CREST, HILL_BACK, HILL_Z, HILL_HALF, HILL_TOP = 66.0, 80.0, 95.0, 3.0, 24.0, 7.5
HILL_CENTRE, HILL_REACH = 68.0, 27.0  # the footprint: a circle inside the sky's bulge
TREE_X, TREE_Z, TREE_TOP, TREE_CROWN = 78.5, 7.5, 18.5, 4.8
TREELINES = [(46.2, 67.0, 19.8, 7.2, -1), (46.2, 50.0, -15.0, 5.8, 1), (50.0, 67.0, -15.4, 7.2, 1)]  # x0, x1, z, top, faces (+1 north)

BULB_COLOURS = (H(0xFFB561), H(0xFFD877), H(0xFF9A5A), H(0xFF9AB0), H(0xC9E58A))
APPLE_COLOURS = (H(0xC9442E), H(0x9E2A2A), H(0x8DBF3F), H(0xD9572F), H(0xB8C94A), H(0xC9442E))
STONE_WARM = H(0x8A7C8E)
IRON = H(0x2E2A40)


def hill_height(x, z):
    """GreenLayout.HillHeight (world x, z)."""
    if x <= HILL_FOOT:
        return 0.0
    across = max(0.0, 1.0 - (abs(z - HILL_Z) / HILL_HALF) ** 2)
    if x < HILL_CREST:
        front = 0.5 - 0.5 * math.cos(math.pi * (x - HILL_FOOT) / (HILL_CREST - HILL_FOOT))
    else:
        front = max(0.0, 1.0 - ((x - HILL_CREST) / (HILL_BACK - HILL_CREST)) ** 2)
    reach = math.hypot(x - HILL_CENTRE, z)
    edge = max(0.0, min(1.0, (HILL_REACH - reach) / 6.0))
    edge = edge * edge * (3.0 - 2.0 * edge)
    return HILL_TOP * front * (0.55 + 0.45 * across) * edge


def gr_half(x):
    return hill_half_width(x)


def hill_half_width(x):
    return math.sqrt(max(0.0, HILL_REACH ** 2 - (x - HILL_CENTRE) ** 2))


def paints(craft):
    P = wb.paints(craft)
    P.update({
        "flag": craft.tinted(H(0x766C82), 0.9, 0.3, 4.0),
        "plaza": craft.tinted(H(0x8A7E92), 0.88, 0.32, 4.0),
        "warm": craft.tinted(H(0xB39A84), 0.88, 0.3, 4.0),
        "gravel": craft.tinted(H(0x4E4458), 0.95, 0.5, 18.0),
        "dressed": craft.tinted(H(0x7E7490), 0.88, 0.3, 4.5),
        "ply": craft.timber(H(0xC9A06A), "X", wear=0.25, bare=E["timber_dark"]),
        "ply_z": craft.timber(H(0xC9A06A), "Z", wear=0.25, bare=E["timber_dark"]),
        "leg": craft.timber(H(0x8E5E3E), "Z", wear=0.3, bare=E["timber_dark"]),
        "stave": craft.timber(H(0x9A6A42), "Z", wear=0.25, bare=E["timber_dark"]),
        "stave_x": craft.timber(H(0x9A6A42), "X", wear=0.25, bare=E["timber_dark"]),
        "water": craft.tinted(H(0x2C5466), 0.2, 0.2, 7.0),
        "ripple": craft.tinted(H(0x5E8EA0), 0.3, 0.15, 7.0),
        "apple": craft.tinted((1.0, 1.0, 1.0), 0.45, 0.12, 9.0, sheen=0.2),
        "iron": craft.tinted(IRON, 0.5, 0.12, 6.0),
        "brass": craft.tinted(E["brass"], 0.45, 0.15, 6.0),
        "felt": craft.tinted((1.0, 1.0, 1.0), 0.95, 0.22, 24.0, sheen=0.3),
        "leaf_felt": craft.tinted(H(0x3F6B3A), 0.95, 0.3, 9.0),
        "soil": craft.tinted(H(0x3A2A2E), 0.97, 0.4, 9.0),
        "hill": craft.tinted(H(0x22403B), 0.97, 0.3, 3.0, sheen=0.25),
        "shrub": craft.tinted(H(0x1F3A36), 0.97, 0.3, 5.0, sheen=0.3),
        "paper": craft.paper_white(),
        "sack": craft.tinted(H(0x9C7A4E), 0.95, 0.4, 25.0),
        "towel": craft.striped_cloth(E["orange"], E["bone_dim"], 0.08, "X"),
        "mat": craft.striped_cloth(H(0x7A3E6E), E["candy"], 0.1, "X"),
        "post": craft.timber(H(0x7A5236), "Z", wear=0.3, bare=E["timber_dark"]),
        "cable": craft.tinted(E["ink"], 0.7, 0.1, 6.0),
        "lamp": craft.glow(H(0xFFC27A), 2.0),
    })
    return P


# --- the path and the plaza ---------------------------------------------------------------------------------------

def _flat_stone(b, mat, outline, top, depth=0.06, tint=None):
    """A flat stone cut to `outline` (x, y) with its top at `top`."""
    b.prism(mat, outline, depth, T(0, 0, top) @ R("X", -90), tint=tint or b.vary(0.78, 1.12), bevel=0.0)


def _sector(r0, r1, a0, a1, n=4):
    out = [(r0 * math.cos(a0 + (a1 - a0) * k / n), r0 * math.sin(a0 + (a1 - a0) * k / n)) for k in range(n + 1)]
    out += [(r1 * math.cos(a1 - (a1 - a0) * k / n), r1 * math.sin(a1 - (a1 - a0) * k / n)) for k in range(n + 1)]
    return out


def build_path(craft):
    """GreenPath: origin at the plaza's centre on the ground (world x 55)."""
    b = lh.Builder(401)
    P = paints(craft)
    rng = b.rng
    x0, x1 = PATH_START - ORIGIN_X, PATH_END - ORIGIN_X
    x = x0
    row = 0
    while x < x1 - 1e-3:
        depth = min(rng.uniform(0.55, 0.75), x1 - x)
        n = 3 + row % 2
        ys = [-PATH_HALF] + sorted(rng.uniform(-PATH_HALF + 0.45, PATH_HALF - 0.45) for _ in range(n - 1)) + [PATH_HALF]
        for a, c in zip(ys, ys[1:]):
            cx = x + depth / 2
            cy = (a + c) / 2
            if c - a < 0.2 or math.hypot(cx, cy) < PLAZA_R + 0.05:
                continue
            j = 0.015
            _flat_stone(b, P["flag"], [(x + j, a + j), (x + depth - j, a + j), (x + depth - j, c - j), (x + j, c - j)], 0.03)
        x += depth
        row += 1
    # the plaza: a round warm stone in the middle, then three rings of cut stones
    _flat_stone(b, P["warm"], [(0.62 * math.cos(2 * math.pi * k / 16), 0.62 * math.sin(2 * math.pi * k / 16)) for k in range(16)], 0.035)
    for k in range(8):  # a ring of small dark setts round it (a wheel of stones, never a star)
        a = 2 * math.pi * (k + 0.5) / 8
        _flat_stone(b, P["stone"], _sector(0.66, 0.86, a - 0.3, a + 0.3, 2), 0.032)
    rings = [(0.9, 1.75, 10, "plaza"), (1.79, 2.5, 16, "flag"), (2.54, PLAZA_R, 22, "plaza")]
    for r0, r1, n, key in rings:
        off = rng.uniform(0, 1)
        for k in range(n):
            a0 = 2 * math.pi * (k + off) / n + 0.012
            a1 = 2 * math.pi * (k + 1 + off) / n - 0.012
            _flat_stone(b, P[key], _sector(r0, r1, a0, a1, 3), 0.03)
    # gravel under the joints and along the edges
    b.box(P["gravel"], (x1 - x0, 2 * PATH_HALF + 0.12, 0.02), ((x0 + x1) / 2, 0, -0.004), bevel=0, drop=("-z",), tint=0.9)
    b.cyl(P["gravel"], PLAZA_R + 0.06, 0.02, T(0, 0, -0.004), segments=32, tint=0.9)
    # a few fallen paper leaves on the stones
    for k in range(26):
        lx = rng.uniform(x0 + 0.5, x1 - 0.5)
        ly = rng.uniform(-PATH_HALF, PATH_HALF) if abs(lx) > PLAZA_R else rng.uniform(-2.5, 2.5)
        b.box(P["felt"], (0.11, 0.09, 0.008), (lx, ly, 0.066), bevel=0, rot=R("Z", rng.uniform(0, 360)), tint=lc(mp.COLOURS[k % len(mp.COLOURS)]))
    b.finish("GreenPath")


# --- the photo board ------------------------------------------------------------------------------------------------

def board_outline():
    """The board's cut-out outline (x, z), anticlockwise from the bottom left: a wavy top like rolling paper hills."""
    lo, hi = BOARD_LIFT, BOARD_TOP
    pts = [(-BOARD_HALF, lo), (BOARD_HALF, lo)]
    n = 48
    for k in range(n + 1):
        x = BOARD_HALF - 2 * BOARD_HALF * k / n
        z = hi + 0.05 * math.sin(math.pi * 3.0 * (x + BOARD_HALF) / (2 * BOARD_HALF)) ** 2 + 0.03 * math.sin(7.3 * x + 0.4)
        if abs(x) > BOARD_HALF - 0.12:  # round the top corners
            t = (abs(x) - (BOARD_HALF - 0.12)) / 0.12
            z -= 0.12 * (1 - math.sqrt(max(0.0, 1 - t * t)))
        pts.append((x, min(z, PAINT_H - 0.005)))
    return pts


def hole_loop(cx, cz, n=24):
    return [(cx + HOLE_R * math.cos(2 * math.pi * k / n), cz + HOLE_R * math.sin(2 * math.pi * k / n)) for k in range(n)]


def paint_material(craft, path):
    """The painted face: the image by the board's own coordinates, as base colour and as light (lit paint)."""
    mat = bpy.data.materials.new("PhotoPaint")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = nodes["Principled BSDF"]
    coord = nodes.new("ShaderNodeTexCoord")
    split = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coord.outputs["Object"], split.inputs[0])
    u = nodes.new("ShaderNodeMath")
    u.operation = "MULTIPLY_ADD"
    u.inputs[1].default_value, u.inputs[2].default_value = 1.0 / PAINT_W, 0.5
    links.new(split.outputs["X"], u.inputs[0])
    v = nodes.new("ShaderNodeMath")
    v.operation = "MULTIPLY"
    v.inputs[1].default_value = 1.0 / PAINT_H
    links.new(split.outputs["Z"], v.inputs[0])
    uv = nodes.new("ShaderNodeCombineXYZ")
    links.new(u.outputs[0], uv.inputs["X"])
    links.new(v.outputs[0], uv.inputs["Y"])
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(path, check_existing=True)
    tex.extension = "EXTEND"
    links.new(uv.outputs[0], tex.inputs["Vector"])
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 1.0
    bsdf.inputs["Roughness"].default_value = 0.8
    mat["glow"] = 1.0
    return mat


def board_paint_path():
    out = os.environ.get("GREEN_PAINT") or os.path.join(bpy.app.tempdir or "/tmp", "photo_board_paint.png")
    if not os.path.exists(out):
        subprocess.run([sys.executable if "python" in os.path.basename(sys.executable) else "python3",
                        os.path.join(HERE, "photo_board_paint.py"), out, "2048"], check=True)
    return out


def _board_slab(b, mat_front, mat_back, mat_edge, outline, holes):
    """The board with its holes: a filled front (lit paint), a back and the cut edges, from y = -t/2 to y = t/2."""
    loops = [outline] + holes
    tris = geometry.tessellate_polygon([[Vector((x, z, 0.0)) for x, z in loop] for loop in loops])
    flat = [p for loop in loops for p in loop]
    y0, y1 = -BOARD_T / 2, BOARD_T / 2
    for mat, y, flip in ((mat_front, y0, False), (mat_back, y1, True)):
        bm = bmesh.new()
        vs = [bm.verts.new((x, y, z)) for x, z in flat]
        for t in tris:
            face = (vs[t[0]], vs[t[1]], vs[t[2]])
            try:
                f = bm.faces.new(face[::-1] if flip else face)
            except ValueError:
                continue
        # front faces must face -y, the back +y
        for f in bm.faces:
            f.normal_update()
            if (f.normal.y > 0) != flip:
                f.normal_flip()
        b.add_bm(bm, mat, None, tint=(1.0, 1.0, 1.0), smooth=False)
    bm = bmesh.new()
    for loop, inner in ((outline, False), *((h, True) for h in holes)):
        n = len(loop)
        fr = [bm.verts.new((x, y0, z)) for x, z in loop]
        bk = [bm.verts.new((x, y1, z)) for x, z in loop]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((fr[i], fr[j], bk[j], bk[i]) if not inner else (fr[i], bk[i], bk[j], fr[j]))
    for f in bm.faces:
        f.normal_update()
    b.add_bm(bm, mat_edge, None, tint=(1.0, 1.0, 1.0), smooth=False)


def build_board(craft):
    """PhotoBoard: origin at the ground under the board's centre; its painted face toward -y (the path)."""
    b = lh.Builder(411)
    P = paints(craft)
    paint = paint_material(craft, board_paint_path())
    holes = [hole_loop(x, z) for x, z in HOLES]
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "PhotoPaint"
    _board_slab(b, paint, P["ply"], P["ply_z"], board_outline(), holes)
    b.glow_tag = prev
    # battens on the back (they never block the space behind the holes) and the A-frame legs at the two ends
    for z in (0.42, 1.62):
        b.box(P["leg"], (2 * BOARD_HALF - 0.3, 0.035, 0.07), (0, BOARD_T / 2 + 0.0175, z), bevel=0.008)
    for s in (-1, 1):
        x = s * (BOARD_HALF - LEG_HALF - 0.04)
        b.box(P["leg"], (0.08, 0.04, BOARD_TOP - 0.12), (x, BOARD_T / 2 + 0.02, (BOARD_TOP - 0.12) / 2 + 0.02), bevel=0.01)
        top, foot = Vector((x, BOARD_T / 2 + 0.04, 1.28)), Vector((x, LEG_DEPTH, 0.03))
        mid = (top + foot) / 2
        length = (top - foot).length
        ang = math.degrees(math.atan2(foot.y - top.y, top.z - foot.z))
        b.box(P["leg"], (0.07, 0.05, length), tuple(mid), bevel=0.01, rot=R("X", ang))
        b.box(P["leg"], (0.08, LEG_DEPTH + 0.05, 0.06), (x, LEG_DEPTH / 2 + 0.02, 0.03), bevel=0.01)  # the foot rail
        b.lathe(P["sack"], [(0.0, 0.0), (0.12, 0.0), (0.15, 0.05), (0.14, 0.1), (0.07, 0.13), (0.0, 0.135)], 8,
                T(x, LEG_DEPTH - 0.12, 0.06) @ S(1.25, 0.8, 1.0), radial=lambda a, i: 1 + 0.06 * math.cos(3 * a + i))
    b.finish("PhotoBoard")


# --- the apple tub --------------------------------------------------------------------------------------------------

APPLES = [(0.2, 0.12), (-0.16, 0.18), (-0.06, -0.2), (0.24, -0.15), (0.0, 0.02), (-0.26, -0.04)]


def apple(b, P, centre, rgb, k):
    """An apple at `centre` (its middle), a little stem and, on some, a felt leaf."""
    x, y, z = centre
    r = 0.06 + 0.006 * (k % 3)
    prof = [(0.0, -0.92), (0.45, -0.85), (0.85, -0.55), (1.0, -0.05), (0.95, 0.4), (0.7, 0.78), (0.35, 0.86), (0.0, 0.72)]
    b.lathe(P["apple"], [(rr * r, zz * r) for rr, zz in prof], 8, T(x, y, z) @ R("Z", k * 37), tint=lc(rgb),
            radial=lambda a, i: 1 + 0.04 * math.cos(5 * a))
    b.rod(P["leg"], (x, y, z + 0.6 * r), (x + 0.008, y + 0.004, z + 1.25 * r), 0.006, 4)
    if k % 2 == 0:
        b.box(P["leaf_felt"], (0.05, 0.025, 0.004), (x + 0.025, y, z + 1.05 * r), bevel=0, rot=R("Z", 20 + k * 40) @ R("Y", -20))


def build_tub(craft):
    """AppleTub: origin at the ground under the tub's centre, front toward -y (the path)."""
    b = lh.Builder(421)
    P = paints(craft)
    rng = b.rng
    # the trestle: a square top frame on four splayed legs, a rail for the towel on its right side
    h = STAND_TOP
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.rod(P["leg"], (sx * 0.4, sy * 0.4, h - 0.02), (sx * 0.5, sy * 0.5, 0.0), 0.03, 6)
    for s in (-1, 1):
        b.box(P["stave_x"], (0.9, 0.07, 0.06), (0, s * 0.4, h - 0.03), bevel=0.01)
        b.box(P["stave"], (0.07, 0.9, 0.06), (s * 0.4, 0, h - 0.03), bevel=0.01)
    b.box(P["stave_x"], (0.86, 0.86, 0.025), (0, 0, h - 0.07), bevel=0.006, tint=0.75)
    b.rod(P["leg"], (0.5, -0.28, 0.62), (0.5, 0.28, 0.62), 0.016, 6)
    for sy in (-1, 1):
        b.rod(P["leg"], (0.47, sy * 0.28, h - 0.04), (0.5, sy * 0.28, 0.64), 0.016, 6)
    with b.at(T(0.52, 0.0, 0.62)):  # the striped towel folded over the rail
        b.box(P["towel"], (0.03, 0.42, 0.26), (0.0, 0.0, -0.13), bevel=0.006, rot=R("Y", 4))
        b.box(P["towel"], (0.03, 0.42, 0.2), (-0.035, 0.0, -0.1), bevel=0.006, rot=R("Y", -6))
    # the half-barrel: staves, an inner wall, three iron hoops, the water and its ripples
    z0 = h
    prof = [(0.0, 0.0), (TUB_R - 0.06, 0.0), (TUB_R - 0.03, 0.05), (TUB_R + 0.01, 0.2), (TUB_R, TUB_RIM - z0 - 0.03), (TUB_R - 0.02, TUB_RIM - z0),
            (TUB_R - 0.05, TUB_RIM - z0), (TUB_R - 0.05, WATER - z0 - 0.01)]
    b.lathe(P["stave"], prof, 16, T(0, 0, z0), radial=lambda a, i: 1 + (0.012 if i in (2, 3, 4) else 0.0) * math.cos(16 * a))
    for zz in (0.06, (TUB_RIM - z0) / 2, TUB_RIM - z0 - 0.06):
        r = TUB_R + 0.012 if 0.1 < zz < 0.3 else TUB_R - 0.004
        b.ring(P["iron"], r - 0.006, r + 0.014, 0.035, T(0, 0, z0 + zz + 0.0175) @ R("X", 90), segs=16, tint=1.0)
    b.cyl(P["water"], TUB_R - 0.05, 0.01, T(0, 0, WATER - 0.005), segments=16)
    for k, rr in enumerate((0.12, 0.25, 0.34)):
        b.ring(P["ripple"], rr - 0.008, rr + 0.006, 0.002, T(0.03 * k, -0.02 * k, WATER + 0.004) @ R("X", -90), segs=20, tint=b.vary(0.9, 1.1))
    # the floating apples (their own children, pivoted at their centres; the later activity bobs them)
    for k, (ax, ay) in enumerate(APPLES):
        b.part = f"Apple_{k}"
        apple(b, P, (ax, ay, WATER + 0.02), APPLE_COLOURS[k % len(APPLE_COLOURS)], k)
    b.part = None
    # a kneeling mat in front, and the crate of spare apples to the tub's right
    b.box(P["mat"], (0.62, 0.42, 0.02), (0, -0.95, 0.01), bevel=0.006)
    cx, cy = CRATE
    with b.at(T(cx, cy, 0.0) @ R("Z", 8)):
        for sy in (-1, 1):
            for k in range(3):
                b.box(P["stave_x"], (0.6, 0.025, 0.1), (0, sy * 0.225, 0.07 + k * 0.13), bevel=0.006, tint=b.vary(0.8, 1.1))
        for sx in (-1, 1):
            for k in range(3):
                b.box(P["stave"], (0.025, 0.45, 0.1), (sx * 0.29, 0, 0.07 + k * 0.13), bevel=0.006, tint=b.vary(0.8, 1.1))
            for sy in (-1, 1):
                b.box(P["leg"], (0.05, 0.05, CRATE_TOP - 0.02), (sx * 0.28, sy * 0.21, (CRATE_TOP - 0.02) / 2), bevel=0.006)
        b.box(P["stave_x"], (0.56, 0.42, 0.02), (0, 0, 0.05), bevel=0.004, tint=0.7)
        for k in range(9):
            px, py = (k % 3 - 1) * 0.16 + rng.uniform(-0.02, 0.02), (k // 3 - 1) * 0.13 + rng.uniform(-0.02, 0.02)
            apple(b, P, (px, py, CRATE_TOP - 0.05 + 0.03 * (k % 2)), APPLE_COLOURS[(k + 2) % len(APPLE_COLOURS)], k + 6)
    b.finish("AppleTub")


# --- the low wall ---------------------------------------------------------------------------------------------------

def build_wall(craft):
    """GreenWall: origin at the wall's centre, along x; its front (the Green) toward -y, the flower bed behind it (+y)."""
    b = lh.Builder(431)
    P = paints(craft)
    rng = b.rng
    half = (WALL_X1 - WALL_X0) / 2
    top = WALL_TOP - 0.085  # _field_wall's slab cap adds this
    wb._field_wall(b, P, -half, half, -WALL_HALF, WALL_HALF, 0.0, top, cap=True, faces=(-1, 1), course=0.235, stone=0.5)
    # piers at the ends and between the three lengths (dressed stone, the same height so the top stays a seat)
    for x in (-half + 0.3, -half / 3, half / 3, half - 0.3):
        b.box(P["dressed"], (0.6, 2 * WALL_HALF + 0.08, top), (x, 0, top / 2), bevel=0.02, tint=b.vary(0.85, 1.05))
    # the flower bed behind: soil, felt flowers, ferns, little pumpkins, two small lanterns
    by0, by1 = WALL_HALF + 0.02, WALL_HALF + BED_DEPTH
    b.box(P["soil"], (2 * half, by1 - by0, 0.04), (0, (by0 + by1) / 2, 0.01), bevel=0, drop=("-z",))
    x = -half + 0.35
    k = 0
    while x < half - 0.3:
        y = rng.uniform(by0 + 0.15, by1 - 0.2)
        kind = k % 5
        if kind in (0, 2):
            for j in range(2):
                by.felt_flower(b, P, x + rng.uniform(-0.12, 0.12), y + rng.uniform(-0.12, 0.12), rng.uniform(0.18, 0.34),
                               (E["orange"], H(0xC9442E), E["candy"], H(0xD98AA0), H(0xB36BC2))[(k + j) % 5])
                b.rod(P["leaf_felt"], (x, y, 0.02), (x + rng.uniform(-0.08, 0.08), y + rng.uniform(-0.08, 0.08), 0.25), 0.012, 4)
        elif kind == 1:
            for j in range(5):
                a = rng.uniform(0, 2 * math.pi)
                b.box(P["leaf_felt"], (0.26, 0.09, 0.012), (x + math.cos(a) * 0.1, y + math.sin(a) * 0.1, 0.12 + j * 0.02), bevel=0,
                      rot=R("Z", math.degrees(a)) @ R("Y", -30), tint=b.vary(0.75, 1.15))
        elif kind == 3:
            pr.pumpkin(b, craft, rng.uniform(0.1, 0.14), 0.8, T(x, y, 0.02), style=None, rgb=(E["orange"], H(0xF2A23A), H(0xE8C66A))[k % 3], per_lobe=2)
        x += rng.uniform(0.6, 0.9)
        k += 1
    for lx in (-half / 2, half / 2):
        wb._little_lantern(b, craft, P, lx, by1 - 0.25, 0.02)
    # felt grass tufts at the wall's foot on the Green's side
    for k in range(22):
        tx = rng.uniform(-half + 0.2, half - 0.2)
        for j in range(3):
            b.box(P["leaf_felt"], (0.03, 0.01, 0.12), (tx + j * 0.03, -WALL_HALF - 0.04, 0.05), bevel=0, rot=R("Y", -20 + 20 * j), tint=b.vary(0.6, 1.0))
    b.finish("GreenWall")


# --- the park gate and the railings ---------------------------------------------------------------------------------

def _spear(b, P, x, y, z, h=0.09):
    b.lathe(P["iron"], [(0.0, 0.0), (0.018, 0.0), (0.03, h * 0.35), (0.0, h)], 4, T(x, y, z) @ R("Z", 45), tint=1.0)


def _pillar(b, P, x, lantern):
    """A dressed stone gate pillar: a plinth, courses of blocks, a cap; a ball on it, or the lantern."""
    hw = PILLAR_HALF
    b.box(P["dressed"], (2 * hw + 0.12, 2 * hw + 0.12, 0.22), (x, 0, 0.11), bevel=0.02, tint=0.8)
    z = 0.22
    k = 0
    while z < PILLAR_TOP - 0.18:
        hgt = min(0.34, PILLAR_TOP - 0.16 - z)
        b.box(P["dressed"], (2 * hw, 2 * hw, hgt - 0.02), (x, 0, z + hgt / 2), bevel=0.02, tint=b.vary(0.82, 1.08) if k % 2 else b.vary(0.9, 1.12))
        z += hgt
        k += 1
    b.box(P["cap"], (2 * hw + 0.14, 2 * hw + 0.14, 0.1), (x, 0, PILLAR_TOP - 0.11), bevel=0.02)
    b.box(P["cap"], (2 * hw + 0.04, 2 * hw + 0.04, 0.06), (x, 0, PILLAR_TOP - 0.03), bevel=0.015)
    if not lantern:
        b.lathe(P["cap"], [(0.0, 0.0), (0.08, 0.0), (0.06, 0.04), (0.15, 0.16), (0.12, 0.27), (0.0, 0.31)], 10, T(x, 0, PILLAR_TOP))
        return
    # the lantern on its post: an iron box with four glass sides (`Lamp_Glow`), a peaked cap, a little finial
    zb = PILLAR_TOP
    b.box(P["iron"], (0.2, 0.2, 0.06), (x, 0, zb + 0.03), bevel=0.01, tint=1.0)
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "Lamp"
    b.lathe(P["lamp"], [(0.0, 0.0), (0.12, 0.0), (0.13, 0.18), (0.12, 0.34), (0.0, 0.34)], 4, T(x, 0, zb + 0.06) @ R("Z", 45))
    b.glow_tag = prev
    for k in range(4):
        a = math.radians(45 + 90 * k)
        p = Vector((x + math.cos(a) * 0.14, math.sin(a) * 0.14, zb + 0.06))
        b.rod(P["iron"], p, p + Vector((0, 0, 0.34)), 0.012, 4, 1.0)
    b.lathe(P["iron"], [(0.0, 0.0), (0.19, 0.0), (0.06, 0.12), (0.0, 0.14)], 4, T(x, 0, zb + 0.4) @ R("Z", 45), tint=1.0)
    b.lathe(P["brass"], [(0.0, 0.0), (0.025, 0.0), (0.03, 0.04), (0.0, 0.08)], 6, T(x, 0, zb + 0.54), tint=1.0)


def _leaf(b, P, side):
    """One iron leaf of the gate, closed, from its hinge at x = side * GATE_HALF to the middle; its top curves up to the
    middle. Bars with rounded spear tips, dog bars below, a band of rings between the rails."""
    x0, x1 = side * (GATE_HALF - 0.02), side * 0.015
    lo, mid_rail = 0.12, 0.95

    def top_at(x):
        t = 1 - abs(x) / GATE_HALF
        return 1.88 + (LEAF_TOP - 0.06 - 1.88) * math.sin(t * math.pi / 2)
    for x in (x0, x1):
        b.box(P["iron"], (0.05, 0.05, top_at(x) - lo + 0.05), (x, 0, (top_at(x) + lo) / 2), bevel=0.006, tint=1.0)
    for z in (lo, mid_rail, 1.62):
        b.box(P["iron"], (abs(x1 - x0), 0.035, 0.04), ((x0 + x1) / 2, 0, z), bevel=0.005, tint=1.0)
    n = 11
    for k in range(1, n):
        x = x0 + (x1 - x0) * k / n
        b.rod(P["iron"], (x, 0, lo), (x, 0, top_at(x)), 0.011, 5, 1.0)
        _spear(b, P, x, 0, top_at(x))
        if k % 2:  # dog bars between the low rail and the ground
            b.rod(P["iron"], (x, 0, 0.03), (x, 0, lo), 0.009, 4, 1.0)
    # the curved top rail as short segments
    segs = 8
    for k in range(segs):
        xa = x0 + (x1 - x0) * k / segs
        xb = x0 + (x1 - x0) * (k + 1) / segs
        b.rod(P["iron"], (xa, 0, top_at(xa) - 0.05), (xb, 0, top_at(xb) - 0.05), 0.014, 5, 1.0)
    # a band of rings between the middle rail and the upper rail
    for k in range(5):
        x = x0 + (x1 - x0) * (k + 0.5) / 5
        b.ring(P["iron"], 0.09, 0.11, 0.02, T(x, -0.01, 1.285), segs=14, tint=1.0)
    _spear(b, P, x0, 0, top_at(x0) + 0.02, 0.12)


def build_gate(craft):
    """ParkGate: origin at the gate's centre on the ground; the opening along x, front (the Green) toward -y."""
    b = lh.Builder(441)
    P = paints(craft)
    # The pillars: the north one (Unity +z: local -x, placed at yaw 90) carries the lantern.
    _pillar(b, P, -(GATE_HALF + PILLAR_HALF), True)
    _pillar(b, P, GATE_HALF + PILLAR_HALF, False)
    b.box(P["dressed"], (2 * GATE_HALF, 0.36, 0.06), (0, 0, 0.01), bevel=0.01, tint=0.8)  # the sill stone
    for side, part in ((-1, "GateLeafNorth"), (1, "GateLeafSouth")):
        b.part = part
        _leaf(b, P, side)
        for z in (0.35, 1.7):  # hinge straps on the pillar side
            b.box(P["iron"], (0.12, 0.05, 0.04), (side * (GATE_HALF - 0.05), 0, z), bevel=0.005, tint=1.0)
    b.part = None
    # a loose loop of chain round both middle stiles, and a little brass padlock hanging from it (closed, for now)
    for k in range(7):
        a = math.pi * (k + 0.5) / 7
        p = (0.12 * math.cos(a) * 1.0, -0.05 - 0.05 * math.sin(a), 1.02 - 0.12 * math.sin(a))
        b.ring(P["iron"], 0.018, 0.03, 0.012, T(*p) @ R("Z", 90 * (k % 2)), segs=8, tint=1.0)
    b.box(P["brass"], (0.08, 0.035, 0.07), (0.0, -0.11, 0.84), bevel=0.012, tint=1.0)
    b.ring(P["brass"], 0.022, 0.034, 0.014, T(0.0, -0.118, 0.89), a0=0, a1=180, segs=8, tint=1.0)
    b.finish("ParkGate")


def build_railing(craft):
    """ParkRailing: a 2 m panel along +x from its post at the origin; front (the Green) toward -y."""
    b = lh.Builder(451)
    P = paints(craft)
    L = RAIL_PANEL
    b.box(P["dressed"], (L, 0.3, 0.28), (L / 2, 0, 0.14), bevel=0, drop=("-x", "+x", "-z"), tint=b.vary(0.85, 1.05))
    b.box(P["cap"], (L, 0.34, 0.05), (L / 2, 0, 0.3), bevel=0, drop=("-x", "+x"))
    b.box(P["iron"], (0.07, 0.07, 1.62), (0.0, 0, 0.32 + 0.81), bevel=0.006, tint=1.0)
    b.lathe(P["iron"], [(0.0, 0.0), (0.05, 0.0), (0.05, 0.03), (0.035, 0.06), (0.05, 0.1), (0.0, 0.16)], 6, T(0.0, 0, 1.94), tint=1.0)
    for z in (0.42, 1.52):
        b.box(P["iron"], (L, 0.03, 0.035), (L / 2, 0, z), bevel=0, drop=("-x", "+x"), tint=1.0)
    n = 14
    for k in range(1, n + 1):
        x = k * L / (n + 1)
        b.rod(P["iron"], (x, 0, 0.32), (x, 0, RAIL_TOP - 0.08), 0.011, 5, 1.0)
        _spear(b, P, x, 0, RAIL_TOP - 0.08)
    b.finish("ParkRailing")


def build_railing_post(craft):
    b = lh.Builder(452)
    P = paints(craft)
    b.box(P["dressed"], (0.34, 0.34, 0.33), (0, 0, 0.165), bevel=0.015)
    b.box(P["iron"], (0.07, 0.07, 1.62), (0.0, 0, 0.32 + 0.81), bevel=0.006, tint=1.0)
    b.lathe(P["iron"], [(0.0, 0.0), (0.05, 0.0), (0.05, 0.03), (0.035, 0.06), (0.05, 0.1), (0.0, 0.16)], 6, T(0.0, 0, 1.94), tint=1.0)
    b.finish("ParkRailingPost")


# --- Hollow Park ----------------------------------------------------------------------------------------------------

def _hill(b, P):
    """The hill as rows of quads (local x from the railings), each row a little lighter toward the crest (a moonlit curve)."""
    xs = [1.4 + 1.25 * i for i in range(25)]  # local 1.4 .. 31.4 (world 65.4 .. 95.4)
    nz = 36
    for i in range(len(xs) - 1):
        bm = bmesh.new()
        rows = []
        for x in (xs[i], xs[i + 1]):
            half = max(0.6, hill_half_width(x + RAILING_X))  # each column spans the footprint's width there
            zs = [-half + 2 * half * j / nz for j in range(nz + 1)]
            rows.append([bm.verts.new((x, z, hill_height(x + RAILING_X, z) - 0.02)) for z in zs])
        for j in range(nz):
            bm.faces.new((rows[0][j], rows[0][j + 1], rows[1][j + 1], rows[1][j]))
        for f in bm.faces:
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
        h = hill_height((xs[i] + xs[i + 1]) / 2 + RAILING_X, HILL_Z) / HILL_TOP
        tint = 0.72 + 0.95 * h ** 4  # the crest catches the moon: a paler band along the curve
        b.add_bm(bm, P["hill"], None, tint=(tint, tint, tint * 1.05), smooth=True)


def _tree(b, craft, P):
    """The old tree on the hill: a stout trunk, a few big limbs, a broad crown of dark cut-paper leaves."""
    rng = b.rng
    tx, ty = TREE_X - RAILING_X, TREE_Z
    base = hill_height(TREE_X, TREE_Z) - 0.1
    trunk = mp.bark(craft, "trunk")
    limb = mp.bark(craft, "limb")
    prof = [(1.0, -0.2), (0.78, 0.3), (0.62, 1.0), (0.56, 2.0), (0.5, 3.0), (0.4, 4.2), (0.26, 5.6), (0.12, 6.6)]
    b.lathe(trunk, prof, 12, T(tx, ty, base) @ R("Y", -3), radial=lambda a, i: 1 + (0.3 if i == 0 else 0.05) * max(0.0, math.cos(3 * a)) ** 2)
    for (ex, ey, ez, r0) in ((-3.4, 0.8, 7.0, 0.3), (3.2, -0.5, 7.4, 0.28), (0.4, 2.9, 8.0, 0.22), (-0.8, -2.6, 7.8, 0.22), (1.2, 0.3, 9.0, 0.2)):
        s = Vector((tx, ty, base + 3.6 + 0.5 * rng.random()))
        e = Vector((tx + ex, ty + ey, base + ez))
        mid = s.lerp(e, 0.5) + Vector((0, 0, 0.5))
        mp._tube(b, limb, [s, mid, e], [r0, r0 * 0.7, r0 * 0.3], (0.95, 0.95, 0.95))
    mat = mp.leaf_paper(craft)
    lobes = [((0.0, 0.0, 8.9), (4.6, 3.8, 2.1)), ((-3.1, 0.8, 7.9), (2.3, 2.3, 1.5)), ((3.0, -0.4, 8.3), (2.3, 2.2, 1.5)),
             ((0.5, 2.3, 9.6), (2.6, 2.1, 1.3)), ((-0.8, -2.1, 9.5), (2.6, 2.0, 1.3))]
    dark = [mp.COLOURS[i] for i in (0, 1, 2, 0, 1, 3)] + [H(0x3A2A48), H(0x2E3046)]
    if hasattr(b, "card"):
        prev = (b.card, b.sheet)
        b.card = b.sheet = True
    for (cx, cy, cz), (rx, ry, rz) in lobes:
        n = int(7 * rx * ry)
        for k in range(n):
            while True:
                v = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1)))
                if v.length <= 1.0:
                    break
            p = Vector((tx + cx + v.x * rx, ty + cy + v.y * ry, base + cz + v.z * rz))
            shape = k % 3
            size = rng.uniform(1.0, 1.4)
            M = T(*p) @ R("Z", rng.uniform(0, 360)) @ R("X", rng.uniform(-50, 50)) @ S(size / mp.KIT_SIZE)
            col = dark[rng.randrange(len(dark))]
            b.add_bm(mp.leaf_bm(shape, mp.KIT_SIZE), mat, M, tint=lc(col), smooth=False)
    if hasattr(b, "card"):
        b.card, b.sheet = prev


def _treeline(b, P, x0, x1, z, top, face):
    """A row of cut-paper trees (a back layer of tall crowns and firs, a darker front layer, a pale moonlit cut edge on
    top of the front layer), facing +y when `face` is 1 (the Green to the north of it) or -y when -1."""
    rng = b.rng
    layers = [(0.55, top, H(0x3E3C68), 0.85), (0.0, top - 1.3, H(0x2F4C4C), 1.0)]
    for depth, height, rgb, scale in layers:
        pts = [(x0, -0.3)]
        x = x0
        k = 0
        while x < x1 - 0.2:
            kind = rng.random()
            w = rng.uniform(1.6, 2.8) * scale
            h = rng.uniform(0.62, 1.0) * height
            if kind < 0.45:  # a fir: stepped sides
                pts += [(x + 0.05 * w, 0.9), (x + 0.22 * w, h * 0.45), (x + 0.12 * w, h * 0.45), (x + 0.36 * w, h * 0.75), (x + 0.28 * w, h * 0.75),
                        (x + 0.5 * w, h), (x + 0.72 * w, h * 0.75), (x + 0.64 * w, h * 0.75), (x + 0.88 * w, h * 0.45), (x + 0.78 * w, h * 0.45),
                        (x + 0.95 * w, 0.9)]
            else:  # a round crown
                cx, r = x + w / 2, w / 2
                pts += [(x + 0.02 * w, 1.0)]
                for j in range(11):
                    a = math.pi * (1 - j / 10)
                    wob = 1 + 0.08 * math.sin(5 * a + k)
                    pts.append((cx + math.cos(a) * r * wob, h - r * 0.9 + math.sin(a) * r * 0.95 * wob))
                pts += [(x + 0.98 * w, 1.0)]
            x += w * rng.uniform(0.75, 0.95)
            k += 1
        pts += [(x1, 0.8), (x1, -0.3)]
        pts = [(min(max(px, x0), x1), pz) for px, pz in pts]
        y = z - face * depth
        # the front faces -y (toward the Green to the south) by default; a row facing north is turned round
        if face > 0:
            pts = [(-px, pz) for px, pz in pts]
            turn = R("Z", 180)
        else:
            turn = T()
        b.prism(P["paper"], pts, 0.03, T(0, y, 0) @ turn, tint=lc(rgb), bevel=0.0, smooth=False)
        if depth == 0.0:  # the pale cut edge, peeking over the front layer's top from just behind it
            edge = [(px, pz + 0.05) for px, pz in pts]
            b.prism(P["paper"], edge, 0.02, T(0, y - face * 0.035, 0) @ turn, tint=lc(H(0x8C7CB8)), bevel=0.0, smooth=False)


def build_park(craft):
    """HollowPark: origin at the railings' line on the ground (world x 64, z 0)."""
    b = lh.Builder(461)
    P = paints(craft)
    rng = b.rng
    _hill(b, P)
    _tree(b, craft, P)
    # dark felt shrubs at the hill's foot behind the railings, with a few warm leaves
    for k in range(18):
        z = -14.0 + 28.0 * (k + rng.uniform(0.1, 0.9)) / 18
        if abs(z) < 2.4:
            continue  # the gate's view of the path stays open
        x = rng.uniform(1.0, 2.6)
        r = rng.uniform(0.5, 0.9)
        b.lathe(P["shrub"], [(0.0, 0.0), (r, 0.0), (r * 1.05, r * 0.5), (r * 0.8, r * 1.0), (0.0, r * 1.15)], 10,
                T(x, z, hill_height(x + RAILING_X, z) - 0.05), radial=lambda a, i: 1 + 0.12 * math.sin(4 * a + i), tint=b.vary(0.75, 1.15))
        for j in range(4):
            a = rng.uniform(0, 2 * math.pi)
            b.box(P["felt"], (0.12, 0.1, 0.008), (x + math.cos(a) * r * 0.8, z + math.sin(a) * r * 0.8, r * rng.uniform(0.5, 1.0)), bevel=0,
                  rot=R("Z", rng.uniform(0, 360)) @ R("X", 60), tint=lc(mp.COLOURS[(k + j) % len(mp.COLOURS)]))
    # felt bushes scattered over the slopes, darker than the grass, a few with warm leaves (the hill's curve reads in layers)
    for k in range(26):
        x = rng.uniform(5.0, 26.0)
        half = max(1.0, gr_half(x + RAILING_X) - 4.0)
        z = rng.uniform(-half, half)
        if abs(z - 1.5) < 3.0 and x < 15.0:
            continue  # the way up from the gate stays clear
        r = rng.uniform(0.6, 1.3)
        b.lathe(P["shrub"], [(0.0, 0.0), (r, 0.0), (r * 1.05, r * 0.45), (r * 0.75, r * 0.9), (0.0, r * 1.05)], 8,
                T(x, z, hill_height(x + RAILING_X, z) - 0.15), radial=lambda a, i: 1 + 0.12 * math.sin(4 * a + i), tint=b.vary(0.6, 1.0))
    # stepping stones from the gate up toward the crest (the way in, for a later case)
    for k in range(12):
        t = k / 11
        x = 1.0 + 13.0 * t
        z = 0.0 + 3.0 * t * t + 0.25 * math.sin(k * 1.9)
        hgt = hill_height(x + RAILING_X, z)
        out = [(0.42 * math.cos(2 * math.pi * i / 8) * (1 + 0.1 * math.sin(3 * i + k)), 0.3 * math.sin(2 * math.pi * i / 8)) for i in range(8)]
        b.prism(P["flag"], out, 0.05, T(x, z, hgt + 0.03) @ R("Z", rng.uniform(0, 180)) @ R("X", -90), tint=b.vary(0.85, 1.05))
    # the park's edge: rows of cut-paper trees beyond the Green's hedges
    for x0, x1, z, top, face in TREELINES:
        _treeline(b, P, x0 - RAILING_X, x1 - RAILING_X, z, top, face)
    b.finish("HollowPark")


# --- the string lights ----------------------------------------------------------------------------------------------

def build_lights(craft):
    """GreenLights: origin at the plaza's centre (world x 55): the posts and every festoon between them."""
    b = lh.Builder(471)
    P = paints(craft)
    posts = [(x - ORIGIN_X, z) for x, z in LIGHT_POSTS]
    for i, (x, y) in enumerate(posts):
        b.box(P["post"], (0.14, 0.14, LIGHTS_Y + 0.08), (x, y, (LIGHTS_Y + 0.08) / 2), bevel=0.015)
        b.lathe(P["cap"], [(0.0, 0.0), (0.13, 0.0), (0.11, 0.08), (0.0, 0.1)], 6, T(x, y, -0.02))  # a stone collar
        b.box(P["post"], (0.2, 0.2, 0.04), (x, y, LIGHTS_Y + 0.1), bevel=0.01)
        b.lathe(P["iron"], [(0.0, 0.0), (0.05, 0.0), (0.03, 0.06), (0.0, 0.08)], 6, T(x, y, LIGHTS_Y + 0.12), tint=1.0)
        for k in range(3):  # a ribbon of orange felt wound round the post
            b.box(P["felt"], (0.15, 0.15, 0.05), (x, y, 1.0 + k * 0.5), bevel=0.01, rot=R("Z", 20 * k), tint=lc(E["orange"] if k % 2 == 0 else E["candy"]))
    prev = getattr(b, "glow_tag", None)
    k = 0
    for a, c, sag in LIGHT_SPANS:
        pa = Vector((posts[a][0], posts[a][1], LIGHTS_Y))
        pc = Vector((posts[c][0], posts[c][1], LIGHTS_Y))
        n = max(6, int((pc - pa).length / 1.2))
        pts = el.catenary(pa, pc, sag, n)
        for p, q in zip(pts, pts[1:]):
            b.rod(P["cable"], p, q, 0.007, 4)
        count = max(2, int((pc - pa).length / BULB_SPACING))
        for j in range(1, count):
            t = j / count
            p = pa.lerp(pc, t) - Vector((0, 0, sag * 4 * t * (1 - t)))
            b.glow_tag = "PaperLantern"  # each bulb hangs in its socket just under the cable (its bottom at most BULB_DROP down)
            b.lathe(craft.glow(BULB_COLOURS[k % len(BULB_COLOURS)], 1.6),
                    [(0.0, -0.09), (0.032, -0.06), (0.024, -0.01), (0.0, 0.0)], 5, T(p.x, p.y, p.z - 0.01))
            b.glow_tag = prev
            k += 1
    b.finish("GreenLights")


def models(Model):
    """The Green's models for env_export_green.py (the `Green` atlas and the photo board's own)."""
    a = ATLAS
    apples = {f"Apple_{k}": T(x, y, WATER + 0.02) for k, (x, y) in enumerate(APPLES)}
    leaves = {"GateLeafNorth": T(-GATE_HALF, 0.0, 0.0), "GateLeafSouth": T(GATE_HALF, 0.0, 0.0)}
    return [
        Model("GreenPath", a, build_path, 0.9, ground=False),
        Model("PhotoBoard", BOARD_ATLAS, build_board, 1.0, glow="PhotoPaint", ground=False),
        Model("AppleTub", a, build_tub, 2.2, min_size=0.008, ground=False, pivots=apples),
        Model("GreenWall", a, build_wall, 1.3, min_size=0.012, glow="Lamp", ground=False),
        Model("ParkGate", a, build_gate, 1.5, min_size=0.008, glow="Lamp", ground=False, pivots=leaves),
        Model("ParkRailing", a, build_railing, 1.2, ground=False),
        Model("ParkRailingPost", a, build_railing_post, 1.2, ground=False),
        Model("HollowPark", a, build_park, 0.16, min_size=0.02, ground=False),
        Model("GreenLights", a, build_lights, 0.8, min_size=0.004, glow="PaperLantern", ground=False),
    ]
