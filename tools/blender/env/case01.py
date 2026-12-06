"""Case 01 "The Lantern on Pip's Porch": the new physical objects of the case (docs/case01-lantern.md §3, §5, §10;
build plan WP2). Felt-and-paper night style, all original and made by code, on the street's own builders.

Props (atlas `Case01Props`):
StarLantern
    June's gift on Pip's hook: a folded paper star (five ridged points, two faceted night-blue faces joined by a warm
    vellum band), an ink rim, a warm star window at its heart and pin-prick holes, silver glitter on the ridges, a
    silver tassel. Everything lit is one child, `PaperLanternStar_Glow` (colours baked in, `GlowLevels.PaperLantern`).
    Origin: the top of its hang ring (hangs from `LanternArt.HookHang` like Pip's lanterns); it may turn about it.
OrangeScrap
    The decoy: a crinkled, round-edged scrap of orange tissue with a bit of a brown rib on it (Bea's pumpkin lantern),
    lying flat. Origin: the ground under its middle.
LanternTableStarScraps
    Dressing laid on the shipped `LanternTable`'s top while the case is open: a night-blue sheet with two stars cut
    out, star offcuts and slivers, silver glitter spilled over the kraft paper, a glitter shaker. Origin: the table
    top's centre (the table's own origin raised by `LanternArt.TableTopHeight`), same axes as the table.
LanternString
    Pip's progress string for her porch eave: a cord between two hooks with five paper lanterns (four small candy ones
    and one big bone one with an ink bat in the middle). Each lantern is a child `StringLantern1..5` (pivot at its
    hang point: the paper unlit, caps and loop); its lit paper is `PaperLanternString1..5_Glow`, nested under it,
    a hair larger, so showing that child lights the lantern. Origin: midway between the two hooks, at their height.
DetectiveBadge
    The round felt badge for Pip's cape: night-violet felt, an orange blanket-stitched edge, a small lantern stitched
    in orange with a candy flame, and one candy felt star (`BadgeStar1`). Later steps are hidden children now:
    `BadgeStar2`, `BadgeRibbon`, `BadgeStar3`, `BadgeRim`. Origin: the back face's centre (where it is pinned); its
    front looks along -Y.
JuneStarPaper
    June's sheet of night-blue paper with one star cut out, one half cut and silver glitter along an edge.
    Origin: the sheet's centre; front -Y.
JuneOldDrawing
    The old drawing June unfolds: a yellowed sheet folded in four, a child's crayon copy of the Players' owl crest and
    five friends holding hands (`case01_paint.py`). The drawn face is lit paint (`CrestSignDrawing_Glow`). Origin: the
    sheet's centre; front -Y.
WindowLampCard
    Overlay for the owl house's round attic window during the case: a sill of dark silhouettes along the window's lower
    edge with a paper-shade lamp on it (`PaperLanternWindowLamp_Glow`, flickered by the game) and June's pointy hat
    peeking above the sill (`WindowHat`, behind the sill: lowering it ducks it out of sight). Origin: the round
    window's centre on the house's wall plane, like `porch_kit.round_window`'s frame (see `WINDOW_*`).

Yard (atlas `Case01Yard`):
SideGate
    The new picket gate in the gap east of Pip's house: two bone posts, a leaf of witch-green pointy pickets on bone
    rails with a brace (`SideGateLeaf`, hinged on the +X post, opening toward +Y), and an ink thumb latch on the leaf
    (`SideGateLatch`, nested in the leaf with its own pivot, lifted by turning about the face normal) that drops into
    a keeper on the -X post. Exported shut; open and latch-up are turns. Origin: the ground at the opening's centre;
    front (the street side) -Y.
SidePassageHedge
    A 2.37 m module of the street's long boundary hedge (`street.build_hedge_long`), rounded at both ends, to close the
    hedge line either side of the gate. Origin: ground centre; clipped front -Y.
PumpkinBed
    A low timber-edged bed of soft dark soil: pumpkins on a vine and felt leaves at the back half, the front half a
    smooth raked patch with room for prints and for Pip's boot beside them. Origin: ground centre; front -Y.
PointyPrints
    Three small pointy-toed prints (left, right, left) walking along +Y, pressed into soft soil: a smooth pale floor, a
    dark heel and toe wall, a crumbly raised rim. Clearly shorter and narrower than Pip's boot. Origin: the ground at
    the trail's middle; sits on a soil surface.
PipBootPrint
    One print of Pip's boot (her real sole, measured from Pip.fbx: 0.203 x 0.092 m), round toe, tread bars. Origin:
    the print's middle.

Builders use the module-level `Builder` so `env_export_case01.py` can swap in `GameBuilder`; it is reviewed from the
exported FBX by `case01_review.py`."""
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector, geometry, noise

import env_lib as el
import lanterns as ln
import props as pr
import street as st
from env_lib import E, H, R, S, T, Builder, lc, lin

HERE = os.path.dirname(os.path.abspath(__file__))

# --- names (mirrored in Assets/SpookyStreet/Core/World/Case01Art.cs) ------------------------------------------------

PROPS, YARD = "Case01Props", "Case01Yard"
STAR, SCRAP, TABLE_SCRAPS, STRING, BADGE = "StarLantern", "OrangeScrap", "LanternTableStarScraps", "LanternString", "DetectiveBadge"
STAR_PAPER, DRAWING, WINDOW_CARD = "JuneStarPaper", "JuneOldDrawing", "WindowLampCard"
GATE, HEDGE, BED, PRINTS, BOOT = "SideGate", "SidePassageHedge", "PumpkinBed", "PointyPrints", "PipBootPrint"

STAR_GLOW = "PaperLanternStar"
STRING_COUNT = 5
STRING_BIG = 3  # the middle one, 1-based


def string_lantern(n):
    return f"StringLantern{n}"


def string_glow(n):
    return f"PaperLanternString{n}"


BADGE_STEPS = ("BadgeStar1", "BadgeStar2", "BadgeRibbon", "BadgeStar3", "BadgeRim")
DRAWING_GLOW = "CrestSignDrawing"
WINDOW_LAMP_GLOW = "PaperLanternWindowLamp"
WINDOW_HAT = "WindowHat"
GATE_LEAF, GATE_LATCH = "SideGateLeaf", "SideGateLatch"

# --- palette ----------------------------------------------------------------------------------------------------

INK, BONE = E["ink"], E["bone"]
SILVER = H(0xDAE2EE)  # cloth silver: June's cape and her things only (art bible §2)
NIGHT_BLUE = H(0x2B3A86)  # the star paper by daylight / unlit
BLUE_LIT = H(0x5E7FD8)  # the same paper lit from inside
WARM = H(0xFFC46A)  # candlelight through a cut
VELLUM = H(0xF4B866)  # the warm band
SOIL = H(0x3A2A2E)  # the backyards' soil (backyards.SOIL)
SOIL_PRESSED = H(0xA09298)  # pressed soil is smooth and catches the moonlight: the print floor reads pale from 4 m
SOIL_RIM = H(0x564650)
SOIL_SHADOW = H(0x1F171D)
PICKET = H(0x4E8A3A)  # Pip's house's shutters: the gate is hers
VIOLET_FELT = H(0x3A3070)


def star_pts(r, inner=0.5, n=5):
    """Five-point star outline (x, z): point 0 is the top tip, then clockwise seen from -Y (use `ccw` to flip)."""
    return [((r if i % 2 == 0 else r * inner) * math.sin(math.pi * i / n), (r if i % 2 == 0 else r * inner) * math.cos(math.pi * i / n))
            for i in range(2 * n)]


def ccw(pts):
    """The outline counter-clockwise in (x, z) (as `lanterns._normals` expects)."""
    return pts if ln._area(pts) > 0 else pts[::-1]


def _flip_to(bm, axis_sign):
    """Make every face of `bm` look along `axis_sign` * Y."""
    bm.normal_update()
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.y * axis_sign < 0])


def flat_poly(b, mat, pts, y, side, tint, M=None):
    """One flat polygon in the XZ plane at depth y, looking toward side * Y (triangulated by the builder later)."""
    bm = bmesh.new()
    bm.faces.new([bm.verts.new((x, y, z)) for x, z in pts])
    _flip_to(bm, side)
    b.add_bm(bm, mat, M, tint, smooth=False)


def disc_pts(cx, cz, r, n=12, rz=None):
    rz = r if rz is None else rz
    return [(cx + r * math.cos(2 * math.pi * k / n), cz + rz * math.sin(2 * math.pi * k / n)) for k in range(n)]


