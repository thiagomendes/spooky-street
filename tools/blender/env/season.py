"""The season's street art kit (docs/progression-plan.md P3; D38, D41, D44): the new physical objects of the Lantern
Week after case 01. Felt-and-paper night style, all original and made by code on the street's own builders; the case
01 lantern model is reused as it is (`case01._string_lantern`), nothing shipped is rebuilt.

Atlas `SeasonProps` (1024, `Resources/Models/Season/`, load with `ModelKit.FallbackAtlas = "SeasonProps"`):
PipMagnifier
    The magnifier in Pip's LEFT hand (her right carries the pail): a brass rim round a pale glass, a plum handle with
    two orange bands. Authored in Pip's model space in her rest (bind) pose, origin at her feet like `Pip.fbx`: under
    Pip's model root with an identity transform it sits in her hand on the bind pose, and from there it rides her
    `Hand_L` bone (`SOCKET`), attached as `PipCostume.AttachPiece` attaches the pail and hat.
MagnifierLens
    The close-shot version: the same rim and handle drawn 4x (inner radius `LENS_CLOSE_IN`), with no glass, a pale
    glint along the rim's upper left, and the handle's top below it. Placed in front of the close-shot camera, it frames
    the find. Origin: the ring's centre; it faces -Y (toward the camera).
StarParcel
    June's thank-you parcel on Pip's doormat: kraft paper over a box, a candy-yellow felt star sticker on the lid,
    an orange felt ribbon. Children: `ParcelLid` (on), `ParcelLidOff` (lying on the mat beside the box, for the opened state),
    `ParcelRibbon` (the ribbon round box and lid with its bow: hide it when opened), `ParcelMagnifier` (the magnifier
    on violet tissue inside: hide it once Pip has it). Origin: the ground under the box's middle; front -Y.
ParcelRailRibbon
    The parcel's ribbon tied to the porch rail afterwards (the street remembers): a loop of orange felt round the rail
    cap with a bow and two tails. Origin: the middle of the rail cap's top at the bow; the rail runs along Y.
LanternSegment
    One later night's piece of Pip's lantern string, hung by that night's friend along the heart's south hedge: two
    ink crook stakes ("fence hooks"), a cord between their tips and four of the case 01 string lanterns (three small,
    the third big). Children `StringLantern1..4` (pivot at the hang point) with their lit paper nested,
    `PaperLanternString1..4_Glow`; `SegmentNearStake`, the near end's stake, shown only on the first later segment
    (each other segment hangs from the stake its neighbour left). Origin: the ground midway between the stakes; the
    cord runs along X at `SEG_CORD_Z`; front (the street side) -Y; the near end is -X.
JuneWindowWave
    June waving from the owl house's round attic window, as a flat silhouette in `WindowLampCard`'s language (shown in
    its place, never with it): a dark sill strip across the bottom of the pane, June from the waist up behind it with
    her pointy hat, comet cape and a raised arm (`WaveArm`, pivot at her shoulder; the game rocks it about the
    face normal). Origin: the round window's centre on the wall plane (as `WindowLampCard`).
"""
import math

import bmesh
from mathutils import Matrix, Vector

import case01 as c1
import env_lib as el
import lanterns as ln
from env_lib import E, H, R, T, Builder, lc

PROPS = "SeasonProps"
MAGNIFIER, LENS, PARCEL, RAIL_RIBBON, SEGMENT, WINDOW_WAVE = (
    "PipMagnifier", "MagnifierLens", "StarParcel", "ParcelRailRibbon", "LanternSegment", "JuneWindowWave")

INK, BONE = E["ink"], E["bone"]
BRASS = E["brass"]  # warm brass, never silver (silver is June's cloth only)
BRASS_DARK = H(0x9C6E22)
GLASS = H(0xC9D6E8)  # a pale cool glass: reads as glass against the warm brass at play distance
PLUM = E["plum"]
ORANGE = E["orange"]
CANDY = E["candy"]
KRAFT = H(0xC08A55)
KRAFT_DARK = H(0x9A6A3E)
TISSUE = H(0x6A4C9A)  # violet tissue in the box
RIBBON = H(0xEE7F2D)  # orange felt

