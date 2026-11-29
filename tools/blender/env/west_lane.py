"""The west lane's three trick-or-treat porch houses (docs/living-street.md §2.2, §2.3, §4.1, §5.1, §7 "Houses",
§3.4 rule 6, §8; phase 2 "Scale A"; docs/living-street-west-lane.md), built from the same porch kit and the same
two-level helpers as the east lane's houses (`lane_houses.py`), so the two lanes read as one street:

  LaneHouseHallorans  the Hallorans' party house (north side, the PARTY plot of the plan sketch): a broad two-storey
                      foursquare in buttercream clapboard under a low hipped roof with wide bracketed eaves and a
                      hipped dormer, a full-width porch on tapered columns over stone piers. The party shows from
                      the street (§5.1: "from outside, their windows show a lit interior card"): every ground-floor
                      window lit, the big one with a paper garland, cake and lamp, paper bunting swagged along the
                      porch beam and a paper chain over the door. Its interior is a later build (Scale B).
  LaneHouseSaltbox    the narrow sage saltbox (south side, east of the side alley's mouth): two storeys at the front,
                      one at the back under one long roof, a big brick chimney at the ridge, a gabled hood over the
                      door, a window box of felt flowers.
  LaneHouseCedar      the cedar-brown Dutch colonial on the bend's south corner (west of the alley's mouth): a
                      side-gambrel roof with a long shed dormer, fish-scale shingles in its gambrel ends, a door
                      portico with a curved hood on two slim columns.

Door leaves (hinged by the game): LaneDoorHallorans (haunted purple, four candy panels, a string of tiny paper
flags), LaneDoorSaltbox (candy board-and-batten with a little lit-dark window and a paper cat), LaneDoorCedar (deep
green, six panels, a felt wreath of acorns and paper leaves). Porch lamps (glass `Lamp_Glow`): LanePorchLampHallorans
(an eight-sided candy-capped lantern), LanePorchLampSaltbox (a round brass one), LanePorchLampCedar (square, plum cap).

The contract is the east lane's (`Assets/SpookyStreet/Core/World/LaneHouseArt.cs`): each house centred on its
placement, front toward -Y (Unity -Z), the door centre at `DOORS[house][0]` across, the front wall's face at
`DOORS[house][1]`, the sill at 0.4 m, every piece inside `FOOTPRINT[house]` and behind the visitor's stand; the leaf
and lamp origins and the bell's push button exactly as there.

Rules held (§3.4 rule 6, §6 rule 1): no cloth silver, no lavender (foil or paint), no hero costume theme, no moon,
star, owl, fox, moth or bell motif, no bats, no lit attic, gable or dormer window, no round window; porch pumpkins
only; bunting and paper chains are paper (never foil streamers); the party is garlands, cake and warm light, never a
silhouette at a window.

Conventions: metres, Z up, front toward -Y, origin at the ground under the house's placement point.
"""
import math

from mathutils import Vector

import env_lib as el
import lane_houses as lh
import owl_house as oh
import porch_kit as pk
import props as pr
import street as st
from env_lib import E, H, R, S, T, lc, shade
from lane_houses import (SILL, OPEN_W, OPEN_H, DOOR_W, DOOR_H, block, chimney, corner, door_frame, jack, landing, lod, paints,
                         plinth, shingle_panel, steps, trapezoid_keep, wall, window, cutout, bunting, paper_chain, flower_box,
                         picket_rail, gable)

HOUSES = ("Hallorans", "Saltbox", "Cedar")
MODEL = {h: "LaneHouse" + h for h in HOUSES}
LEAF = {h: "LaneDoor" + h for h in HOUSES}
LAMP = {h: "LanePorchLamp" + h for h in HOUSES}

# (door centre x, front wall face y) in each house's own frame (LaneHouseArt.Door)
DOORS = {"Hallorans": (-1.2, -1.9), "Saltbox": (0.9, -3.0), "Cedar": (0.0, -3.0)}
# the footprint each house stays inside (LaneHouseArt.Footprint)
FOOTPRINT = {"Hallorans": (9.6, 8.6), "Saltbox": (6.6, 7.7), "Cedar": (8.4, 7.7)}
# where the visitor stands to ring, local y (LaneHouseArt.Stand)
STAND = {"Hallorans": -5.3, "Saltbox": -4.6, "Cedar": -4.6}
# the lit ground-floor window beside each door (DoorStoops.HallWindow): centre x, sill over the ground, w, h
HALL_WINDOW = {"Hallorans": (-2.75, SILL + 0.7, 0.85, 1.35), "Saltbox": (-1.35, SILL + 0.7, 0.9, 1.3),
               "Cedar": (-2.2, SILL + 0.7, 1.0, 1.3)}


def hall_window(b, craft, P, house, cutouts=()):
    """The lit window beside the door, a plain `window` room card (nine layers: the door's shadow stands in front of
    them, DoorStoops.SilhouetteDepth)."""
    x, z, w, h = HALL_WINDOW[house]
    return dict(x=x, z=z - SILL, w=w, h=h, lit=True, room="window", cutouts=cutouts)


# --- the party card: a lit room with a garland, a lamp and a cake on a table (at most nine layers) ------------------

PARTY = {"wall": H(0xE6A45C), "low": H(0xC97E46), "dark": H(0x7A3E2E), "halo": H(0xFFD98A), "lamp": H(0xFFF1C0),
         "flag_a": H(0xEE7F2D), "flag_b": H(0x7A3E6E), "flag_c": H(0x5E9A3C), "cake": H(0xF4E6C8)}


def party_card(b, craft, w, h, M):
    """A warm painted card of the party room, seen from -Y through the big window: paper flags swagged across the top,
    a round paper lamp, a table with a tall cake. Flat, self-lit, 1.2 mm per layer (owl_house._card)."""
    cut = oh._card(b, craft, "RoomCard")
    hw = w / 2

    def rect(x0, x1, z0, z1):
        return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    cut(rect(-hw, hw, 0, h), PARTY["wall"], M)
    cut(rect(-hw, hw, 0, h * 0.28), PARTY["low"], M)
    cut(oh._round(-0.22 * w, h * 0.66, 0.2 * w, 0.17 * h), PARTY["halo"], M)
    cut(oh._round(-0.22 * w, h * 0.66, 0.075 * w, 0.065 * h), PARTY["lamp"], M)
    # the table and the cake (one dark shape), its icing (bone)
    table = [(-0.05 * w, 0.0), (-0.03 * w, h * 0.33), (0.42 * w, h * 0.33), (0.44 * w, 0.0), (0.4 * w, 0.0), (0.38 * w, h * 0.29),
             (0.0, h * 0.29), (-0.01 * w, 0.0)]
    cut(table, PARTY["dark"], M)
    cut(rect(0.1 * w, 0.3 * w, h * 0.33, h * 0.47), PARTY["dark"], M)
    cut([(0.1 * w, h * 0.45), (0.3 * w, h * 0.45), (0.3 * w, h * 0.48), (0.25 * w, h * 0.44), (0.2 * w, h * 0.48), (0.15 * w, h * 0.44),
         (0.1 * w, h * 0.48)], PARTY["cake"], M)
    # the flags: three colours, one layer each, on a sagging string
    n = 9
    for k, key in enumerate(("flag_a", "flag_b", "flag_c")):
        tri = []
        for i in range(k, n, 3):
            t0, t1 = i / n, (i + 0.8) / n
            x0, x1 = -hw + w * t0, -hw + w * t1
            sag = lambda t: h * (0.94 - 0.1 * math.sin(math.pi * t))  # noqa: E731
            tri = [(x0, sag(t0)), (x1, sag(t1)), ((x0 + x1) / 2, sag((t0 + t1) / 2) - 0.11 * h)]
            cut(tri, PARTY[key], M)