def ribbon(b, mat, line, width, tint, M=None, y=0.0, side=-1):
    """A flat ribbon along a polyline (x, z) in the plane y, looking toward side * Y."""
    bm = bmesh.new()
    left, right = [], []
    for i, p in enumerate(line):
        a, c = line[max(0, i - 1)], line[min(len(line) - 1, i + 1)]
        dx, dz = c[0] - a[0], c[1] - a[1]
        ln_ = math.hypot(dx, dz) or 1.0
        nx, nz = -dz / ln_ * width / 2, dx / ln_ * width / 2
        left.append(bm.verts.new((p[0] + nx, y, p[1] + nz)))
        right.append(bm.verts.new((p[0] - nx, y, p[1] - nz)))
    for i in range(len(line) - 1):
        bm.faces.new((left[i], left[i + 1], right[i + 1], right[i]))
    _flip_to(bm, side)
    b.add_bm(bm, mat, M, tint, smooth=False)


def holed_sheet(b, mat, outline, holes, y0, y1, tint, M=None, edge_mat=None, edge_tint=None):
    """A thin sheet (x, z outline) with holes cut through it, from y0 (front, looks -Y) to y1 (back, looks +Y)."""
    loops = [outline] + holes
    tris = geometry.tessellate_polygon([[Vector((x, z, 0.0)) for x, z in loop] for loop in loops])
    flat = [p for loop in loops for p in loop]
    for y, sign in ((y0, -1), (y1, 1)):
        bm = bmesh.new()
        vs = [bm.verts.new((x, y, z)) for x, z in flat]
        for t in tris:
            try:
                bm.faces.new((vs[t[0]], vs[t[1]], vs[t[2]]))
            except ValueError:
                continue
        _flip_to(bm, sign)
        b.add_bm(bm, mat, M, tint, smooth=False)
    bm = bmesh.new()
    for loop, inner in ((outline, False), *((h, True) for h in holes)):
        loop = ccw(loop) if not inner else ccw(loop)[::-1]
        n = len(loop)
        fr = [bm.verts.new((x, y0, z)) for x, z in loop]
        bk = [bm.verts.new((x, y1, z)) for x, z in loop]
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((fr[i], fr[j], bk[j], bk[i]))
    bm.normal_update()
    b.add_bm(bm, edge_mat or mat, M, edge_tint if edge_tint is not None else tint, smooth=False)


# ==================================================================================================================
# The star lantern
# ==================================================================================================================

STAR_R = 0.17  # tip radius: 0.34 m across, a little larger than Pip's figure lanterns (they are about 0.3 m)
STAR_INNER = 0.5
STAR_BAND = 0.017  # half the vellum band's depth
STAR_RISE = 0.047  # how far each face's heart stands out from the band
STAR_WINDOW = 0.3  # the warm star window's size, in star radii
STAR_BAIL = 0.075


def star_drop():
    """From the hang ring's top down to the star's middle (where its light is)."""
    return STAR_BAIL + STAR_R


def _star_face(b, craft, side, blue, warm, silver, rng, detail=1.0):
    """One faceted face: ten flat facets from the band's rim up to the warm window, the window, pin-pricks, glitter."""
    P = star_pts(STAR_R, STAR_INNER)
    W = [(x * STAR_WINDOW, z * STAR_WINDOW) for x, z in P]
    y_rim, y_top = side * STAR_BAND, side * (STAR_BAND + STAR_RISE)
    bm = bmesh.new()
    shade = {}
    for i in range(10):
        j = (i + 1) % 10
        f = bm.faces.new((bm.verts.new((P[i][0], y_rim, P[i][1])), bm.verts.new((P[j][0], y_rim, P[j][1])),
                          bm.verts.new((W[j][0], y_top, W[j][1])), bm.verts.new((W[i][0], y_top, W[i][1]))))
        shade[f] = 1.0 if i % 2 == 0 else 0.72  # the two sides of each ridge catch the light differently
    _flip_to(bm, side)
    bm.faces.index_update()
    values = {f.index: g for f, g in shade.items()}
    b.add_bm(bm, blue, tint=ln._tint_map(bm, values), smooth=False)
    # the warm star window at the heart (a hair proud of the facets' top edge)
    flat_poly(b, warm, W, y_top + side * 0.0008, side, 1.0)

    def on_facet(i, u, v):
        """A point on facet i: u from the rim (0) to the window (1), v across from edge i (0) to edge i+1 (1)."""
        j = (i + 1) % 10
        a = Vector((P[i][0], y_rim, P[i][1])).lerp(Vector((P[j][0], y_rim, P[j][1])), v)
        c = Vector((W[i][0], y_top, W[i][1])).lerp(Vector((W[j][0], y_top, W[j][1])), v)
        p = a.lerp(c, u)
        e1 = Vector((P[j][0] - P[i][0], 0, P[j][1] - P[i][1]))
        e2 = c - a
        n = e1.cross(e2).normalized()
        if n.y * side < 0:
            n = -n
        return p, n, e1.normalized()

    # pin-prick holes: one warm dot per facet, halfway up
    for i in range(10):
        p, n, t = on_facet(i, 0.45, 0.5)
        _dot(b, warm, p + n * 0.0009, n, t, 0.0075 if i % 2 == 0 else 0.006, 8)
    # glitter: dense along the ridges (edges from the tips), sprinkled over the facets
    count = int(34 * detail)
    for k in range(count):
        i = rng.randrange(10)
        ridge = k % 3 != 0
        v = (0.06 * rng.random() if i % 2 == 0 else 1.0 - 0.06 * rng.random()) if ridge else rng.random()
        p, n, t = on_facet(i, rng.uniform(0.05, 0.92), v)
        _fleck(b, silver, p + n * 0.0012, n, t, rng.uniform(0.0045, 0.0075), rng.uniform(0, 180))


def _dot(b, mat, p, n, t, r, segs=8):
    s = n.cross(t).normalized()
    bm = bmesh.new()
    vs = [bm.verts.new(p + (t * math.cos(2 * math.pi * k / segs) + s * math.sin(2 * math.pi * k / segs)) * r) for k in range(segs)]
    f = bm.faces.new(vs)
    bm.normal_update()
    if f.normal.dot(n) < 0:
        bmesh.ops.reverse_faces(bm, faces=[f])
    b.add_bm(bm, mat, None, 1.0, smooth=False)


def _fleck(b, mat, p, n, t, size, turn):
    """A glitter fleck: a tiny four-point diamond lying on the surface."""
    t = Matrix.Rotation(math.radians(turn), 3, n) @ t
    s = n.cross(t).normalized()
    bm = bmesh.new()
    vs = [bm.verts.new(p + t * size), bm.verts.new(p + s * size * 0.55), bm.verts.new(p - t * size), bm.verts.new(p - s * size * 0.55)]
    f = bm.faces.new(vs)
    bm.normal_update()
    if f.normal.dot(n) < 0:
        bmesh.ops.reverse_faces(bm, faces=[f])
    b.add_bm(bm, mat, None, 1.0, smooth=False)


def _star_band(b, warm, ink):
    """The vellum band between the faces (pleated once along its middle) and the ink rims on both faces' edges."""
    P = ccw(star_pts(STAR_R, STAR_INNER))
    m = len(P)
    normals = ln._normals(P)
    bm = bmesh.new()
    front, mid, back = [], [], []
    for (x, z), (nx, nz) in zip(P, normals):
        front.append(bm.verts.new((x, -STAR_BAND, z)))
        mid.append(bm.verts.new((x + nx * 0.004, 0.0, z + nz * 0.004)))
        back.append(bm.verts.new((x, STAR_BAND, z)))
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((front[i], front[j], mid[j], mid[i]))
        bm.faces.new((mid[i], mid[j], back[j], back[i]))
    bm.normal_update()
    centre = Vector((0, 0, 0))
    out = sum((f.calc_center_median() - centre).dot(f.normal) for f in bm.faces)
    if out < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    b.add_bm(bm, warm, None, 0.9, smooth=False)
    # ink rims: from just outside the edge to a little way up each facet
    Ps = star_pts(STAR_R, STAR_INNER)
    for side in (-1, 1):
        bm = bmesh.new()
        outer, inner = [], []
        for x, z in Ps:
            r = math.hypot(x, z)
            k_out = 1.0 + 0.0045 / r
            k_in = 1.0 - 0.009 / r
            rise = STAR_RISE * (0.009 / (r * (1 - STAR_WINDOW)))
            outer.append(bm.verts.new((x * k_out, side * (STAR_BAND + 0.0012), z * k_out)))
            inner.append(bm.verts.new((x * k_in, side * (STAR_BAND + rise + 0.0014), z * k_in)))
        for i in range(10):
            j = (i + 1) % 10
            bm.faces.new((outer[i], outer[j], inner[j], inner[i]))
        _flip_to(bm, side)
        b.add_bm(bm, ink, None, lc(INK), smooth=False)