# --- the magnifier -----------------------------------------------------------------------------------------------

LENS_IN, LENS_OUT, LENS_DEPTH = 0.046, 0.058, 0.016  # held: about 12 cm across, a chunky toy magnifier
HANDLE_R, HANDLE_LEN = 0.0125, 0.105  # from the fist's back to the ferrule
CLOSE_SCALE = 4.0  # the close-shot version is drawn this much larger (it sits beyond the camera's near clip)
LENS_CLOSE_IN = LENS_IN * CLOSE_SCALE

# Pip's rest (bind) pose, Pip.fbx, measured on the imported rig (she faces -Y, her left is +X). The handle lies in
# her left fist (between the palm and the fingers' first joints) and runs along the hand's Z axis (toward her thumb,
# forward); the lens is ahead of the fist, in the plane of the hand's X and Z axes, so its face looks along the hand's
# Y axis (wrist to knuckles): where her fingers point, the glass looks.
SOCKET = "Hand_L"
HAND_X = Vector((0.959, -0.203, 0.198))
HAND_Y = Vector((0.203, 0.0, -0.979))
GRIP = Vector((0.2049, -0.0144, 0.4611)) + HAND_Y * 0.014 - HAND_X * 0.017  # in the fist, on the palm side


def hand_frame():
    """Rotation of the hand at rest (columns: the hand's X, Y, Z), orthonormal."""
    y = HAND_Y.normalized()
    x = (HAND_X - y * HAND_X.dot(y)).normalized()
    z = x.cross(y)
    m = Matrix((x, y, z)).transposed()
    return m.to_4x4()


def lens_centre_local():
    """The lens centre in the magnifier's own frame (origin at the grip, handle along -Z, glass in the XZ plane)."""
    return Vector((0.0, 0.0, -(HANDLE_LEN - 0.03 + LENS_OUT)))


def magnifier(b, craft, M, glass=True, glint=False):
    """The magnifier in its own frame: origin at the grip (the middle of the fist), the handle running from z +0.03
    (behind the fist) to the ferrule, the ring centred at `lens_centre_local()` in the XZ plane (its face looks along
    Y). Unit size is the held one; scale M for the close shot."""
    paint = craft.paint()
    brass = craft.tinted(BRASS, 0.45, 0.12, 18.0, sheen=0.1)
    c = lens_centre_local()
    top = 0.03 - HANDLE_LEN  # the handle's far end (toward the lens)
    with b.at(M):
        # the handle: a turned plum grip with two orange bands and a round knob at the back
        prof = [(0.0, 0.03 + 0.012), (0.009, 0.03 + 0.011), (HANDLE_R + 0.001, 0.03 + 0.004), (HANDLE_R, 0.03 - 0.004),
                (HANDLE_R * 0.92, -0.02), (HANDLE_R * 0.98, -0.045), (HANDLE_R * 0.86, top + 0.012), (HANDLE_R * 0.8, top)]
        b.lathe(paint, prof, 12, tint=lc(PLUM))
        for z in (0.012, -0.05):
            b.lathe(paint, [(HANDLE_R * 1.02, z - 0.005), (HANDLE_R * 1.08, z), (HANDLE_R * 1.02, z + 0.005)], 12, tint=lc(ORANGE))
        # the brass ferrule and the neck up to the rim
        b.lathe(brass, [(0.0, top + 0.002), (HANDLE_R * 0.95, top + 0.002), (HANDLE_R * 1.05, top - 0.004), (HANDLE_R * 0.75, top - 0.016),
                        (0.0065, c.z + LENS_OUT - 0.004)], 12, tint=1.0)
        # the rim: a ring in the XZ plane, centred on c, front at -Y
        b.ring(brass, LENS_IN, LENS_OUT, LENS_DEPTH, T(c.x, -LENS_DEPTH / 2, c.z), segs=32, tint=1.0, chamfer=0.004)
        b.ring(paint, LENS_OUT - 0.0035, LENS_OUT + 0.0012, LENS_DEPTH * 0.5, T(c.x, -LENS_DEPTH * 0.25, c.z), segs=32,
               tint=lc(BRASS_DARK), chamfer=0.0)
        if glass:  # a lens a little domed on both sides, pale, with a soft bright streak baked in its colour
            glass_mat = craft.tinted(GLASS, 0.15, 0.06, 6.0, sheen=0.3)
            for side in (-1, 1):
                dome = [(0.0, side * 0.0045), (LENS_IN * 0.5, side * 0.0036), (LENS_IN * 0.85, side * 0.0018), (LENS_IN + 0.001, 0.0)]
                b.lathe(glass_mat, dome, 24, T(c.x, 0.0, c.z) @ R("X", 90), tint=1.0)
            streak = [(-0.026, 0.018), (-0.018, 0.028), (0.004, 0.006), (-0.004, -0.004)]
            c1.flat_poly(b, paint, [(c.x + x, c.z + z) for x, z in streak], -0.0049, -1, lc(H(0xF6F2FF)))
        if glint:  # the close shot's rim catches the light along its upper left
            arc = el.arc(c.x, c.z, (LENS_IN + LENS_OUT) / 2, -68, -12, 10)  # upper left once the close version is turned over
            c1.ribbon(b, paint, arc, (LENS_OUT - LENS_IN) * 0.32, lc(H(0xFFF1C4)), y=-LENS_DEPTH / 2 - 0.0006)