_ROOM_CARD = oh.room_card


def _room_card(b, craft, w, h, M, kind="window", flip=1):
    """`owl_house.room_card` with one more kind, the Hallorans' party room (`lane_houses.window` draws lit windows'
    cards through it, so the party window is lit like any other: its far mesh leaves the pane out and shows the card)."""
    if kind == "party":
        party_card(b, craft, w, h, M)
        return
    _ROOM_CARD(b, craft, w, h, M, kind, flip)


oh.room_card = _room_card


# --- shared kit bits ---------------------------------------------------------------------------------------------

def hip_roof(b, P, cx, cy, hx, hy, eave_z, pitch, over, keep_front=None):
    """A hipped roof over a block of half-sizes hx >= hy: four shingle panels from the eave line (`over` out from the
    walls) up to a ridge along x, hip rolls and the ridge roll. Returns the ridge height."""
    run = hy + over
    L = run / math.cos(math.radians(pitch))
    rise = run * math.tan(math.radians(pitch))
    ridge_half = hx - hy
    for rz, half, dist, keep in ((0, hx + over, hy + over, keep_front), (180, hx + over, hy + over, None),
                                 (-90, hy + over, hx + over, None), (90, hy + over, hx + over, None)):
        top = max(0.0, half - run)
        M = T(cx, cy, eave_z) @ R("Z", rz) @ T(0, -dist, 0)
        shingle_panel(b, P, 2 * half, L, pitch, M, keep=trapezoid_keep(half, top, L, keep),
                      deck_outline=[(-half, 0.0), (half, 0.0), (top, L), (-top, L)], fascia=True)
    ridge = eave_z + rise
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        a = Vector((cx + sx * (hx + over), cy + sy * (hy + over), eave_z))
        c = Vector((cx + sx * ridge_half, cy, ridge))
        b.rod(P["trim_x"], a, c, 0.06, 6, 1.0)
    if ridge_half > 0.05:
        b.cyl(P["trim_y"], 0.08, 2 * ridge_half + 0.1, T(cx, cy, ridge + 0.03) @ R("Y", 90), segments=6 if lod() else 8)
    return ridge


def knee_brace(b, P, x, y, z, rz, size=0.5):
    """A craftsman knee brace under a wide eave: a timber triangle on the wall."""
    with b.at(T(x, y, z) @ R("Z", rz)):
        b.box(P["trim_z"], (0.08, 0.08, size), (0, -0.04, -size / 2), bevel=0 if lod() else 0.01)
        b.box(P["trim_x"], (0.08, size, 0.08), (0, -size / 2, -0.04), bevel=0 if lod() else 0.01, rot=None)
        if not lod():
            b.rod(P["trim_x"], (0, -0.04, -size * 0.85), (0, -size * 0.85, -0.04), 0.03, 4, 1.0)


def tapered_column(b, P, x, y, z, height, pier=0.55):
    """A craftsman porch column: a stone pier, then a tapered timber shaft with a cap."""
    b.box(P["fieldstone"], (0.42, 0.42, pier), (x, y, z + pier / 2), bevel=0 if lod() else 0.03, tint=0.95)
    b.box(P["trim_x"], (0.46, 0.46, 0.06), (x, y, z + pier + 0.03), bevel=0 if lod() else 0.012)
    shaft = height - pier - 0.06 - 0.12
    if lod():
        b.box(P["trim_z"], (0.24, 0.24, shaft), (x, y, z + pier + 0.06 + shaft / 2), bevel=0)
    else:
        with b.at(T(x, y, z + pier + 0.06)):
            b.lathe(P["trim_z"], [(0.0, 0.0), (0.16, 0.0), (0.11, shaft), (0.0, shaft)], 4, R("Z", 45))
    b.box(P["trim_x"], (0.32, 0.32, 0.12), (x, y, z + height - 0.06), bevel=0 if lod() else 0.012)


def clap_outline(b, P, outline, M, depth=0.1):
    """A wall board cut to `outline` (x, z), with clapboards stepped to fit (gable and gambrel ends)."""
    with b.at(M):
        if lod():
            st.far_gable(b, P, outline, depth)
            return
        b.prism(P["back"], outline, depth, T(0, 0.02, 0), tint=0.85)
        top = max(z for _x, z in outline)
        n = max(1, round(top / 0.2))
        h = top / n

        def reach(z, sign):
            best = None
            for i, (x0, z0) in enumerate(outline):
                x1, z1 = outline[(i + 1) % len(outline)]
                if (z0 - z) * (z1 - z) <= 0 and abs(z1 - z0) > 1e-6:
                    x = x0 + (x1 - x0) * (z - z0) / (z1 - z0)
                    if best is None or x * sign > best * sign:
                        best = x
            return best
        for i in range(n):
            z = (i + 0.5) * h
            x0, x1 = reach(z, -1), reach(z, 1)
            if x0 is None or x1 is None or x1 - x0 < 0.2:
                continue
            b.box(P["clap"], (x1 - x0 - 0.02, 0.035, h * 1.07), ((x0 + x1) / 2, 0.005, z), drop=("+y", "+z"), rot=R("X", -6),
                  tint=b.vary(0.8, 1.12))