def star_lantern(b, craft, M=None, detail=1.0):
    """Build the star lantern into `b`, hanging from the origin (the top of its ring) under `M`."""
    rng = random.Random(41)
    blue = ln.paper_glow(craft, (0.0, 0.0, -star_drop()), STAR_R * 1.1, BLUE_LIT)
    warm = ln.paper_glow(craft, (0.0, 0.0, -star_drop()), STAR_R * 1.6, WARM)
    vellum = ln.paper_glow(craft, (0.0, 0.0, -star_drop()), STAR_R * 1.6, VELLUM)
    silver = craft.glow(SILVER, 1.0)  # glitter catching the light: lit, so it sparkles on the lit paper
    ink = craft.paint()
    with b.at((M if M is not None else Matrix.Identity(4)) @ T(0, 0, -star_drop())):
        for side in (-1, 1):
            _star_face(b, craft, side, blue, warm, silver, rng, detail)
        _star_band(b, vellum, ink)
        # the bail: two wires from the top tip to the ring, whose top is the origin
        top = Vector((0.0, 0.0, STAR_R - 0.004))
        ring_r = 0.011
        for side in (-1, 1):
            b.rod(ink, (top.x, side * STAR_BAND * 0.8, top.z), (0.0, 0.0, star_drop() - 2 * ring_r + 0.002), 0.0022, 5, lc(INK))
        b.ring(ink, ring_r - 0.0028, ring_r, 0.0045, T(0, -0.00225, star_drop() - ring_r), segs=12, tint=lc(INK), chamfer=0.0)
        # the tassel: a silver cap at the bottom notch and strips of silver and night-blue paper
        bz = -STAR_R * STAR_INNER
        b.lathe(ink, [(0.0, bz + 0.002), (0.011, bz + 0.002), (0.014, bz - 0.008), (0.008, bz - 0.02), (0.0, bz - 0.022)], 8, tint=lc(SILVER))
        paper = craft.paper_white()

        def strips():
            for k in range(5):
                a = math.radians(-30 + 15 * k)
                L = 0.055 + 0.01 * (k % 2)
                w = 0.0065
                p0 = (math.sin(a) * 0.005, bz - 0.018)
                p1 = (math.sin(a) * 0.016, bz - 0.018 - L)
                yy = (k - 2) * 0.0016
                b.poly(paper, [(p0[0] - w / 2, yy, p0[1]), (p0[0] + w / 2, yy, p0[1]), (p1[0] + w / 2, yy, p1[1]), (p1[0] - w / 2, yy, p1[1])],
                       tint=lc(SILVER if k % 2 == 0 else NIGHT_BLUE))
        ln._as_card(b, strips)


def build_star(craft):
    b = Builder(701)
    b.part = None
    star_lantern(b, craft)
    return b.finish(STAR)


# ==================================================================================================================
# The orange scrap (decoy)
# ==================================================================================================================

def build_scrap(craft):
    """A crinkled scrap of orange tissue, round-edged, with a stub of brown rib glued along it."""
    b = Builder(702)
    b.part = None
    rng = random.Random(7)
    n = 18
    outline = []
    for k in range(n):
        a = 2 * math.pi * k / n
        r = 1.0 + 0.12 * math.sin(3 * a + 0.4) + 0.06 * math.sin(5 * a + 1.3)
        outline.append((0.09 * r * math.cos(a), 0.062 * r * math.sin(a)))
    bm = bmesh.new()
    bm.faces.new([bm.verts.new((x, 0.0, z)) for x, z in outline])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for v in bm.verts:  # crinkles: lifted ridges, most near the middle, the edge curling up a little
        x, z = v.co.x, v.co.z
        edge = min(1.0, math.hypot(x / 0.09, z / 0.062))
        crinkle = 0.006 * noise.noise(Vector((x * 38, z * 38, 0.3))) + 0.004 * math.sin(x * 90 + z * 40)
        lift = 0.004 + max(0.0, crinkle) + 0.008 * edge ** 4
        v.co = Vector((x, z, lift))  # lying on the ground: the paper's plane is XY
    bm.normal_update()
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.z < 0])
    tissue = craft.tinted(E["orange"], 0.9, 0.18, 40.0, sheen=0.25)
    ln._as_card(b, lambda: b.add_bm(bm, tissue, None, 1.0, smooth=False))
    # the rib: a stub of brown cane along one side, and a dab of dried paste
    pts = [Vector((-0.06, -0.02, 0.009)), Vector((-0.01, -0.012, 0.012)), Vector((0.05, -0.022, 0.01))]
    for p, q in zip(pts, pts[1:]):
        b.rod(craft.paint(), p, q, 0.0035, 5, lc(E["timber_dark"]))
    b.box(craft.paint(), (0.022, 0.016, 0.002), (0.02, 0.02, 0.012), bevel=0.0, rot=R("Z", 20), tint=lc(H(0xE9DDBF)))
    return b.finish(SCRAP)


# ==================================================================================================================
# The star offcuts on the lantern table
# ==================================================================================================================

def build_table_scraps(craft):
    """Laid on the shipped LanternTable's top (origin on the top, front -Y like the table)."""
    b = Builder(703)
    b.part = None
    rng = random.Random(11)
    paper = craft.tinted(NIGHT_BLUE, 0.85, 0.08, 40.0, sheen=0.2)
    edge = craft.tinted(el.shade(NIGHT_BLUE, 0.7), 0.85, 0.05, 40.0)
    glitter = craft.tinted(SILVER, 0.35, 0.05, 30.0)
    # the sheet with two stars cut out, at the back middle (clear of the bat cut-out and the pot)
    w, h = 0.26, 0.19
    sheet = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
    holes = [[(x * 0.9 - 0.055, z * 0.9 + 0.005) for x, z in ccw(star_pts(0.052, STAR_INNER))[::-1]],
             [(x * 0.75 + 0.065, z * 0.75 + 0.02) for x, z in ccw(star_pts(0.052, STAR_INNER))[::-1]]]
    lay = 0.0045  # over the table's kraft sheet and its tape (lanterns.build_table: their tops at 0.003 and 0.0035)
    with b.at(T(0.13, 0.17, lay) @ R("Z", 9) @ R("X", 90)):  # R("X", 90): the sheet's +Y face looks up
        holed_sheet(b, paper, sheet, holes, 0.0, 0.0012, 1.0, edge_mat=edge)
    # offcuts: the corner triangles a star leaves behind, slivers, and two whole little stars
    with b.at(T(-0.05, -0.16, 0.0)):
        cuts = []
        for k in range(7):
            a = rng.uniform(0, 360)
            pts = [(0.0, 0.0), (rng.uniform(0.025, 0.04), rng.uniform(-0.006, 0.006)), (rng.uniform(0.01, 0.02), rng.uniform(0.018, 0.03))]
            cuts.append((pts, (rng.uniform(-0.17, 0.2), rng.uniform(-0.09, 0.05)), a))
        for pts, (x, y), a in cuts:
            with b.at(T(x, y, lay + 0.0006 * rng.random()) @ R("Z", a) @ R("X", 90)):
                b.prism(paper, pts, 0.0008, tint=b.vary(0.85, 1.05))
        for k, (x, y, s) in enumerate(((0.14, -0.04, 0.04), (-0.12, 0.02, 0.032))):
            with b.at(T(x, y, lay + 0.0012) @ R("Z", 20 + 47 * k) @ R("X", 90)):
                b.prism(paper, star_pts(s, STAR_INNER), 0.0009, tint=1.0)
        # glitter spilled over the kraft sheet: a fan of flecks, dense at the shaker's mouth
        for k in range(150):
            r = 0.2 * rng.random() ** 0.7
            a = math.radians(rng.uniform(-40, 70))
            x, y = 0.45 - r * math.cos(a), 0.08 - r * math.sin(a) * 0.6  # (this block is offset by (-0.05, -0.16))
            p = Vector((x, y, lay + 0.0016))
            _fleck(b, glitter, p, Vector((0, 0, 1)), Vector((1, 0, 0)), rng.uniform(0.0035, 0.006), rng.uniform(0, 180))
        # the glitter shaker on its side, its silver cap toward the spill
        with b.at(T(0.55, 0.08, 0.0195) @ R("Z", 160) @ R("Y", 90)):
            b.lathe(craft.paint(), [(0.0, -0.035), (0.018, -0.035), (0.019, 0.025), (0.0, 0.025)], 12, tint=lc(H(0xC9D2E0)))
            b.lathe(craft.paint(), [(0.0, 0.025), (0.02, 0.025), (0.02, 0.042), (0.0, 0.044)], 12, tint=lc(SILVER))
            b.lathe(craft.paint(), [(0.0185, -0.01), (0.0195, -0.01), (0.0195, 0.012), (0.0185, 0.012)], 12, tint=lc(NIGHT_BLUE))
    return b.finish(TABLE_SCRAPS)


# ==================================================================================================================
# The lantern string over Pip's porch
# ==================================================================================================================