def build_magnifier(craft):
    """The held magnifier, in Pip's model space at rest, riding `Hand_L`."""
    b = Builder(901)
    b.part = None
    magnifier(b, craft, T(*GRIP) @ hand_frame())
    return b.finish(MAGNIFIER)


def build_lens(craft):
    """The close-shot magnifier: origin at the ring's centre, face -Y, the handle below."""
    b = Builder(902)
    b.part = None
    c = lens_centre_local()
    # turn the magnifier frame so the glass faces -Y (it already does) and the handle hangs down (-Z): the frame's
    # handle runs +Z from the ring, so turn it over about Y
    M = Matrix.Scale(CLOSE_SCALE, 4) @ R("Y", 180) @ T(-c.x, 0.0, -c.z)
    magnifier(b, craft, M, glass=False, glint=True)
    return b.finish(LENS)


# --- June's parcel and its ribbon ---------------------------------------------------------------------------------

BOX_W, BOX_D, BOX_H = 0.36, 0.26, 0.14  # a shoebox-sized gift that reads on the doormat from the play camera
LID_H, LID_LIP = 0.035, 0.008
RIBBON_W, RIBBON_T = 0.03, 0.004


def _sticker(b, craft, M):
    """June's felt star sticker: candy yellow, a stitched orange edge (in its own frame: face -Y)."""
    felt = craft.felt(CANDY)
    paint = craft.paint()
    pts = c1.ccw(c1.star_pts(0.055, 0.48))
    with b.at(M):
        b.prism(felt, pts, 0.004, T(0, -0.004, 0), tint=1.0, bevel=0.0015)
        edge = c1.star_pts(0.047, 0.48)
        for i in range(len(edge)):
            p, q = edge[i], edge[(i + 1) % len(edge)]
            mid = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
            c1.flat_poly(b, paint, c1.disc_pts(mid[0], mid[1], 0.0026, 6), -0.0045, -1, lc(ORANGE))


def _bow(b, paint, M, size=1.0, tails=True):
    """A felt bow in its own frame: knot at the origin, loops along X, lying in the XZ plane, face -Y."""
    with b.at(M):
        for s in (-1, 1):
            loop = [(0.0, 0.006), (s * 0.03, 0.026), (s * 0.058, 0.022), (s * 0.064, 0.0), (s * 0.058, -0.02), (s * 0.03, -0.022), (0.0, -0.006)]
            loop = [(x * size, z * size) for x, z in loop]
            b.prism(paint, c1.ccw(loop), 0.012 * size, T(0, -0.006 * size, 0), tint=lc(RIBBON), bevel=0.002)
            inner = [(s * 0.016, 0.004), (s * 0.044, 0.012), (s * 0.05, 0.0), (s * 0.044, -0.01), (s * 0.016, -0.004)]
            c1.flat_poly(b, paint, [(x * size, z * size) for x, z in inner], -0.0062 * size, -1, lc(el.shade(RIBBON, 0.62)))
            if tails:
                tail = [(s * 0.004, -0.004), (s * 0.03, -0.05), (s * 0.022, -0.066), (s * 0.034, -0.07), (s * 0.016, -0.004)]
                b.prism(paint, c1.ccw([(x * size, z * size) for x, z in tail]), 0.004 * size, T(0, -0.002 * size, 0), tint=lc(el.shade(RIBBON, 0.9)))
        b.box(paint, (0.022 * size, 0.016 * size, 0.02 * size), (0, -0.002 * size, 0), bevel=0.004 * size, tint=lc(el.shade(RIBBON, 0.85)))