def scale_outline(b, P, outline, M, mat):
    """A gable end in fish-scale shingles: rows of round-butted tabs stepped to fit `outline` (x, z)."""
    with b.at(M):
        b.prism(P["back"], outline, 0.1, T(0, 0.02, 0), tint=0.85)
        if lod():
            b.prism(mat, outline, 0.03, T(0, -0.01, 0), tint=0.9)
            return
        top = max(z for _x, z in outline)
        row = 0.24
        n = int(top / row)

        def reach(z, sign):
            best = None
            for i, (x0, z0) in enumerate(outline):
                x1, z1 = outline[(i + 1) % len(outline)]
                if (z0 - z) * (z1 - z) <= 0 and abs(z1 - z0) > 1e-6:
                    x = x0 + (x1 - x0) * (z - z0) / (z1 - z0)
                    if best is None or x * sign > best * sign:
                        best = x
            return best
        for i in range(n):
            z = i * row
            x0, x1 = reach(z + row, -1), reach(z + row, 1)
            if x0 is None or x1 is None or x1 - x0 < 0.18:
                continue
            k = max(1, round((x1 - x0) / 0.27))
            tw = (x1 - x0) / k
            for j in range(k):
                x = x0 + (j + 0.5) * tw + (tw * 0.5 if i % 2 else 0.0)
                if x + tw * 0.45 > x1 + 0.01:
                    continue
                tab = [(-tw * 0.48, row * 1.3), (-tw * 0.48, row * 0.45)] + el.arc(0.0, row * 0.45, tw * 0.48, 180, 360, 3)[1:-1] + \
                      [(tw * 0.48, row * 0.45), (tw * 0.48, row * 1.3)]
                b.prism(mat, tab, 0.025, T(x, -0.012 - 0.002 * (i % 2), z), tint=b.vary(0.85, 1.1))


# --- the Hallorans: the party house -------------------------------------------------------------------------------

HALLORAN_BODY = H(0xD7B862)
HALLORAN_ROOF = H(0x3E2C5E)
HALLORAN_DOOR = H(0x5B3A7A)


def build_hallorans(craft):
    b = lh.Builder(74 + 10 * lod())
    P = paints(craft, HALLORAN_BODY, HALLORAN_ROOF, HALLORAN_DOOR, accent=H(0x6E2F5E), trim=E["bone_dim"],
               roof_tints=[(1, 1, 1)] * 5 + [(1.2, 0.95, 1.05), (0.85, 0.85, 1.15), (0.9, 0.82, 0.9)])
    P["brick"] = craft.tinted(shade(E["plum"], 0.85), 0.9, 0.3, 9.0)
    dx, wy = DOORS["Hallorans"]
    x0, x1, y0, y1 = -3.9, 3.9, wy, 3.7
    s1, s2 = 2.9, 2.4
    eave = SILL + s1 + s2
    cx = (x0 + x1) / 2
    party_w, party_h = 1.9, 1.45
    front = [hall_window(b, craft, P, "Hallorans"),
             dict(x=1.75, z=0.65, w=party_w, h=party_h, shutters=False, lit=True, room="party"),
             dict(x=-2.0, z=s1 + 0.5, w=0.9, h=1.25, shutters=True),
             dict(x=1.75, z=s1 + 0.5, w=0.9, h=1.25, shutters=True, lit=True, room="window",
                  cutouts=((cutout("cat", 0.48), E["ink"]),))]
    side = [dict(x=-1.0, z=0.7, w=0.85, h=1.3, lit=True), dict(x=1.2, z=s1 + 0.5, w=0.8, h=1.2, shutters=False)]
    side_r = [dict(x=1.0, z=0.7, w=0.85, h=1.3), dict(x=-1.2, z=s1 + 0.5, w=0.8, h=1.2, shutters=False)]
    block(b, craft, P, x0, x1, y0, y1, s1 + s2, front=front, left=side, right=side_r, door=dx)
    b.box(P["trim_x"], (x1 - x0 + 0.12, 0.08, 0.16), (cx, y0 - 0.04, SILL + s1), bevel=0 if lod() else 0.014)  # belt course
    # wide boxed eaves on knee braces, a low hipped roof and a hipped dormer (dark glass: never a lit attic window)
    over, pitch = 0.5, 24.0
    hx, hy = (x1 - x0) / 2, (y1 - y0) / 2
    cy = (y0 + y1) / 2
    b.box(P["trim_x"], (x1 - x0 + 2 * over, y1 - y0 + 2 * over, 0.14), (cx, cy, eave + 0.04), bevel=0 if lod() else 0.02, tint=0.9)
    dorm_w = 1.9

    def keep_front(cx_, y0_, y1_, hw):
        return not (abs(cx_) < dorm_w / 2 + hw * 0.5 + 0.05 and y1_ > 0.75 and y0_ < 2.9)
    ridge = hip_roof(b, P, cx, cy, hx, hy, eave + 0.1, pitch, over, keep_front)
    for x in (x0 + 0.05, x1 - 0.05, -1.3, 1.3):
        knee_brace(b, P, x, y0 - 0.0, eave - 0.02, 0, 0.42)
    with b.at(T(0.0, y0 - over + 0.85, eave + 0.32)):
        dh = 0.95
        wall(b, P, dorm_w, dh, ((-0.72, -0.12, 0.18, 0.78), (0.12, 0.72, 0.18, 0.78)), base=False, frieze=False)
        for wx in (-0.42, 0.42):
            window(b, craft, P, wx, 0.18, 0.6, 0.6, lit=False, shutters=False)
        for sx in (-1, 1):
            b.box(P["clap"], (0.1, 1.8, dh), (sx * (dorm_w / 2 - 0.05), 0.9, dh / 2), bevel=0, tint=0.85)
        hip_roof(b, P, 0.0, 0.85, dorm_w / 2, 0.8, dh + 0.04, pitch + 4, 0.22)
    chimney(b, P, x1 - 0.8, y1 - 1.2, ridge - 0.6, ridge + 1.0, size=0.62, lean=1.0)
    # the porch: stone-piered tapered columns, a low hipped porch roof, rails either side of the steps
    porch_d = 1.95
    py = y0 - porch_d
    px0, px1 = -4.5, 4.5
    n = round((px1 - px0) / 0.2)
    w = (px1 - px0) / n
    for i in range(n):
        x = px0 + (i + 0.5) * w
        b.box(P["deck"], (w - 0.008, porch_d, 0.05), (x, y0 - porch_d / 2, SILL - 0.025), bevel=0 if lod() else 0.008, drop=("-z",),
              tint=b.vary(0.88, 1.1))
    b.box(P["trim_x"], (px1 - px0 + 0.04, 0.06, 0.14), (0, py + 0.02, SILL - 0.1), bevel=0 if lod() else 0.012)
    b.box(P["fieldstone"], (px1 - px0, porch_d, SILL - 0.1), (0, y0 - porch_d / 2, (SILL - 0.1) / 2), bevel=0, tint=0.75, drop=("-z", "+y"))
    col_h = 2.2
    cols = (-4.3, -2.6, 0.2, 4.3)
    for x in cols:
        tapered_column(b, P, x, py + 0.22, SILL, col_h)
    beam_z = SILL + col_h
    b.box(P["trim_x"], (px1 - px0 + 0.2, 0.22, 0.24), (0, py + 0.22, beam_z + 0.1), bevel=0 if lod() else 0.016)
    pp = 18.0
    p_over = 0.3
    plen = (porch_d + p_over) / math.cos(math.radians(pp))
    shingle_panel(b, P, px1 - px0 + 2 * p_over, plen, pp, T(0, py - p_over + 0.22, beam_z + 0.22))
    for sx in (-1, 1):  # the porch roof's ends, boarded
        rise = (porch_d + p_over) * math.tan(math.radians(pp))
        b.prism(P["wall_v"], [(0.0, 0.0), (porch_d + p_over, 0.0), (porch_d + p_over, rise)], 0.08,
                T(sx * (px1 + p_over) - (0.08 if sx > 0 else 0.0), py - p_over + 0.22, beam_z + 0.22) @ R("Z", 90), tint=0.85)
    for a, c in ((-4.3, -2.6), (0.2, 4.3)):
        with b.at(T((a + c) / 2, py + 0.22, SILL)):
            if lod():
                b.box(P["trim_z"], (c - a - 0.3, 0.04, 0.6), (0, 0, 0.45), bevel=0, tint=0.85)
                b.box(P["trim_x"], (c - a - 0.3, 0.1, 0.06), (0, 0, 0.8), bevel=0)
            else:
                pk.rail(b, P, c - a - 0.42)
    steps(b, P, dx, py, 1.9)
    door_frame(b, craft, P, dx, wy)
    # the party from the street: bunting swagged along the porch beam, a paper chain over the door
    bunting(b, craft, (-4.25, py + 0.08, beam_z - 0.02), (-2.65, py + 0.08, beam_z - 0.02), 0.32, 5, start=1)
    bunting(b, craft, (0.25, py + 0.08, beam_z - 0.02), (2.25, py + 0.08, beam_z - 0.02), 0.3, 6, start=3)
    bunting(b, craft, (2.35, py + 0.08, beam_z - 0.02), (4.25, py + 0.08, beam_z - 0.02), 0.3, 6)
    bunting(b, craft, (-2.55, py + 0.08, beam_z - 0.02), (0.15, py + 0.08, beam_z - 0.02), 0.22, 7, start=2)
    if not lod():
        paper_chain(b, craft, (dx - 0.85, wy - 0.14, SILL + OPEN_H + 0.3), (dx + 0.85, wy - 0.14, SILL + OPEN_H + 0.3), 0.16)
        punch_table(b, craft, P, 3.2, y0 - 0.75, SILL)
    jack(b, craft, dx + 1.3, py - 0.5, 0.0, 0.32, 0, -10)
    jack(b, craft, dx - 1.35, py - 0.55, 0.0, 0.26, 2, 14, H(0xF59A23))
    jack(b, craft, -3.6, y0 - 1.3, SILL, 0.24, 1, 20)
    lh.finish(b, "Hallorans")