# Along the front edge of Pip's porch roof (pip_house: its edge at world z -16.5, 2.865 m, the striped valance hanging
# 0.2 m under it): the cord runs just in front of the valance's top, so the lanterns hang over its stripes and read from
# the street. Short lanterns and a nearly taut cord keep every lantern's tassel above 2.55 m, out of the play camera on
# the porch (C01Cutscenes.PorchPlayView: the top of its frame is 21 degrees up; the lanterns sit 25 degrees up or more).
STRING_HALF = 2.1  # the hooks at x = +-2.1 (inside the porch roof's +-2.2)
STRING_SAG = 0.03
STRING_T = (0.1, 0.3, 0.5, 0.7, 0.9)  # where along the cord each lantern hangs
SMALL = dict(r=0.072, h=0.14, ribs=6, paper=H(0xF6D365), unlit=H(0x8E7E58), light=H(0xFFD877))  # round and squat
BIG = dict(r=0.098, h=0.18, ribs=7, paper=BONE, unlit=H(0x9A9080), light=H(0xFFE2A8))
STRING_DROP = 0.012  # from the cord to the lantern's top cap


def string_length(big):
    """From a lantern's hang point on the cord down to its tassel's tip."""
    d = BIG if big else SMALL
    return STRING_DROP + 0.018 + d["h"] + 0.04


def string_hangs():
    """Hang points (x, z) of the five lanterns on the cord, left to right seen from the front."""
    out = []
    for t in STRING_T:
        x = -STRING_HALF + 2 * STRING_HALF * t
        z = -STRING_SAG * 4 * t * (1 - t)
        out.append((x, z))
    return out


def _barrel_profile(r, h, ribs, k=1.0):
    """An accordion paper lantern: a tall rounded barrel with horizontal ribs (never a pumpkin's vertical lobes)."""
    prof = []
    n = ribs * 2
    for i in range(n + 1):
        t = i / n
        z = -h / 2 + h * t
        bulge = math.sin(math.pi * (0.08 + 0.84 * t)) ** 0.6
        rr = r * (0.55 + 0.45 * bulge) * (0.965 if i % 2 else 1.0)
        prof.append((rr * k, z))
    return prof


def _string_lantern(b, craft, n, hang, big, bat_mat=None):
    """Lantern n hanging from `hang` (x, y, z) in the model: caps, loop and unlit paper on `StringLantern{n}`, the lit
    paper on `PaperLanternString{n}_Glow`."""
    d = BIG if big else SMALL
    r, h = d["r"], d["h"]
    paint = craft.paint()
    hx, hy, hz = hang
    drop = STRING_DROP
    cz = hz - drop - 0.018 - h / 2
    b.part = string_lantern(n)
    b.rod(paint, (hx, hy, hz), (hx, hy, hz - drop), 0.0025, 4, lc(INK))
    b.ring(paint, 0.006, 0.0095, 0.004, T(hx, hy - 0.002, hz - 0.0045) @ R("Y", 0), segs=8, tint=lc(INK), chamfer=0.0)
    for zz, rr in ((cz + h / 2 + 0.008, r * 0.62), (cz - h / 2 - 0.008, r * 0.62)):
        b.cyl(paint, rr, 0.02, T(hx, hy, zz), segments=10, tint=lc(INK))
    b.lathe(paint, [(0.0, cz - h / 2 - 0.018), (0.007, cz - h / 2 - 0.02), (0.0, cz - h / 2 - 0.04)], 6, T(hx, hy, 0.0), tint=lc(INK))
    unlit = craft.tinted(d["unlit"], 0.9, 0.12, 30.0, sheen=0.2)
    band = h / (2 * d["ribs"])

    def shade(c):  # every other accordion fold a shade darker (c: the face centre in the lathe's own frame)
        g = 0.84 if int((c.z + h / 2) / band) % 2 else 1.0
        return (g, g, g)
    b.lathe(unlit, _barrel_profile(r, h, d["ribs"]), 12, T(hx, hy, cz), tint=shade)
    glow = ln.paper_glow(craft, (hx, hy, cz - 0.01), max(r, h / 2) * 1.25, d["light"])
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = string_glow(n)
    b.lathe(glow, _barrel_profile(r, h, d["ribs"], 1.025), 12, T(hx, hy, cz), tint=shade)
    b.glow_tag = prev
    if big:  # Pip's bat in ink on the big lantern, front and back, curved round the barrel
        for side in (-1, 1):
            bat = el.co.bat_outline(0.12)
            pts = [(hx + x, cz + 0.01 + z) for x, z in bat]
            bm = bmesh.new()
            vs = []
            for x, z in pts:
                lx = x - hx
                ang = lx / (r * 1.06)
                yy = hy + side * r * 1.06 * math.cos(ang) * (0.55 + 0.45 * math.sin(math.pi * (0.08 + 0.84 * ((z - cz + h / 2) / h))) ** 0.6)
                vs.append(bm.verts.new((hx + r * 1.06 * math.sin(ang), yy + side * 0.003, z)))
            bm.faces.new(vs)
            bmesh.ops.triangulate(bm, faces=bm.faces[:])
            _flip_to(bm, side)
            b.add_bm(bm, bat_mat or paint, None, lc(INK), smooth=False)
    b.part = None
    return cz


def string_pivots():
    return {string_lantern(i + 1): T(x, 0.0, z) for i, (x, z) in enumerate(string_hangs())}


def string_nest():
    return {string_glow(i + 1) + "_Glow": string_lantern(i + 1) for i in range(STRING_COUNT)}


def build_string(craft):
    b = Builder(704)
    b.part = None
    paint = craft.paint()
    cord = el.catenary((-STRING_HALF, 0.0, 0.0), (STRING_HALF, 0.0, 0.0), STRING_SAG, 20)
    for p, q in zip(cord, cord[1:]):
        b.rod(paint, p, q, 0.0042, 5, lc(H(0xE9DCC4)))
    for sx in (-1, 1):  # the screw hooks under the valance's ends, and a little bow of the cord
        b.rod(paint, (sx * STRING_HALF, 0.0, 0.0), (sx * STRING_HALF, 0.0, 0.035), 0.004, 5, lc(INK))
        b.ring(paint, 0.008, 0.012, 0.004, T(sx * STRING_HALF, -0.002, 0.0), segs=8, tint=lc(INK), chamfer=0.0)
        b.box(paint, (0.03, 0.03, 0.012), (sx * STRING_HALF, 0.0, 0.041), bevel=0.003, tint=lc(INK))
        for s in (-1, 1):
            b.prism(paint, [(0.0, 0.0), (s * 0.035, 0.018), (s * 0.03, -0.016)], 0.004, T(sx * STRING_HALF, -0.006, -0.012), tint=lc(E["orange"]))
    for i, (x, z) in enumerate(string_hangs()):
        _string_lantern(b, craft, i + 1, (x, 0.0, z), i + 1 == STRING_BIG)
    return b.finish(STRING)


# ==================================================================================================================
# The detective badge
# ==================================================================================================================

BADGE_R = 0.045  # 9 cm across: a toy-sized badge that still reads on Pip's cape from the play camera
BADGE_T = 0.004


def badge_parts():
    return {p: T(0, 0, 0) for p in BADGE_STEPS}