def build_parcel(craft):
    b = Builder(903)
    b.part = None
    kraft = craft.cardboard(KRAFT)
    paint = craft.paint()
    w, d, h = BOX_W, BOX_D, BOX_H
    # the box: kraft paper over card, a folded seam on the front
    b.box(kraft, (w, d, h), (0, 0, h / 2), bevel=0.006, tint=1.0)
    b.box(kraft, (w * 0.98, 0.002, h * 0.34), (0, -d / 2 - 0.0008, h * 0.2), bevel=0.0, tint=el.shade((1, 1, 1), 0.9))
    # inside (seen when the lid is off): violet tissue crumpled over the edges, a darker card floor
    b.box(paint, (w - 0.012, d - 0.012, 0.004), (0, 0, h - 0.03), bevel=0.0, tint=lc(KRAFT_DARK))
    for i, (x, y, a) in enumerate(((-0.1, -0.07, 12), (0.1, -0.075, -16), (-0.11, 0.075, -8), (0.105, 0.07, 20), (0.0, 0.08, 4))):
        b.paper(paint, [(-0.06, -0.03), (0.06, -0.035), (0.07, 0.03), (-0.05, 0.04)], T(x, y, h - 0.004) @ R("Z", a) @ R("X", 90 - 20 * (1 if y < 0 else -1)),
                tint=lc(el.shade(TISSUE, 0.9 + 0.05 * i)), fold=0.5, curl=0.8, cuts=2)
    b.box(paint, (w - 0.016, d - 0.016, 0.01), (0, 0, h - 0.022), bevel=0.003, tint=lc(TISSUE))
    # the magnifier lying in the tissue, handle toward the front right
    b.part = "ParcelMagnifier"
    c = lens_centre_local()
    magnifier(b, craft, T(0.04, -0.01, h - 0.006) @ R("Z", -62) @ R("X", -90) @ T(0, 0, -c.z * 0.45))
    # the lid on: a shallow kraft lid a lip wider than the box, the sticker on its top's front left
    b.part = "ParcelLid"
    lw, ld = w + 2 * LID_LIP, d + 2 * LID_LIP
    b.box(kraft, (lw, ld, LID_H), (0, 0, h + LID_H / 2 - 0.022), bevel=0.005, tint=el.shade((1, 1, 1), 1.04))
    _sticker(b, craft, T(-0.09, -0.035, h + LID_H - 0.022 + 0.0005) @ R("X", -90))
    # the lid off: lying on the mat beside the box, top up, a little turned
    b.part = "ParcelLidOff"
    off = T(w / 2 + lw / 2 + 0.035, 0.025, LID_H / 2) @ R("Z", 16)
    b.box(kraft, (lw, ld, LID_H), (0, 0, 0), bevel=0.005, tint=el.shade((1, 1, 1), 1.04), M=off)
    _sticker(b, craft, off @ T(-0.09, -0.035, LID_H / 2 + 0.0005) @ R("X", -90))
    # the ribbon: round the box and the lid both ways, a bow on top
    b.part = "ParcelRibbon"
    top = h + LID_H - 0.022
    for along in ("x", "y"):
        if along == "x":  # the band running round the box along X (over the top, down the ends and under)
            b.box(paint, (lw + 2 * RIBBON_T, RIBBON_W, RIBBON_T), (0, 0.018, top + RIBBON_T / 2), bevel=0.0, tint=lc(RIBBON))
            for s in (-1, 1):
                b.box(paint, (RIBBON_T, RIBBON_W, top + 0.002), (s * (lw / 2 + RIBBON_T / 2), 0.018, top / 2), bevel=0.0, tint=lc(RIBBON))
        else:
            b.box(paint, (RIBBON_W, ld + 2 * RIBBON_T, RIBBON_T), (0.05, 0, top + RIBBON_T / 2 + 0.0004), bevel=0.0, tint=lc(RIBBON))
            for s in (-1, 1):
                b.box(paint, (RIBBON_W, RIBBON_T, top + 0.002), (0.05, s * (ld / 2 + RIBBON_T / 2), top / 2), bevel=0.0, tint=lc(RIBBON))
    _bow(b, paint, T(0.05, 0.018, top + RIBBON_T + 0.024) @ R("X", -18), 1.0)
    b.part = None
    return b.finish(PARCEL)