def punch_table(b, craft, P, x, y, z):
    """A little porch table: a striped cloth, a bowl of punch and paper cups (the party spilling out)."""
    wood = P["trim_z"]
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box(wood, (0.05, 0.05, 0.62), (x + sx * 0.3, y + sy * 0.18, z + 0.31), bevel=0.008)
    cloth = craft.striped_cloth(H(0xEE7F2D), H(0xF4E6C8), 0.1, "X")
    b.box(cloth, (0.76, 0.5, 0.03), (x, y, z + 0.64), bevel=0.008, tint=1.0)
    b.box(cloth, (0.76, 0.02, 0.16), (x, y - 0.25, z + 0.56), bevel=0.004, tint=1.0)
    paint = P["paint"]
    b.lathe(paint, [(0.0, 0.0), (0.08, 0.0), (0.15, 0.08), (0.16, 0.12), (0.0, 0.12)], 14, T(x - 0.1, y, z + 0.655), tint=lc(H(0xC9442E)))
    for k, (cx, cy) in enumerate(((0.18, -0.1), (0.27, 0.05), (0.12, 0.12))):
        b.lathe(craft.paper_white(), [(0.0, 0.0), (0.025, 0.0), (0.035, 0.08), (0.0, 0.08)], 8, T(x + cx, y + cy, z + 0.655),
                tint=lc((E["orange"], H(0x7A3E6E), E["green"])[k]))


# --- the saltbox ------------------------------------------------------------------------------------------------------

SALT_BODY = H(0x6F8F5A)
SALT_ROOF = H(0x3B3462)
SALT_DOOR = H(0xE6BE5A)