def build_badge(craft):
    """Front toward -Y; the felt's back face at y = 0 (the origin, where it is pinned)."""
    b = Builder(705)
    b.part = None
    felt = craft.tinted((1.0, 1.0, 1.0), 0.97, 0.18, 60.0, sheen=0.35)
    thread = craft.tinted((1.0, 1.0, 1.0), 0.8, 0.1, 80.0, sheen=0.2)
    paint = craft.paint()
    R0 = 0.036  # the design radius: everything below is drawn at it and scaled to BADGE_R
    with b.at(S(BADGE_R / R0)):
        y0 = -BADGE_T  # the felt's front face
        b.disc(felt, R0, BADGE_T, T(0, y0, 0), segs=32, tint=lc(VIOLET_FELT), bevel=0.0012)
        # blanket stitches round the edge: little orange ticks over the rim
        n = 28
        for k in range(n):
            a = 2 * math.pi * (k + 0.5) / n
            c, s = math.cos(a), math.sin(a)
            p0 = (c * (R0 - 0.0055), s * (R0 - 0.0055))
            p1 = (c * (R0 + 0.0006), s * (R0 + 0.0006))
            ribbon(b, thread, [p0, p1], 0.0016, lc(E["orange"]), y=y0 - 0.0006)
        ring = [(math.cos(2 * math.pi * k / 40) * (R0 - 0.0018), math.sin(2 * math.pi * k / 40) * (R0 - 0.0018)) for k in range(41)]
        ribbon(b, thread, ring, 0.0013, lc(E["orange"]), y=y0 - 0.0007)
        # the stitched lantern: a barrel outline in orange thread, ribs, caps, a loop and a candy flame
        cx, cz, hw, hh = -0.003, -0.003, 0.0105, 0.0135
        barrel = [(cx + hw * math.copysign(abs(math.cos(t)) ** 0.75, math.cos(t)), cz + hh * math.copysign(abs(math.sin(t)) ** 0.75, math.sin(t)))
                  for t in [2 * math.pi * k / 28 for k in range(29)]]
        flat_poly(b, felt, barrel[:-1], y0 - 0.0005, -1, lc(E["orange"]))  # an orange felt patch under the stitches
        ribbon(b, thread, barrel, 0.0016, lc(BONE), y=y0 - 0.0011)
        for sz in (-1, 1):
            ribbon(b, thread, [(cx - hw * 0.8, cz + sz * hh * 0.55), (cx, cz + sz * hh * 0.66), (cx + hw * 0.8, cz + sz * hh * 0.55)], 0.0012,
                   lc(H(0xB85A1E)), y=y0 - 0.0010)
            flat_poly(b, felt, [(cx - 0.006, cz + sz * hh), (cx + 0.006, cz + sz * hh), (cx + 0.005, cz + sz * (hh + 0.003)),
                                (cx - 0.005, cz + sz * (hh + 0.003))], y0 - 0.0012, -1, lc(INK))
        ribbon(b, thread, el.arc(cx, cz + hh + 0.006, 0.004, 0, 180, 6), 0.0012, lc(INK), y=y0 - 0.0012)
        flat_poly(b, felt, [(cx, cz - 0.0062), (cx + 0.0042, cz - 0.001), (cx + 0.0022, cz + 0.0045), (cx, cz + 0.0072), (cx - 0.0022, cz + 0.0045),
                            (cx - 0.0042, cz - 0.001)], y0 - 0.0016, -1, lc(E["candy"]))
        # the steps: each a felt star (or the ribbon tails, or a candy rim), a separate child so later cases show it
        stars = {"BadgeStar1": (0.019, 0.015, 0.0095, 12), "BadgeStar2": (-0.02, 0.016, 0.0082, -10), "BadgeStar3": (0.0, 0.026, 0.0072, 0)}
        for part, (x, z, r, rot) in stars.items():
            b.part = part
            pts = [(x + px * math.cos(math.radians(rot)) - pz * math.sin(math.radians(rot)), z + px * math.sin(math.radians(rot)) + pz * math.cos(math.radians(rot)))
                   for px, pz in star_pts(r, 0.47)]
            b.prism(felt, pts, 0.0016, T(0, y0 - 0.0018, 0), tint=lc(E["candy"]))
            ribbon(b, thread, pts + [pts[0]], 0.0007, lc(H(0xC9902E)), y=y0 - 0.0035)
        b.part = "BadgeRibbon"
        for s, rgb in ((-1, E["orange"]), (1, E["plum"])):
            tail = [(s * 0.004, -R0 + 0.004), (s * 0.016, -R0 - 0.03), (s * 0.009, -R0 - 0.026), (s * 0.004, -R0 - 0.032),
                    (s * -0.004, -R0 + 0.004)]
            b.prism(felt, ccw(tail), 0.0018, T(0, 0.0004 + (0.0006 if s > 0 else 0.0), 0), tint=lc(rgb))
        b.part = "BadgeRim"
        b.ring(felt, R0 + 0.0004, R0 + 0.0042, BADGE_T * 0.9, T(0, y0 - 0.0004, 0), segs=32, tint=lc(E["candy"]), chamfer=0.0008)
        b.part = None
        # the pin on the back: a brass bar and a catch
        b.box(paint, (0.03, 0.002, 0.003), (0, 0.0012, 0.006), bevel=0.0, tint=lc(E["brass"]))
        b.box(paint, (0.006, 0.003, 0.006), (0.015, 0.0015, 0.006), bevel=0.0, tint=lc(E["brass"]))
        b.part = None
    return b.finish(BADGE)


# ==================================================================================================================
# June's star paper and the old drawing
# ==================================================================================================================

def _curled_sheet(b, mat, w, h, tint, curl=0.012, folds=(), cols=8, rows=6, M=None, side=-1, y0=0.0, crease=0.0):
    """A paper sheet (x across, z up), gently curled toward -Y at its sides, creased along `folds` ((axis, at) pairs)."""
    bm = bmesh.new()
    grid = []
    for j in range(rows + 1):
        row = []
        for i in range(cols + 1):
            x = -w / 2 + w * i / cols
            z = -h / 2 + h * j / rows
            y = y0 - curl * (abs(x) / (w / 2)) ** 2
            for axis, at in folds:
                d = abs((x if axis == "x" else z) - at)
                y += crease * max(0.0, 1.0 - d / (w / cols * 1.01))
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(cols):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    _flip_to(bm, side)
    b.add_bm(bm, mat, M, tint, smooth=True)
    return grid


def build_star_paper(craft):
    """June's sheet: one star cut out, one half cut (a slit along two edges), glitter along the top edge."""
    b = Builder(706)
    b.part = None
    rng = random.Random(5)
    paper = craft.tinted(NIGHT_BLUE, 0.85, 0.08, 40.0, sheen=0.2)
    back = craft.tinted(el.shade(NIGHT_BLUE, 1.25), 0.9, 0.06, 40.0)
    glitter = craft.tinted(SILVER, 0.35, 0.05, 30.0)
    w, h = 0.21, 0.15
    hole = [(x - 0.045, z + 0.0) for x, z in ccw(star_pts(0.045, STAR_INNER))[::-1]]
    sheet = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
    holed_sheet(b, paper, sheet, [hole], -0.0006, 0.0006, 1.0, edge_mat=back)
    # the second star, half cut: pencil-thin silver slits along four of its edges, its point lifting a little
    pts = star_pts(0.04, STAR_INNER)
    cut = [(x + 0.055, z + 0.005) for x, z in pts[:5]]
    ribbon(b, glitter, cut, 0.0012, 1.0, y=-0.0009)
    tip = [(0.055 + pts[0][0] - 0.009, 0.005 + pts[0][1] - 0.016), (0.055 + pts[0][0], 0.005 + pts[0][1]), (0.055 + pts[0][0] + 0.009, 0.005 + pts[0][1] - 0.016)]
    with b.at(T(0, -0.003, 0) @ R("X", -12)):
        flat_poly(b, paper, tip, -0.0009, -1, 1.0)
    # glitter along the top edge, both faces
    for side in (-1, 1):
        for k in range(36):
            x = rng.uniform(-w / 2 + 0.01, w / 2 - 0.01)
            z = h / 2 - 0.012 * rng.random() ** 1.5 - 0.002
            _fleck(b, glitter, Vector((x, side * 0.0012, z)), Vector((0, side, 0)), Vector((1, 0, 0)), rng.uniform(0.0025, 0.004), rng.uniform(0, 180))
    return b.finish(STAR_PAPER)


DRAWING_W, DRAWING_H = 0.3, 0.22  # a child's drawing sheet, folded in four


def drawing_paint_path():
    out = os.environ.get("CASE01_DRAWING") or os.path.join(bpy.app.tempdir or "/tmp", "case01_drawing.png")
    if not os.path.exists(out):
        import subprocess
        subprocess.run(["python3", os.path.join(HERE, "case01_paint.py"), "drawing", out, "1024"], check=True)  # system Python: Pillow
    return out


def drawing_material(craft):
    """The crayon drawing mapped by the sheet's own coordinates (x across, z up), as base colour and as light."""
    def build():
        mat = bpy.data.materials.new("Case01Drawing")
        mat.use_nodes = True
        nodes, links = mat.node_tree.nodes, mat.node_tree.links
        bsdf = nodes["Principled BSDF"]
        coord = nodes.new("ShaderNodeTexCoord")
        split = nodes.new("ShaderNodeSeparateXYZ")
        links.new(coord.outputs["Object"], split.inputs[0])
        u = nodes.new("ShaderNodeMath")
        u.operation = "MULTIPLY_ADD"
        u.inputs[1].default_value, u.inputs[2].default_value = 1.0 / DRAWING_W, 0.5
        links.new(split.outputs["X"], u.inputs[0])
        v = nodes.new("ShaderNodeMath")
        v.operation = "MULTIPLY_ADD"
        v.inputs[1].default_value, v.inputs[2].default_value = 1.0 / DRAWING_H, 0.5
        links.new(split.outputs["Z"], v.inputs[0])
        uv = nodes.new("ShaderNodeCombineXYZ")
        links.new(u.outputs[0], uv.inputs["X"])
        links.new(v.outputs[0], uv.inputs["Y"])
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(drawing_paint_path(), check_existing=True)
        tex.extension = "EXTEND"
        links.new(uv.outputs[0], tex.inputs["Vector"])
        links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 1.0
        bsdf.inputs["Roughness"].default_value = 0.9
        mat["glow"] = 1.0
        return mat
    return craft._cached(("case01_drawing",), build)