# The porch rail's top (pip_house.py): a cap 0.12 m wide and 0.04 m thick on a 0.06 m rail board under it.
RAIL_CAP_W, RAIL_CAP_T, RAIL_BOARD_W, RAIL_DEPTH = 0.12, 0.04, 0.07, 0.10


def build_rail_ribbon(craft):
    """Origin: the rail cap's top middle; the rail runs along Y; the bow faces the street side (-X... the game turns
    it): the bow sits on the cap's outer face (+X), tails hanging."""
    b = Builder(904)
    b.part = None
    paint = craft.paint()
    hw = RAIL_CAP_W / 2 + 0.004
    # the loop round the cap and the board under it: a ribbon band (width along Y) following the profile
    prof = [(-hw, 0.004), (hw, 0.004), (hw, -RAIL_CAP_T - 0.004), (RAIL_BOARD_W / 2 + 0.004, -RAIL_CAP_T - 0.004),
            (RAIL_BOARD_W / 2 + 0.004, -RAIL_DEPTH - 0.004), (-RAIL_BOARD_W / 2 - 0.004, -RAIL_DEPTH - 0.004),
            (-RAIL_BOARD_W / 2 - 0.004, -RAIL_CAP_T - 0.004), (-hw, -RAIL_CAP_T - 0.004)]
    bm = bmesh.new()
    n = len(prof)
    front = [bm.verts.new((x, -RIBBON_W * 0.6, z)) for x, z in prof]
    back = [bm.verts.new((x, RIBBON_W * 0.6, z)) for x, z in prof]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[i], front[j], back[j], back[i]))
    bm.normal_update()
    for f in bm.faces:  # outward
        if f.normal.dot(f.calc_center_median() - Vector((0, 0, -RAIL_CAP_T))) < 0:
            f.normal_flip()
    b.add_bm(bm, paint, None, lc(RIBBON), smooth=False)
    # the bow on the outer face of the cap, its tails hanging down the rail board
    _bow(b, paint, T(hw + 0.006, 0.0, -RAIL_CAP_T / 2) @ R("Z", 90), 1.25)
    return b.finish(RAIL_RIBBON)


# --- the lantern string's later segments ------------------------------------------------------------------------

SEG_SPAN = 1.6  # stake to stake
SEG_CORD_Z = 1.55  # the cord's height at the stakes' crooks: the lanterns hang over the hedge's top (1.05 m)
SEG_SAG = 0.05
SEG_T = (0.17, 0.39, 0.61, 0.83)  # where along the cord (from the near end) each lantern hangs
SEG_BIG = 3  # 1-based: the big one
SEG_COUNT = 4
CROOK_REACH = 0.12  # the crook's tip stands this far in front of its shaft (toward -Y)
NEAR_STAKE = "SegmentNearStake"


def segment_hangs():
    """Hang points (x, z) of the four lanterns, near end (-X) first."""
    out = []
    for t in SEG_T:
        x = -SEG_SPAN / 2 + SEG_SPAN * t
        out.append((x, SEG_CORD_Z - SEG_SAG * 4 * t * (1 - t)))
    return out