def build_saltbox(craft):
    b = lh.Builder(75 + 10 * lod())
    P = paints(craft, SALT_BODY, SALT_ROOF, SALT_DOOR, accent=H(0x7A3E6E), trim=E["bone_dim"])
    dx, wy = DOORS["Saltbox"]
    x0, x1, y0, y1 = -2.9, 2.9, wy, 2.9
    s1, s2 = 2.6, 2.2
    front_h = s1 + s2  # two storeys at the front
    back_h = s1  # one at the back
    pitch = 40.0
    t = math.tan(math.radians(pitch))
    depth = y1 - y0
    r1 = (depth - (front_h - back_h) / t) / 2  # the front run, so both slopes share the pitch
    ridge_y = y0 + r1
    ridge = SILL + front_h + r1 * t
    lit_hall = hall_window(b, craft, P, "Saltbox", cutouts=((cutout("ghost", 0.48), E["bone"]),))
    front = [lit_hall,
             dict(x=-1.35, z=s1 + 0.4, w=0.8, h=1.1, shutters=True),
             dict(x=1.15, z=s1 + 0.4, w=0.8, h=1.1, shutters=True, lit=True)]
    # the front wall at full height; the back and the sides one storey (the sides' upper parts are cut to the roof)
    plinth(b, P, x0, x1, y0, y1)
    with b.at(T(0, y0, SILL)):
        ops = [(wn["x"] - wn["w"] / 2, wn["x"] + wn["w"] / 2, wn["z"], wn["z"] + wn["h"]) for wn in front]
        ops.append((dx - OPEN_W / 2 - 0.02, dx + OPEN_W / 2 + 0.02, 0.0, OPEN_H + 0.02))
        wall(b, P, x1 - x0, front_h, ops)
        for wn in front:
            window(b, craft, P, wn["x"], wn["z"], wn["w"], wn["h"], wn.get("lit", False), wn.get("shutters", True),
                   wn.get("room", "window"), wn.get("cutouts", ()))
    with b.at(T(0, y1, SILL) @ R("Z", 180)):
        wall(b, P, x1 - x0, back_h, ((-0.4, 0.4, 0.75, 1.85),))
        window(b, craft, P, 0.0, 0.75, 0.8, 1.1, False, True)
    for sx in (-1, 1):
        M = T(sx * x1, (y0 + y1) / 2, SILL) @ R("Z", sx * 90)
        with b.at(M):
            wall(b, P, depth, back_h, ((-0.35, 0.35, 0.75, 1.9),))
            window(b, craft, P, 0.0, 0.75, 0.7, 1.15, sx < 0, False)
        # the side above the first storey: from the back eave up to the ridge and down to the front eave
        u = lambda y: (y - (y0 + y1) / 2) * sx  # noqa: E731  along the wall, seen from outside
        top = [(u(y1), 0.0), (u(ridge_y), ridge - SILL - back_h), (u(y0), front_h - back_h), (u(y0), 0.0)]
        if sx < 0:
            top = top[::-1]
        clap_outline(b, P, top, T(sx * x1, (y0 + y1) / 2, SILL + back_h) @ R("Z", sx * 90))
        if not lod():
            with b.at(T(sx * x1, (y0 + y1) / 2, SILL + back_h) @ R("Z", sx * 90)):
                window(b, craft, P, u(ridge_y - 0.2), 0.45, 0.55, 0.75, False, False)
        corner(b, P, sx * x1, y0, 0 if sx < 0 else 90, front_h)
        corner(b, P, sx * x1, y1, 270 if sx < 0 else 180, back_h)
    b.box(P["trim_x"], (x1 - x0 + 0.12, 0.08, 0.14), (0, y0 - 0.04, SILL + s1), bevel=0 if lod() else 0.014)
    # the roof: a short front slope and the long back one, both at the same pitch
    over = 0.3
    fl = (r1 + over) / math.cos(math.radians(pitch))
    bl = (y1 - ridge_y + over) / math.cos(math.radians(pitch))
    shingle_panel(b, P, x1 - x0 + 2 * over, fl, pitch, T(0, y0 - over, SILL + front_h - over * t))
    shingle_panel(b, P, x1 - x0 + 2 * over, bl, pitch, T(0, y1 + over, SILL + back_h - over * t) @ R("Z", 180))
    b.cyl(P["trim_y"], 0.09, x1 - x0 + 2 * over + 0.06, T(0, ridge_y, ridge + 0.03) @ R("Y", 90), segments=6 if lod() else 8)
    for sx in (-1, 1):  # rakes on both ends
        for y_a, z_a, length, sgn in ((y0 - over, SILL + front_h - over * t, fl, 1), (y1 + over, SILL + back_h - over * t, bl, -1)):
            mid_y = y_a + sgn * (length * math.cos(math.radians(pitch))) / 2
            mid_z = z_a + (length * math.sin(math.radians(pitch))) / 2
            b.box(P["trim_x"], (0.07, length + 0.04, 0.18), (sx * (x1 + over), mid_y, mid_z), bevel=0 if lod() else 0.012,
                  rot=R("X", sgn * pitch))
    chimney(b, P, -0.6, ridge_y + 0.15, ridge - 0.8, ridge + 1.0, size=0.8, lean=0.0, pots=2)
    # the door: a gabled hood on brackets, the landing and steps; a window box under the lit window
    door_frame(b, craft, P, dx, wy)
    hz = SILL + OPEN_H + 0.3
    b.prism(P["shingle"], [(-0.95, 0.0), (0.95, 0.0), (0.0, 0.62)], 0.75, T(dx, wy - 0.75, hz), tint=(1.05, 0.95, 1.1))
    b.prism(P["trim_x"], [(-1.02, -0.1), (1.02, -0.1), (0.0, 0.68)], 0.06, T(dx, wy - 0.8, hz), tint=1.0)
    b.prism(P["clap"], [(-0.6, 0.06), (0.6, 0.06), (0.0, 0.42)], 0.02, T(dx, wy - 0.815, hz), tint=1.1)
    for sx in (-1, 1):
        r = 0.45
        br = [(0.0, 0.0), (r, 0.0), (r, -0.06)] + el.arc(r, -r, r - 0.06, 90, 180, 4 if lod() else 6)[1:] + [(0.0, -r)]
        with b.at(T(dx + sx * 0.78, wy, hz - 0.04) @ R("Z", -90)):
            b.prism(P["trim_x"], br, 0.06, T(0, -0.03, 0), bevel=0 if lod() else 0.01)
    landing(b, P, dx, wy, 1.8, 0.5)
    steps(b, P, dx, wy - 0.5, 1.8)
    hx_, hz_, hw_, _hh = HALL_WINDOW["Saltbox"]
    flower_box(b, craft, P, hx_, wy, hz_ - 0.02, hw_ + 0.25)
    # a pumpkin pair by the steps, a little paper chain under the eave
    jack(b, craft, dx + 1.25, wy - 0.7, 0.0, 0.3, 0, -10)
    jack(b, craft, dx - 1.3, wy - 0.85, 0.0, 0.22, None, 25, H(0xF0E3C4))
    jack(b, craft, -2.3, wy - 0.6, 0.0, 0.26, 2, 8, H(0xF59A23))
    if not lod():
        paper_chain(b, craft, (x0 + 0.15, y0 - 0.12, SILL + front_h - 0.2), (x1 - 0.15, y0 - 0.12, SILL + front_h - 0.2), 0.26)
    lh.finish(b, "Saltbox")


# --- the cedar Dutch colonial -------------------------------------------------------------------------------------------

CEDAR_BODY = H(0xA8653A)
CEDAR_ROOF = H(0x34405A)
CEDAR_DOOR = H(0x3E7A52)


def gambrel_profile(half, eave, lower_pitch=68.0, upper_pitch=26.0, inset=0.8):
    """The gambrel's outline (x, z from the eave line): steep lower slopes, a shallow top."""
    hb = half - inset
    zb = inset * math.tan(math.radians(lower_pitch))
    zr = zb + hb * math.tan(math.radians(upper_pitch))
    return [(-half, 0.0), (half, 0.0), (hb, zb), (0.0, zr), (-hb, zb)], zb, zr, hb