def build_drawing(craft):
    """The old drawing, unfolded: the drawn face lit paint (`CrestSignDrawing_Glow`), the back plain old paper."""
    b = Builder(707)
    b.part = None
    old = craft.tinted(H(0xE8D7AE), 0.95, 0.14, 25.0)
    folds = (("x", 0.0), ("z", 0.0))
    _curled_sheet(b, drawing_material(craft), DRAWING_W, DRAWING_H, 1.0, curl=0.006, folds=folds, cols=12, rows=8, side=-1, y0=-0.0004,
                  crease=-0.004)
    _curled_sheet(b, old, DRAWING_W, DRAWING_H, 1.0, curl=0.006, folds=folds, cols=6, rows=4, side=1, y0=0.0004, crease=-0.004)
    return b.finish(DRAWING)


# ==================================================================================================================
# The round window's lamp card
# ==================================================================================================================

WINDOW_R = 0.58  # the owl house's lit pane (porch_kit.round_window: radius 0.56 + 0.02)
WINDOW_PANE_Y = -0.03  # the lit pane's front, from the window's frame origin
WINDOW_CUTS_Y = -0.0815  # the frontmost painted layer on the pane (owl_house: owl lantern, flags)
WINDOW_HAT_Y = -0.0835  # the hat: in front of the painted layers, behind the sill
WINDOW_SILL_Y = -0.0865  # the sill silhouettes and the lamp
WINDOW_SILL_TOP = -0.27  # the sill's top edge, from the window's centre
WINDOW_HAT_X = 0.17
WINDOW_HAT_DUCK = 0.36  # lowering the hat this far (along the model's -Z in Unity... its local down) hides it
HAT_H = 0.33


def window_pivots():
    return {WINDOW_HAT: T(WINDOW_HAT_X, WINDOW_HAT_Y, WINDOW_SILL_TOP)}


def _clip_disc(pts, r):
    """Keep a silhouette inside the pane: points pulled in to radius r."""
    out = []
    for x, z in pts:
        d = math.hypot(x, z)
        out.append((x * r / d, z * r / d) if d > r else (x, z))
    return out


def build_window_card(craft):
    b = Builder(708)
    b.part = None
    sill = craft.tinted(H(0x261C36), 0.9, 0.12, 12.0)
    ink = craft.tinted(INK, 0.85, 0.08, 12.0)
    r = WINDOW_R - 0.004
    # the sill: a circle segment under WINDOW_SILL_TOP, with books on the right and the lamp's base on the left
    seg = [(x, z) for x, z in el.arc(0.0, 0.0, r, 180 + math.degrees(math.asin(-WINDOW_SILL_TOP / r)), 360 - math.degrees(math.asin(-WINDOW_SILL_TOP / r)), 24)]
    flat_poly(b, sill, seg, WINDOW_SILL_Y, -1, 1.0)
    books = [(0.3, WINDOW_SILL_TOP - 0.01), (0.47, WINDOW_SILL_TOP - 0.01), (0.47, WINDOW_SILL_TOP + 0.05), (0.44, WINDOW_SILL_TOP + 0.05),
             (0.44, WINDOW_SILL_TOP + 0.1), (0.36, WINDOW_SILL_TOP + 0.1), (0.36, WINDOW_SILL_TOP + 0.06), (0.3, WINDOW_SILL_TOP + 0.06)]
    flat_poly(b, sill, _clip_disc(books, r), WINDOW_SILL_Y - 0.0004, -1, 1.0)
    lx = -0.27
    base = [(lx - 0.05, WINDOW_SILL_TOP - 0.01), (lx + 0.05, WINDOW_SILL_TOP - 0.01), (lx + 0.035, WINDOW_SILL_TOP + 0.02), (lx + 0.012, WINDOW_SILL_TOP + 0.03),
            (lx + 0.012, WINDOW_SILL_TOP + 0.12), (lx - 0.012, WINDOW_SILL_TOP + 0.12), (lx - 0.012, WINDOW_SILL_TOP + 0.03), (lx - 0.035, WINDOW_SILL_TOP + 0.02)]
    flat_poly(b, sill, base, WINDOW_SILL_Y - 0.0004, -1, 1.0)
    # the lamp's paper shade: lit, flickered by the game
    shade = ln.paper_glow(craft, (lx, WINDOW_SILL_Y, WINDOW_SILL_TOP + 0.17), 0.12, H(0xFFB45A))
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = WINDOW_LAMP_GLOW
    st_ = WINDOW_SILL_TOP
    flat_poly(b, shade, [(lx - 0.085, st_ + 0.11), (lx + 0.085, st_ + 0.11), (lx + 0.055, st_ + 0.24), (lx - 0.055, st_ + 0.24)], WINDOW_SILL_Y - 0.0008, -1, 1.0)
    b.glow_tag = prev
    for z in (st_ + 0.11, st_ + 0.24):  # ink rims of the shade
        w = 0.085 if z < st_ + 0.2 else 0.055
        ribbon(b, ink, [(lx - w - 0.004, z), (lx + w + 0.004, z)], 0.012, 1.0, y=WINDOW_SILL_Y - 0.0012)
    # June's hat: the round top of a head under a wide brim, a tall cone with a bent tip (behind the sill)
    b.part = WINDOW_HAT
    hx, hz = WINDOW_HAT_X, WINDOW_SILL_TOP - 0.02
    head = [(hx + 0.07 * math.cos(math.radians(a)), hz + 0.08 * math.sin(math.radians(a))) for a in range(0, 181, 15)]
    hat = [(hx - 0.13, hz + 0.075), (hx + 0.13, hz + 0.075), (hx + 0.12, hz + 0.095), (hx + 0.06, hz + 0.1), (hx + 0.045, hz + 0.2),
           (hx + 0.03, hz + 0.28), (hx + 0.06, hz + HAT_H - 0.01), (hx + 0.085, hz + HAT_H - 0.035), (hx + 0.05, hz + HAT_H + 0.005), (hx + 0.012, hz + 0.29),
           (hx - 0.03, hz + 0.18), (hx - 0.06, hz + 0.1), (hx - 0.12, hz + 0.095)]
    flat_poly(b, ink, head, WINDOW_HAT_Y, -1, 1.0)
    flat_poly(b, ink, hat, WINDOW_HAT_Y - 0.0004, -1, 1.0)
    b.part = None
    return b.finish(WINDOW_CARD)


# ==================================================================================================================
# The side gate
# ==================================================================================================================

GATE_OPENING = 1.0  # between the posts' inner faces
POST_W = 0.13
POST_H = 1.16
LEAF_W = GATE_OPENING - 0.03  # hinge and latch clearances
LEAF_H = 0.92  # the tallest picket (the leaf is arched)
LEAF_LIFT = 0.07  # the leaf's bottom over the ground
HINGE_X = GATE_OPENING / 2 - 0.012  # the hinge axis (on the +X post's inner face)
HINGE_Y = 0.0
LATCH_PIVOT = (-GATE_OPENING / 2 + 0.17, -0.032, 0.72)  # on the leaf's street face, near its free edge
LATCH_REACH = 0.167  # the lever's length toward -X: its tip rests in the keeper on the -X post's inner face
GATE_OPEN_DEG = 72.0  # how far the open leaf swings (toward +Y), about the upright hinge
LATCH_UP_DEG = 38.0
GATE_LATCH_UP = "SideGateLatchUp"


def gate_pivots():
    return {GATE_LEAF: T(HINGE_X, HINGE_Y, 0.0)}


def gate_nest():
    """Both latch states ride on the leaf (they share its hinge frame); the game shows one of them."""
    return {GATE_LATCH: GATE_LEAF, GATE_LATCH_UP: GATE_LEAF}