def _stake(b, craft, x):
    """An ink iron crook stake: shaft from the ground, curling forward to a tip where the cord ties (with a bow)."""
    paint = craft.paint()
    r = 0.011
    shaft_top = SEG_CORD_Z + 0.1
    b.rod(paint, (x, CROOK_REACH, -0.05), (x, CROOK_REACH, shaft_top), r, 6, lc(INK))
    curl = [(x, CROOK_REACH - CROOK_REACH * (a / 180.0), shaft_top + 0.06 * math.sin(math.radians(a))) for a in range(0, 181, 20)]
    for p, q in zip(curl, curl[1:]):
        b.rod(paint, p, q, r * 0.9, 6, lc(INK))
    b.rod(paint, curl[-1], (x, 0.0, SEG_CORD_Z), r * 0.9, 6, lc(INK))  # the tip drops to the cord's knot
    b.lathe(paint, [(0.0, SEG_CORD_Z - 0.012), (r * 1.6, SEG_CORD_Z - 0.008), (r * 1.6, SEG_CORD_Z + 0.004), (0.0, SEG_CORD_Z + 0.008)], 8,
            T(x, 0.0, 0.0), tint=lc(INK))
    b.lathe(paint, [(0.0, -0.05), (r * 2.4, -0.02), (r * 2.2, 0.03), (r * 1.2, 0.05)], 8, T(x, CROOK_REACH, 0.0), tint=lc(INK))  # a foot collar
    for s in (-1, 1):  # an orange bow at the knot (as at the porch string's hooks)
        b.prism(paint, [(0.0, 0.0), (s * 0.035, 0.018), (s * 0.03, -0.016)], 0.004, T(x, -0.008, SEG_CORD_Z - 0.006), tint=lc(ORANGE))


def segment_pivots():
    return {c1.string_lantern(i + 1): T(x, 0.0, z) for i, (x, z) in enumerate(segment_hangs())}


def segment_nest():
    return {c1.string_glow(i + 1) + "_Glow": c1.string_lantern(i + 1) for i in range(SEG_COUNT)}


def build_segment(craft):
    b = Builder(905)
    b.part = None
    paint = craft.paint()
    a, z = (-SEG_SPAN / 2, 0.0, SEG_CORD_Z), (SEG_SPAN / 2, 0.0, SEG_CORD_Z)
    cord = el.catenary(a, z, SEG_SAG, 20)
    for p, q in zip(cord, cord[1:]):
        b.rod(paint, p, q, 0.0042, 5, lc(H(0xE9DCC4)))
    _stake(b, craft, SEG_SPAN / 2)  # the far stake: every segment brings it
    b.part = NEAR_STAKE
    _stake(b, craft, -SEG_SPAN / 2)
    b.part = None
    for i, (x, zz) in enumerate(segment_hangs()):
        c1._string_lantern(b, craft, i + 1, (x, 0.0, zz), i + 1 == SEG_BIG)
    return b.finish(SEGMENT)


# --- June waving at the round window ------------------------------------------------------------------------------

WAVE_ARM = "WaveArm"
WAVE_Y = -0.0838  # June's layer: in front of the pane's painted layers, behind the sill strip
WAVE_SILL_Y = -0.0865
WAVE_X = 0.27  # right of the pane's upright bar, clear of the owl lantern painted on its left half
SHOULDER = (WAVE_X + 0.1, -0.15)  # her left shoulder (the viewer's right), the arm's pivot (x, z): the waving arm
# stays inside the pane's right half, never across the bar


def wave_pivots():
    return {WAVE_ARM: T(SHOULDER[0], WAVE_Y - 0.0003, SHOULDER[1])}