def build_cedar(craft):
    b = lh.Builder(76 + 10 * lod())
    P = paints(craft, CEDAR_BODY, CEDAR_ROOF, CEDAR_DOOR, accent=H(0x6E2F5E), trim=E["bone_dim"],
               roof_tints=[(1, 1, 1)] * 5 + [(1.15, 1.0, 1.1), (0.85, 0.9, 1.1), (0.9, 0.85, 0.95)])
    P["scale"] = craft.tinted(shade(CEDAR_BODY, 1.08), 0.85, 0.3, 6.0)
    dx, wy = DOORS["Cedar"]
    x0, x1, y0, y1 = -3.8, 3.8, wy, 2.7
    h1 = 2.7
    eave = SILL + h1
    hy = (y1 - y0) / 2
    cy = (y0 + y1) / 2
    front = [hall_window(b, craft, P, "Cedar"),
             dict(x=2.2, z=0.7, w=1.0, h=1.3, lit=True, cutouts=((cutout("cat", 0.52), E["ink"]),))]
    block(b, craft, P, x0, x1, y0, y1, h1, front=front, left=[], right=[], back=[], door=dx)
    # the gambrel roof runs along x: its profile on both ends (fish-scale shingles, a small dark window)
    over = 0.3
    prof, zb, zr, hb = gambrel_profile(hy, eave)
    for sx in (-1, 1):
        M = T(sx * x1, cy, eave) @ R("Z", sx * 90)
        outline = [(x * -sx, z) for x, z in prof]
        if sx > 0:
            outline = outline[::-1]
        scale_outline(b, P, outline, M, P["scale"])
        with b.at(M):
            b.box(P["trim_x"], (2 * hy + 0.1, 0.07, 0.14), (0, -0.03, 0.02), bevel=0 if lod() else 0.014)
            window(b, craft, P, 0.0, 0.45, 0.6, 0.85, lit=False, shutters=False)
        corner(b, P, sx * x1, y0, 0 if sx < 0 else 90, h1)
        corner(b, P, sx * x1, y1, 270 if sx < 0 else 180, h1)
    low_pitch = math.degrees(math.atan2(zb, hy - hb))
    up_pitch = math.degrees(math.atan2(zr - zb, hb))
    up_len = math.hypot(zr - zb, hb) + 0.04
    width = x1 - x0 + 2 * over
    dorm_x0, dorm_x1 = -2.6, 2.6

    def keep_dormer(cx_, y0_, y1_, hw):
        return not (dorm_x0 - 0.05 < cx_ + hw * 0.5 and cx_ - hw * 0.5 < dorm_x1 + 0.05 and y1_ > 0.5)
    o = 0.12  # the lower slopes' overhang (steep: a little goes a long way down)
    low_len = math.hypot(zb, hy - hb) + o / math.cos(math.radians(low_pitch))
    for side, keep in ((-1, keep_dormer), (1, None)):
        rz = 0 if side < 0 else 180
        yy = cy + side * (hy + o)
        M_low = T(0, yy, eave - o * math.tan(math.radians(low_pitch))) @ R("Z", rz)
        shingle_panel(b, P, width, low_len, low_pitch, M_low, keep=keep)
        M_up = T(0, cy + side * hb, eave + zb) @ R("Z", rz)
        shingle_panel(b, P, width, up_len, up_pitch, M_up, fascia=False)
        b.cyl(P["trim_x"], 0.06, width + 0.04, T(0, cy + side * hb, eave + zb + 0.02) @ R("Y", 90), segments=6)
    b.cyl(P["trim_y"], 0.09, width + 0.06, T(0, cy, eave + zr + 0.04) @ R("Y", 90), segments=6 if lod() else 8)
    # the long shed dormer across the front's lower slope (dark glass: never a lit attic window)
    dz0 = eave + 0.25
    dh = zb - 0.1
    dyf = y0 + 0.1
    with b.at(T(0, dyf, dz0)):
        wall(b, P, dorm_x1 - dorm_x0, dh, tuple((x - 0.36, x + 0.36, 0.25, 1.15) for x in (-1.6, 0.0, 1.6)), base=False, frieze=True)
        for x in (-1.6, 0.0, 1.6):
            window(b, craft, P, x, 0.25, 0.72, 0.9, lit=False, shutters=False)
        for sx in (-1, 1):
            b.box(P["clap"], (0.1, 0.9, dh), (sx * ((dorm_x1 - dorm_x0) / 2 - 0.05), 0.45, dh / 2), bevel=0, tint=0.85)
    dpitch = 12.0
    dlen = ((cy - hb + 0.3) - (dyf - 0.25)) / math.cos(math.radians(dpitch))
    shingle_panel(b, P, dorm_x1 - dorm_x0 + 0.4, dlen, dpitch, T(0, dyf - 0.25, dz0 + dh - 0.25 * math.tan(math.radians(dpitch))))
    chimney(b, P, x1 - 0.55, cy + 1.0, eave + zb - 0.4, eave + zr + 1.1, size=0.62, lean=1.5)
    # the door's portico: a curved hood on two slim columns, the landing and steps
    door_frame(b, craft, P, dx, wy)
    hz = SILL + OPEN_H + 0.28
    hood_w = 2.2
    arc_pts = el.arc(0.0, 0.0, hood_w / 2, 0, 180, 6 if lod() else 12)
    b.prism(P["trim_x"], [(x, z * 0.45) for x, z in arc_pts] + [(-hood_w / 2, -0.12), (hood_w / 2, -0.12)], 0.62,
            T(dx, wy - 0.62, hz), tint=1.0)
    b.prism(P["shingle"], [(x * 1.05, z * 0.5 + 0.04) for x, z in arc_pts], 0.62, T(dx, wy - 0.63, hz), tint=(1.05, 1.0, 1.1))
    for sx in (-1, 1):  # the columns stand on the landing's front, out of the leaf's swing
        x = dx + sx * 0.97
        if lod():
            b.box(P["trim_z"], (0.14, 0.14, hz - SILL), (x, wy - 0.4, (SILL + hz) / 2), bevel=0)
        else:
            b.lathe(P["trim_z"], [(0.0, 0.0), (0.08, 0.0), (0.08, 0.07), (0.055, 0.11), (0.05, hz - SILL - 0.14), (0.075, hz - SILL - 0.06),
                                  (0.075, hz - SILL), (0.0, hz - SILL)], 10, T(x, wy - 0.4, SILL))
    landing(b, P, dx, wy, 2.2, 0.5)
    steps(b, P, dx, wy - 0.5, 1.8)
    for x in (-2.2, 2.2):
        flower_box(b, craft, P, x, wy, SILL + 0.68, 1.25)
    jack(b, craft, dx + 1.4, wy - 0.75, 0.0, 0.33, 0, -16)
    jack(b, craft, dx + 1.85, wy - 0.55, 0.0, 0.21, None, 30, H(0xF0E3C4))
    jack(b, craft, dx - 1.45, wy - 0.8, 0.0, 0.28, 2, 12, H(0xF59A23))
    bunting(b, craft, (x0 + 0.1, y0 - 0.1, SILL + h1 - 0.12), (dx - 1.0, y0 - 0.1, SILL + h1 - 0.12), 0.24, 5, start=4)
    bunting(b, craft, (dx + 1.0, y0 - 0.1, SILL + h1 - 0.12), (x1 - 0.1, y0 - 0.1, SILL + h1 - 0.12), 0.24, 5, start=1)
    lh.finish(b, "Cedar")


BUILDERS = {"Hallorans": build_hallorans, "Saltbox": build_saltbox, "Cedar": build_cedar}


# --- door leaves (origin: the hinge edge at the sill; the leaf runs along +X; front toward -Y) ---------------------------