def build_gate(craft):
    """Shut, latched: the leaf in the opening, the lever down in its keeper."""
    import porch_kit as pk
    b = Builder(709)
    b.part = None
    P = pk.paints(craft)
    green = craft.timber(PICKET, "Z", wear=0.35, bare=E["timber_dark"])
    green_x = craft.timber(PICKET, "X", wear=0.35, bare=E["timber_dark"])
    iron = craft.tinted(INK, 0.5, 0.1, 6.0)
    for sx in (-1, 1):  # the posts, like the front fence's newels, a bat-ear finial
        x = sx * (GATE_OPENING / 2 + POST_W / 2)
        b.box(P["trim_z"], (POST_W, POST_W, POST_H), (x, 0.0, POST_H / 2), bevel=0.018)
        b.box(P["trim_z"], (POST_W + 0.04, POST_W + 0.04, 0.04), (x, 0.0, POST_H), bevel=0.012)
        b.lathe(P["trim_z"], [(0.07, 0.0), (0.08, 0.03), (0.045, 0.09), (0.0, 0.14)], 4, T(x, 0.0, POST_H + 0.02) @ R("Z", 45))
        b.box(P["orange"], (POST_W + 0.005, POST_W + 0.005, 0.03), (x, 0.0, POST_H - 0.12), bevel=0.006, tint=1.0)
    # the keeper on the -X post (the lever drops into it) and the hinge pintles on the +X post
    kx = -GATE_OPENING / 2
    b.box(iron, (0.02, 0.05, 0.012), (kx + 0.01, LATCH_PIVOT[1] - 0.004, LATCH_PIVOT[2] - 0.022), bevel=0.003, tint=1.0)
    b.prism(iron, [(0.0, 0.0), (0.04, 0.0), (0.04, 0.012), (0.012, 0.012), (0.012, 0.055), (0.0, 0.055)], 0.012,
            T(kx - 0.002, LATCH_PIVOT[1] - 0.01, LATCH_PIVOT[2] - 0.028), tint=1.0)
    for z in (0.22, 0.8):
        b.cyl(iron, 0.012, 0.08, T(HINGE_X, HINGE_Y, z + 0.02), segments=8, tint=1.0)
        b.box(iron, (0.03, 0.03, 0.03), (GATE_OPENING / 2 + 0.01, 0.0, z + 0.02), bevel=0.004, tint=1.0)
    # the leaf (pivot on the hinge axis)
    b.part = GATE_LEAF
    x0, x1 = -GATE_OPENING / 2 + 0.015, GATE_OPENING / 2 - 0.015
    n = 7
    w = 0.085
    for i in range(n):
        t = (i + 0.5) / n
        x = x0 + (x1 - x0) * t
        top = LEAF_H - 0.12 + 0.12 * math.sin(math.pi * t) + b.rng.uniform(-0.01, 0.01)
        out = [(-w / 2, 0.0), (w / 2, 0.0), (w / 2, top - 0.07), (0.0, top), (-w / 2, top - 0.07)]
        b.prism(green, out, 0.024, T(x, -0.02, LEAF_LIFT) @ R("Y", b.rng.uniform(-1.5, 1.5)), bevel=0.007)
    for z in (0.24, 0.7):
        b.box(P["trim_x"], (x1 - x0, 0.034, 0.07), ((x0 + x1) / 2, 0.012, z), bevel=0.01)
    brace = math.degrees(math.atan2(0.46, x1 - x0 - 0.08))
    b.box(P["trim_x"], (math.hypot(0.46, x1 - x0 - 0.08), 0.03, 0.06), ((x0 + x1) / 2, 0.016, 0.47), bevel=0.01, rot=R("Y", brace))
    for z in (0.24, 0.7):  # strap hinges on the rails' back, from the hinge side
        b.box(iron, (0.2, 0.012, 0.035), (x1 - 0.1, 0.035, z), bevel=0.003, tint=1.0)
        b.cyl(iron, 0.014, 0.05, T(HINGE_X, HINGE_Y, z), segments=8, tint=1.0)
    # a little painted bat on the leaf's street face: Pip's gate
    pr.bat(b, craft.paper_white(), 0.2, T(0.0, -0.034, 0.47) @ R("Y", 0), fold=0.12)
    # the latch's bar bracket on the leaf (fixed), the lever itself is its own part
    b.box(iron, (0.03, 0.02, 0.05), (LATCH_PIVOT[0], LATCH_PIVOT[1] + 0.008, LATCH_PIVOT[2]), bevel=0.004, tint=1.0)
    # the thumb lever, twice: down in its keeper (`SideGateLatch`) and lifted (`SideGateLatchUp`); the game shows one
    for part, up in ((GATE_LATCH, 0.0), (GATE_LATCH_UP, LATCH_UP_DEG)):
        b.part = part
        with b.at(T(*LATCH_PIVOT) @ R("Y", up)):  # +Y turn lifts the -X tip
            b.cyl(iron, 0.012, 0.02, T(0.0, -0.008, 0.0) @ R("X", 90), segments=8, tint=1.0)
            b.box(iron, (LATCH_REACH, 0.012, 0.018), (-LATCH_REACH / 2, -0.012, 0.0), bevel=0.003, tint=1.0)
            b.lathe(iron, [(0.0, 0.0), (0.014, 0.0), (0.016, 0.012), (0.0, 0.016)], 8, T(-0.045, -0.012, 0.0) @ R("X", 90),
                    tint=lc(H(0x4A3F5A)))  # the thumb's round pad, where a hand presses
    b.part = None
    return b.finish(GATE)


# ==================================================================================================================
# The hedge module, the pumpkin bed and the prints
# ==================================================================================================================

# The heart's south hedge line (EnvironmentLayout.HedgeLineZ -17.5) has a 6 m module at x 3..9 east of Pip's house; the
# side passage replaces it with the gate (1.26 m over its posts) between two of these modules: (6 - 1.26) / 2 each.
HEDGE_LEN = 2.37


def build_hedge(craft):
    # the builder's leaves reach about 0.13 m past each end (the street's 6 m modules overlap their neighbours so): built
    # 0.17 m short, the module tucks its leaves round the gate post and its neighbour without poking into the opening
    return st.build_hedge_long(craft, w=HEDGE_LEN - 0.17, d=0.8, h=1.05, seed=131, name=HEDGE)


BED_W, BED_D = 1.7, 1.1  # along x, along y
BED_EDGE_H = 0.085
SOIL_TOP = 0.045
PATCH_Y = (-BED_D / 2 + 0.08, 0.05)  # the smooth front patch (where the prints go), y from .. to


def soil_height(x, y):
    """The soft soil's surface (z) over the bed: smooth and level in the front patch, mounded round the vines."""
    if y <= PATCH_Y[1]:
        return SOIL_TOP  # level, so the prints (and Pip's boot print) lie flat on it
    return SOIL_TOP + 0.022 * min(1.0, (y - PATCH_Y[1]) / 0.2) + 0.004 * math.sin(x * 9.0 + 0.7) * math.sin(y * 7.0)


def build_bed(craft):
    import backyards as bk
    b = Builder(710)
    b.part = None
    P = bk.paints(craft)
    rng = b.rng
    soil = craft.tinted(SOIL, 0.97, 0.35, 22.0)
    # the soil: a gently mounded sheet inside the edging, raked lines across the front patch
    nx, ny = 16, 11
    hw, hd = BED_W / 2 - 0.045, BED_D / 2 - 0.045
    bm = bmesh.new()
    grid = [[bm.verts.new((-hw + 2 * hw * i / nx, -hd + 2 * hd * j / ny, soil_height(-hw + 2 * hw * i / nx, -hd + 2 * hd * j / ny))) for i in range(nx + 1)]
            for j in range(ny + 1)]
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    bm.normal_update()
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.z < 0])
    b.add_bm(bm, soil, None, lambda c: (0.92 + 0.12 * (0.5 + 0.5 * math.sin(c.y * 70)),) * 3, smooth=True)
    # timber edging, low enough for Pip to step over, chunky enough to read as a bed
    for side in (-1, 1):
        b.box(P["wood_x"], (BED_W, 0.07, BED_EDGE_H), (0, side * (BED_D / 2 - 0.035), BED_EDGE_H / 2), bevel=0.012)
        b.box(P["wood"], (0.07, BED_D - 0.14, BED_EDGE_H), (side * (BED_W / 2 - 0.035), 0, BED_EDGE_H / 2), bevel=0.012)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box(P["post"], (0.08, 0.08, BED_EDGE_H + 0.03), (sx * (BED_W / 2 - 0.04), sy * (BED_D / 2 - 0.04), (BED_EDGE_H + 0.03) / 2), bevel=0.01)
    # the vine along the back, felt leaves, three pumpkins (one small and green, still growing)
    greens = craft.tinted(H(0x4E7A3A), 0.92, 0.3, 8.0)
    vine = [Vector((-hw + 0.12 + k * (2 * hw - 0.24) / 8, 0.3 + 0.08 * math.sin(k * 1.5), 0.0)) for k in range(9)]
    for p in vine:
        p.z = soil_height(p.x, p.y) + 0.012
    for p, q in zip(vine, vine[1:]):
        b.rod(greens, p, q, 0.016, 5)
    for k in range(11):
        p = vine[0].lerp(vine[-1], (k + 0.5) / 11) + Vector((0, rng.uniform(-0.12, 0.16), 0.03))
        size = rng.uniform(0.18, 0.26)
        leaf = [(0.0, 0.0), (0.5 * size, 0.25 * size), (0.42 * size, 0.7 * size), (0.0, size), (-0.42 * size, 0.7 * size), (-0.5 * size, 0.25 * size)]
        b.prism(P["leaf_felt"], leaf, 0.01, T(*p) @ R("Z", rng.uniform(0, 360)) @ R("X", 70 + rng.uniform(-10, 20)), tint=b.vary(0.7, 1.15))
    for x, y, rr, rgb in ((-0.45, 0.27, 0.2, E["orange"]), (0.2, 0.33, 0.24, H(0xE07A22)), (0.6, 0.2, 0.11, H(0x8DA855))):
        pr.pumpkin(b, craft, rr, 0.78, T(x, y, soil_height(x, y) - 0.01) @ R("Z", rng.uniform(-30, 30)), style=None, rgb=rgb, per_lobe=2)
    # a couple of fallen maple leaves on the edging and the soil (not on the patch)
    for k, (x, y, a) in enumerate(((-0.78, -0.2, 30), (0.74, 0.05, 140), (-0.2, 0.47, 75))):
        pr.leaf(b, craft, T(x, y, BED_EDGE_H + 0.006 if abs(x) > 0.7 else soil_height(x, y) + 0.01) @ R("Z", a) @ R("X", 85), 0.13,
                (E["leaf_a"], E["leaf_b"], E["leaf_c"])[k], low=True)
    return b.finish(BED)