def build_window_wave(craft):
    b = Builder(906)
    b.part = None
    sill = craft.tinted(H(0x261C36), 0.9, 0.12, 12.0)
    ink = craft.tinted(INK, 0.85, 0.08, 12.0)
    r = c1.WINDOW_R - 0.004
    top = c1.WINDOW_SILL_TOP
    ang = math.degrees(math.asin(-top / r))
    seg = [(x, z) for x, z in el.arc(0.0, 0.0, r, 180 + ang, 360 - ang, 24)]
    c1.flat_poly(b, sill, seg, WAVE_SILL_Y, -1, 1.0)
    # June from the waist up: the cape's round shoulders widening to the sill, her head, the hat (as WindowHat)
    hx = WAVE_X
    body = [(hx - 0.2, top - 0.02), (hx + 0.2, top - 0.02), (hx + 0.17, -0.12), (hx + 0.12, -0.155), (hx + 0.05, -0.17),
            (hx + 0.035, -0.13), (hx - 0.035, -0.13), (hx - 0.05, -0.17), (hx - 0.12, -0.155), (hx - 0.17, -0.12)]
    c1.flat_poly(b, ink, c1._clip_disc(body, r), WAVE_Y, -1, 1.0)
    hz = -0.155  # the bottom of her head (the brim's line is hz + 0.075 as in WindowHat)
    head = [(hx + 0.072 * math.cos(math.radians(a)), hz + 0.02 + 0.075 * math.sin(math.radians(a))) for a in range(-90, 271, 20)]
    c1.flat_poly(b, ink, head, WAVE_Y - 0.0001, -1, 1.0)
    hat = [(hx - 0.13, hz + 0.075), (hx + 0.13, hz + 0.075), (hx + 0.12, hz + 0.095), (hx + 0.06, hz + 0.1), (hx + 0.045, hz + 0.2),
           (hx + 0.03, hz + 0.28), (hx + 0.06, hz + c1.HAT_H - 0.01), (hx + 0.085, hz + c1.HAT_H - 0.035), (hx + 0.05, hz + c1.HAT_H + 0.005),
           (hx + 0.012, hz + 0.29), (hx - 0.03, hz + 0.18), (hx - 0.06, hz + 0.1), (hx - 0.12, hz + 0.095)]
    c1.flat_poly(b, ink, c1._clip_disc(hat, r), WAVE_Y - 0.0002, -1, 1.0)
    # her raised arm (the viewer's right): upper arm out, forearm up, an open mitten hand; hinged at the shoulder
    b.part = WAVE_ARM
    sx, sz = SHOULDER

    def side(pts):  # offsets drawn outward to -x, mirrored outward to +x
        return [(sx - dx, sz + dz) for dx, dz in pts][::-1]
    arm = side([(-0.03, -0.01), (0.02, 0.03), (0.1, 0.07), (0.115, 0.2), (0.075, 0.205), (0.07, 0.1), (0.02, -0.035)])
    arm = [(2 * sx - x, z) for x, z in arm]
    c1.flat_poly(b, ink, arm, WAVE_Y - 0.0003, -1, 1.0)
    hand = [(sx + 0.095 + 0.034 * math.cos(math.radians(a)), sz + 0.235 + 0.042 * math.sin(math.radians(a))) for a in range(-90, 271, 24)]
    c1.flat_poly(b, ink, hand, WAVE_Y - 0.0004, -1, 1.0)
    thumb = [(sx + 0.07, sz + 0.215), (sx + 0.078, sz + 0.235), (sx + 0.052, sz + 0.256), (sx + 0.045, sz + 0.245)]
    c1.flat_poly(b, ink, thumb, WAVE_Y - 0.0004, -1, 1.0)
    b.part = None
    return b.finish(WINDOW_WAVE)


# --- the export list -------------------------------------------------------------------------------------------------

def models(Model):
    """(Model specs for env_export) in atlas order."""
    return [
        Model(MAGNIFIER, PROPS, build_magnifier, 6.0, ground=False),
        Model(LENS, PROPS, build_lens, 1.6, ground=False),
        Model(PARCEL, PROPS, build_parcel, 3.0, pivots={"ParcelMagnifier": T(), "ParcelLid": T(), "ParcelLidOff": T(), "ParcelRibbon": T()}),
        Model(RAIL_RIBBON, PROPS, build_rail_ribbon, 5.0, ground=False),
        Model(SEGMENT, PROPS, build_segment, 1.4, pivots=segment_pivots(), nest=segment_nest()),
        Model(WINDOW_WAVE, PROPS, build_window_wave, 0.5, ground=False, pivots=wave_pivots()),
    ]