def build_leaf_hallorans(craft):
    b = lh.Builder(94)
    door = craft.timber(HALLORAN_DOOR, "Z", wear=0.35, bare=E["timber_dark"])
    door_x = craft.timber(HALLORAN_DOOR, "X", wear=0.35, bare=E["timber_dark"])
    panel = craft.timber(E["candy"], "Z", wear=0.25, bare=E["timber_dark"])
    lh._leaf_core(b, door, door_x)
    W, Hh = DOOR_W, DOOR_H
    for x in (0.07, W - 0.07):
        b.box(door, (0.13, 0.03, Hh - 0.04), (x, -0.012, Hh / 2), bevel=0.01)
    for z, h in ((0.1, 0.18), (1.02, 0.12), (Hh - 0.09, 0.16)):
        b.box(door_x, (W - 0.26, 0.03, h), (W / 2, -0.012, z), bevel=0.01)
    b.box(door, (0.1, 0.03, Hh - 0.36), (W / 2, -0.012, Hh / 2 + 0.02), bevel=0.01)
    for px in (W / 2 - 0.235, W / 2 + 0.235):
        for z0, z1 in ((0.2, 0.96), (1.08, Hh - 0.18)):
            b.box(panel, (0.3, 0.022, z1 - z0 - 0.06), (px, -0.02, (z0 + z1) / 2), bevel=0.02, tint=1.0)
    paint = craft.paint()
    # a string of tiny paper flags across the top rail (the party's own garland)
    pts = el.catenary((0.12, -0.04, Hh - 0.12), (W - 0.12, -0.04, Hh - 0.12), 0.12, 9)
    cols = (E["orange"], E["green"], E["candy"], H(0xC9442E))
    for i, (a, c) in enumerate(zip(pts, pts[1:])):
        a, c = Vector(a), Vector(c)
        b.prism(craft.paper_white(), [(a.x, a.z), (c.x, c.z), ((a.x + c.x) / 2, (a.z + c.z) / 2 - 0.09)], 0.004,
                T(0, -0.046, 0), tint=lc(cols[i % 4]))
        b.rod(paint, a, c, 0.003, 3, lc(E["bone"]))
    b.lathe(paint, [(0.0, 0.0), (0.03, 0.0), (0.024, 0.03), (0.045, 0.055), (0.0, 0.08)], 12, T(W - 0.12, -0.03, 1.0) @ R("X", 90),
            tint=lc(E["brass"]))
    b.box(paint, (0.07, 0.012, 0.16), (W - 0.12, -0.03, 1.0), bevel=0.005, tint=lc(E["brass"]))
    for z in (0.25, 1.05, 1.85):
        b.box(paint, (0.05, 0.02, 0.1), (0.02, -0.006, z), bevel=0.004, tint=lc(E["brass"]))
    b.finish(LEAF["Hallorans"])


def build_leaf_saltbox(craft):
    b = lh.Builder(97)
    door = craft.timber(SALT_DOOR, "Z", wear=0.3, bare=E["timber_dark"])
    door_x = craft.timber(SALT_DOOR, "X", wear=0.3, bare=E["timber_dark"])
    W, Hh = DOOR_W, DOOR_H
    n = 7  # board and batten
    for i in range(n):
        xa, xb = 0.01 + i * (W - 0.02) / n + 0.003, 0.01 + (i + 1) * (W - 0.02) / n - 0.003
        b.box(door, (xb - xa, 0.045, Hh - 0.02), ((xa + xb) / 2, 0.0225, Hh / 2), bevel=0.005, tint=b.vary(0.9, 1.08))
    for z in (0.3, 1.0, Hh - 0.25):
        b.box(door_x, (W - 0.1, 0.03, 0.14), (W / 2, -0.012, z), bevel=0.01)
    b.rod(door_x, (0.12, -0.012, 0.36), (W - 0.12, -0.012, 0.95), 0.03, 4, 1.0)  # the Z brace
    glass = craft.tinted((0.16, 0.11, 0.12), 0.15, 0.1)
    trim = craft.timber(E["bone_dim"], "Z", wear=0.4, bare=E["timber_dark"])
    wz0, wz1 = 1.4, 1.82
    b.box(glass, (0.42, 0.01, wz1 - wz0), (W / 2, -0.016, (wz0 + wz1) / 2), bevel=0, tint=1.0)
    b.box(trim, (0.5, 0.03, 0.04), (W / 2, -0.024, wz0 - 0.02), bevel=0.006)
    b.box(trim, (0.5, 0.03, 0.04), (W / 2, -0.024, wz1 + 0.02), bevel=0.006)
    for sx in (-1, 1):
        b.box(trim, (0.04, 0.03, wz1 - wz0 + 0.08), (W / 2 + sx * 0.23, -0.024, (wz0 + wz1) / 2), bevel=0.006)
    b.box(trim, (0.025, 0.02, wz1 - wz0), (W / 2, -0.024, (wz0 + wz1) / 2), bevel=0.004)
    paint = craft.paint()
    # a black paper cat, sitting, pinned at a child's eye height
    b.paper(craft.paper_white(), st.cat_cutout(0.42), T(W / 2 + 0.04, -0.04, 0.82) @ R("Y", -5), lc(E["ink"]), fold=0.02, curl=0.04, cuts=1)
    for s in (-1, 1):
        b.disc(paint, 0.011, 0.003, T(W / 2 + 0.04 + s * 0.022 + 0.004, -0.05, 0.82 + 0.31), segs=8, tint=lc(E["candy"]))
    b.lathe(paint, [(0.0, 0.0), (0.012, 0.0), (0.012, 0.01), (0.0, 0.016)], 8, T(W / 2 + 0.04, -0.045, 0.82 + 0.4) @ R("X", 90),
            tint=lc(E["orange"]))
    b.lathe(paint, [(0.0, 0.0), (0.024, 0.0), (0.018, 0.03), (0.038, 0.05), (0.032, 0.08), (0.0, 0.09)], 10,
            T(W - 0.13, -0.03, 1.0) @ R("X", 90), tint=lc(E["ink"]))
    b.box(paint, (0.06, 0.012, 0.2), (W - 0.13, -0.03, 1.0), bevel=0.005, tint=lc(E["ink"]))
    for z in (0.3, 1.0, Hh - 0.25):  # strap hinges
        b.box(paint, (0.32, 0.012, 0.05), (0.16, -0.03, z), bevel=0.004, tint=lc(E["ink"]))
    b.finish(LEAF["Saltbox"])