# --- prints -------------------------------------------------------------------------------------------------------

POINTY_LEN, POINTY_W = 0.152, 0.058  # under Pip's 0.203 x 0.092 sole: clearly smaller, narrow, a pointed toe
BOOT_LEN, BOOT_W = 0.203, 0.092
PRINT_STEP = 0.27  # heel to heel along the trail
PRINT_GAIT = 0.055  # each print's offset from the trail's line


def pointy_outline(left=True, n=28):
    """A pointy-toed shoe sole (x across, y along, toe toward +y), as a child's witch boot would leave."""
    L, W = POINTY_LEN, POINTY_W
    pts = []
    for k in range(n):
        t = 2 * math.pi * k / n
        y = -math.cos(t)  # -1 heel .. +1 toe
        half = W / 2 * (0.62 * math.sqrt(max(0.0, 1 - ((y + 0.6) / 0.42) ** 2)) if y < -0.18 else
                        (0.62 + 0.38 * math.sin(math.pi / 2 * min(1.0, (y + 0.18) / 0.4))) if y < 0.3 else
                        max(0.0, 1.0 - (y - 0.3) / 0.7) ** 1.15)
        x = half * math.copysign(1.0, math.sin(t))
        yy = L / 2 * y
        if y > 0.3:  # the long toe bends inward a touch, to a point
            x += (0.012 if left else -0.012) * ((y - 0.3) / 0.7) ** 2
        pts.append((x, yy))
    return pts


def boot_outline(n=32):
    """Pip's boot: a round wide toe, a waist, a round heel (her sole from Pip.fbx)."""
    L, W = BOOT_LEN, BOOT_W
    pts = []
    for k in range(n):
        t = 2 * math.pi * k / n
        y = -math.cos(t)
        half = W / 2 * (0.86 if y < -0.3 else 0.78 + 0.2 * (y + 0.3) / 0.8 if y < 0.5 else 1.0)
        half *= math.sqrt(max(0.0, 1 - max(0.0, abs(y) - 0.7) ** 2 / 0.09))
        pts.append((half * math.copysign(1.0, math.sin(t)), L / 2 * y))
    return pts


def _press(b, outline, at, yaw, soil, tread=None, depth=0.012):
    """One print in soft soil, sitting on a surface at z = 0: a raised crumbly rim, a dark wall at heel and toe, a
    smooth pale floor (pressed soil catches the moonlight) and, for a boot, tread bars across the floor."""
    M = T(at[0], at[1], 0.0) @ R("Z", yaw)
    cx = sum(p[0] for p in outline) / len(outline)
    cy = sum(p[1] for p in outline) / len(outline)
    rim_out = [(cx + (x - cx) * 1.0 + (x - cx) / max(1e-6, math.hypot(x - cx, y - cy)) * 0.016,
                cy + (y - cy) + (y - cy) / max(1e-6, math.hypot(x - cx, y - cy)) * 0.016) for x, y in outline]
    wall = [(cx + (x - cx) * 0.9, cy + (y - cy) * 0.94) for x, y in outline]
    bm = bmesh.new()
    o = [bm.verts.new((x, y, 0.0008)) for x, y in rim_out]
    e = [bm.verts.new((x, y, 0.0045)) for x, y in outline]
    w = [bm.verts.new((x, y, 0.0025)) for x, y in wall]
    m = len(outline)
    rim_faces, wall_faces = [], []
    for i in range(m):
        j = (i + 1) % m
        rim_faces.append(bm.faces.new((o[i], o[j], e[j], e[i])))
        wall_faces.append(bm.faces.new((e[i], e[j], w[j], w[i])))
    bm.normal_update()
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.z < 0])
    bm.faces.index_update()
    tints = {}
    for f in rim_faces:
        tints[f.index] = 1.0
    for i, f in enumerate(wall_faces):
        y = outline[i][1]
        tints[f.index] = 0.55 if abs(y) > 0.3 * max(abs(p[1]) for p in outline) else 0.8
    values = {k: v for k, v in tints.items()}
    table = {}
    for f in bm.faces:
        table[tuple(round(v, 5) for v in f.calc_center_median())] = values.get(f.index, 1.0)
    rim_rgb, wall_rgb = lin(SOIL_RIM)[:3], lin(SOIL_SHADOW)[:3]

    def tint(c):
        g = table.get(tuple(round(v, 5) for v in c), 1.0)
        base = rim_rgb if g >= 0.99 else wall_rgb
        k = 1.0 if g >= 0.99 else (0.8 if g < 0.6 else 1.6)
        return tuple(min(1.0, ch * k) for ch in base)
    b.add_bm(bm, soil, M, tint, smooth=False)
    flat = [(x, y) for x, y in wall]
    bm = bmesh.new()
    bm.faces.new([bm.verts.new((x, y, 0.0026)) for x, y in flat])
    bm.normal_update()
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.normal.z < 0])
    b.add_bm(bm, soil, M, lin(SOIL_PRESSED)[:3], smooth=False)
    if tread:
        L = max(p[1] for p in outline) - min(p[1] for p in outline)
        for k in range(tread):
            y = -L / 2 + L * (k + 0.75) / (tread + 0.5)
            half = max(abs(p[0]) for p in outline if abs(p[1] - y) < L / 8) * 0.72
            b.box(soil, (2 * half, 0.009, 0.0012), (0, y, 0.0033), bevel=0.0, tint=lin(el.shade(SOIL_PRESSED, 0.62))[:3], M=M)


def build_pointy_prints(craft):
    """Three prints (left, right, left) walking along +Y, the middle one at the origin."""
    b = Builder(711)
    b.part = None
    soil = craft.tinted((1.0, 1.0, 1.0), 0.95, 0.18, 30.0)
    for k, left in ((-1, True), (0, False), (1, True)):
        x = (-PRINT_GAIT if left else PRINT_GAIT)
        _press(b, pointy_outline(left), (x, k * PRINT_STEP), (6 if left else -6), soil)
    return b.finish(PRINTS)


def build_boot_print(craft):
    b = Builder(712)
    b.part = None
    soil = craft.tinted((1.0, 1.0, 1.0), 0.95, 0.18, 30.0)
    _press(b, boot_outline(), (0.0, 0.0), 0.0, soil, tread=6)
    return b.finish(BOOT)


# --- the export list -------------------------------------------------------------------------------------------------

def models(Model):
    """(Model specs for env_export) in atlas order."""
    return [
        Model(STAR, PROPS, build_star, 2.4, ground=False, glow=STAR_GLOW),
        Model(SCRAP, PROPS, build_scrap, 3.0),
        Model(TABLE_SCRAPS, PROPS, build_table_scraps, 2.4),
        Model(STRING, PROPS, build_string, 1.6, ground=False, pivots=string_pivots(), nest=string_nest()),
        Model(BADGE, PROPS, build_badge, 6.0, ground=False, pivots=badge_parts()),
        Model(STAR_PAPER, PROPS, build_star_paper, 3.0, ground=False),
        Model(DRAWING, PROPS, build_drawing, 5.0, ground=False, glow=DRAWING_GLOW),
        Model(WINDOW_CARD, PROPS, build_window_card, 0.5, ground=False, pivots=window_pivots()),
        Model(GATE, YARD, build_gate, 1.2, pivots=gate_pivots(), nest=gate_nest()),
        Model(HEDGE, YARD, build_hedge, 0.7),
        Model(BED, YARD, build_bed, 1.3),
        Model(PRINTS, YARD, build_pointy_prints, 3.0),
        Model(BOOT, YARD, build_boot_print, 3.0),
    ]