def build_leaf_cedar(craft):
    b = lh.Builder(98)
    door = craft.timber(CEDAR_DOOR, "Z", wear=0.35, bare=E["timber_dark"])
    door_x = craft.timber(CEDAR_DOOR, "X", wear=0.35, bare=E["timber_dark"])
    lh._leaf_core(b, door, door_x)
    W, Hh = DOOR_W, DOOR_H
    for x in (0.07, W - 0.07):
        b.box(door, (0.13, 0.03, Hh - 0.04), (x, -0.012, Hh / 2), bevel=0.01)
    for z, h in ((0.1, 0.18), (0.78, 0.1), (1.42, 0.1), (Hh - 0.09, 0.16)):
        b.box(door_x, (W - 0.26, 0.03, h), (W / 2, -0.012, z), bevel=0.01)
    b.box(door, (0.1, 0.03, Hh - 0.36), (W / 2, -0.012, Hh / 2 + 0.02), bevel=0.01)
    for px in (W / 2 - 0.235, W / 2 + 0.235):  # six raised panels
        for z0, z1 in ((0.2, 0.73), (0.84, 1.37), (1.48, Hh - 0.18)):
            b.box(door, (0.3, 0.025, z1 - z0 - 0.04), (px, -0.02, (z0 + z1) / 2), bevel=0.02, tint=1.1)
    paint = craft.paint()
    # a felt wreath: a willow ring, paper oak leaves and felt acorns, a plum bow
    c = Vector((W / 2, -0.035, 1.12))
    b.ring(paint, 0.12, 0.15, 0.025, T(c.x, c.y + 0.012, c.z), segs=16, tint=lc(H(0x6B4A3A)))
    cols = (E["leaf_a"], E["leaf_c"], H(0x8E6440))
    felt = craft.tinted((1.0, 1.0, 1.0), 0.95, 0.18, 30.0, sheen=0.35)
    for k in range(12):
        a = 2 * math.pi * k / 12
        p = c + Vector((math.cos(a) * 0.14, -0.004 * (k % 3), math.sin(a) * 0.14))
        pr.leaf(b, craft, T(*p) @ R("Y", -math.degrees(a) + 90 + b.rng.uniform(-25, 25)), 0.08, cols[k % 3], curl=0.2)
        if k % 2:
            q = c + Vector((math.cos(a + 0.2) * 0.12, -0.03, math.sin(a + 0.2) * 0.12))
            b.lathe(felt, [(0.0, -0.022), (0.016, -0.015), (0.018, 0.0), (0.0, 0.004)], 8, T(*q) @ R("X", 90), tint=lc(H(0xB98A5A)))
            b.lathe(felt, [(0.0, 0.0), (0.02, 0.002), (0.017, 0.012), (0.0, 0.016)], 8, T(q.x, q.y, q.z + 0.004) @ R("X", 90),
                    tint=lc(H(0x6B4A3A)))
    b.prism(craft.paper_white(), [(-0.05, 0.0), (0.05, 0.0), (0.09, -0.07), (0.02, -0.03), (0.0, -0.11), (-0.02, -0.03), (-0.09, -0.07)],
            0.006, T(c.x, c.y - 0.012, c.z - 0.14), tint=lc(H(0x7A3E6E)))
    b.lathe(paint, [(0.0, 0.0), (0.026, 0.0), (0.02, 0.03), (0.036, 0.05), (0.03, 0.08), (0.0, 0.09)], 10,
            T(W - 0.12, -0.03, 1.0) @ R("X", 90), tint=lc(E["brass"]))
    b.box(paint, (0.06, 0.012, 0.15), (W - 0.12, -0.03, 1.0), bevel=0.005, tint=lc(E["brass"]))
    b.box(paint, (W - 0.2, 0.01, 0.14), (W / 2, -0.032, 0.11), bevel=0.004, tint=lc(shade(E["brass"], 0.85)))
    for z in (0.25, 1.05, 1.85):
        b.box(paint, (0.05, 0.02, 0.1), (0.02, -0.006, z), bevel=0.004, tint=lc(E["brass"]))
    b.finish(LEAF["Cedar"])


LEAF_BUILDERS = {"Hallorans": build_leaf_hallorans, "Saltbox": build_leaf_saltbox, "Cedar": build_leaf_cedar}


# --- porch lamps (origin: the middle of the glass; the bracket runs back to the wall along +Y) ---------------------------

def build_lamp(craft, house):
    b = lh.Builder(105 + HOUSES.index(house))
    paint = craft.paint()
    glass = craft.glow(lh.LAMP_GLASS, 2.0)
    frame = {"Hallorans": E["ink"], "Saltbox": E["brass"], "Cedar": shade(E["ink"], 1.3)}[house]
    cap = {"Hallorans": E["candy"], "Saltbox": H(0x4E7A3A), "Cedar": H(0x7A3E6E)}[house]
    sides, rr, hh = {"Hallorans": (8, 0.1, 0.27), "Saltbox": (12, 0.095, 0.25), "Cedar": (4, 0.1, 0.29)}[house]
    turn = 45.0 if sides == 4 else 22.5 if sides == 8 else 0.0
    wall_y = -lh.LAMP_AT[2]
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "Lamp"
    b.lathe(glass, [(0.0, -hh / 2), (rr * 0.9, -hh / 2), (rr, -hh * 0.2), (rr, hh * 0.35), (rr * 0.85, hh / 2), (0.0, hh / 2)], sides,
            R("Z", turn))
    b.glow_tag = prev
    for i in range(sides):
        if sides == 12 and i % 3:
            continue
        a = math.radians(turn + 360 * (i + 0.5) / sides)
        p = Vector((math.cos(a) * rr * 1.02, math.sin(a) * rr * 1.02, 0))
        b.rod(paint, p + Vector((0, 0, -hh / 2)), p + Vector((0, 0, hh / 2)), 0.008, 4, lc(frame))
    b.lathe(paint, [(0.0, -hh / 2 - 0.05), (rr * 0.7, -hh / 2 - 0.05), (rr * 1.05, -hh / 2 - 0.01), (rr * 1.05, -hh / 2 + 0.005),
                    (0.0, -hh / 2 + 0.005)], sides, R("Z", turn), tint=lc(frame))
    b.lathe(paint, [(0.0, hh / 2 - 0.005), (rr * 1.15, hh / 2 - 0.005), (rr * 1.15, hh / 2 + 0.02), (rr * 0.5, hh / 2 + 0.1),
                    (0.07, hh / 2 + 0.12), (0.0, hh / 2 + 0.13)], sides, R("Z", turn), tint=lc(cap))
    b.lathe(paint, [(0.0, 0.0), (0.03, 0.0), (0.0, 0.07)], 8, T(0, 0, hh / 2 + 0.13), tint=lc(frame))
    top = hh / 2 + 0.16
    b.box(paint, (0.12, 0.02, 0.26), (0, wall_y - 0.01, 0.05), bevel=0.006, tint=lc(frame))
    b.rod(paint, (0, wall_y - 0.02, top), (0, 0.0, top), 0.012, 6, lc(frame))
    b.rod(paint, (0, wall_y - 0.02, -0.04), (0, wall_y * 0.45, top), 0.01, 6, lc(frame))
    b.ring(paint, 0.035, 0.05, 0.012, T(0, wall_y * 0.55, top + 0.05) @ R("Z", 90), segs=10, tint=lc(frame))
    b.finish(LAMP[house])


def register():
    """Adds the west houses to `lane_houses`' tables, so its export and review helpers (hall blockers, LOD switch,
    roof texel weight) work on them unchanged. The east houses' tables keep their entries."""
    lh.DOORS.update(DOORS)
    lh.FOOTPRINT.update(FOOTPRINT)
    lh.STAND.update(STAND)
    lh.MODEL.update(MODEL)
    lh.LEAF.update(LEAF)
    lh.LAMP.update(LAMP)
    lh.BUILDERS.update(BUILDERS)
    lh.LEAF_BUILDERS.update(LEAF_BUILDERS)
