"""The west lane's bend (docs/living-street.md §2.2 "Toward the next places", §2.3; docs/living-street-west-lane.md):
past the Hallorans the lane bends north and climbs gently toward Bramble Row, and a cider table where two Bramble Row
grown-ups chat closes the way (a party table "visually closes" a passage, spec §4). Three models on one atlas
(`WestBend`), placed by `WestLaneLayout.Bend`:

  BendSteps          origin at the ground on the bend's centre line (Unity x -37, z 0): a flagstone ramp 5 m wide with
                     fieldstone kerbs, climbing 0.5 m from z 4.6 to 11; five stone steps 3.2 m wide up to a landing at
                     1.5 m (fieldstone cheeks either side of the steps, a parapet each side of the landing); beyond the
                     table, the steps go on up toward Bramble Row between stone walls (out of reach). Two little
                     lanterns on the cheeks and a pair of jack-o'-lanterns invite the child up.
  CiderTable         origin on the landing under the table's centre, front toward -Y (the lane): a trestle table under
                     an orange-and-bone striped cloth with paper bunting along its front, a cider keg with a brass tap,
                     paper cups, a jug, a bowl of apples, a lantern on a post at its corner and a crate of apples.
  BrambleRowSkyline  origin at Bramble Row's ground (Unity y 2.6) on the skyline's front line: four tall narrow houses
                     with steep slate roofs and chimneys on a fieldstone bank, washing lines strung between them with
                     paper shirts, socks and towels pegged on. Every window is dark glass, and nothing moves or glows on
                     the roofs: the walking lantern there is case 02's own intro (§2.2). Skyline only, never walkable.

The colliders are `WestLaneLayout.Colliders` (the ramp's pitched slab, the steps, the landing, the cheeks, the
parapets, the table), and these shapes follow them. Rules (§3.4 rule 6, §6 rule 1): no silver cloth (the washing is
warm paper colours, never a torn triangle), no foil, no owl, fox, moth, moon, star or bell motif, no bats, no lit attic
or high window. Conventions: metres, Z up, front toward -Y (Unity -Z), Unity x, z = Blender x, y.
"""
import math

from mathutils import Vector

import env_lib as el
import lane_houses as lh
import props as pr
import street as st
from env_lib import E, H, R, T, lc, shade

STEPS_X = -37.0  # WestLaneLayout.StepsX (the BendSteps origin)
RAMP_HALF, RAMP_Y0, RAMP_Y1, RAMP_TOP = 2.5, 4.6, 11.0, 0.5
STEP_N, STEP_RISE, STEP_TREAD, STEPS_HALF = 5, 0.2, 0.38, 1.6
STEPS_END = RAMP_Y1 + STEP_N * STEP_TREAD
LANDING_Y, LANDING_HALF = RAMP_TOP + STEP_N * STEP_RISE, 2.5
TABLE_WALL = 14.9  # WestLaneLayout.TableWallZ
LANDING_END = TABLE_WALL + 1.0
TABLE_Z, TABLE_HALF_W, TABLE_HALF_D, TABLE_H = 14.4, 1.2, 0.4, 0.8
SKYLINE_Z, SKYLINE_X, SKYLINE_BASE = 22.5, -37.0, 2.6  # WestLaneLayout.Skyline*

LOD = [0]


def paints(craft):
    return {
        "flag": craft.tinted(H(0x6E6478), 0.9, 0.3, 4.0), "stone": craft.tinted(H(0x6A5C72), 0.92, 0.35, 5.0),
        "field": craft.tinted(H(0x857891), 0.9, 0.38, 5.0), "cap": craft.tinted(H(0x9A8EA2), 0.85, 0.3, 4.0),
        "grass": craft.tinted(H(0x2B4E46), 0.95, 0.3, 6.0), "paint": craft.paint(), "paper": craft.paper_white(),
        "wood": craft.timber(H(0x8E5E3E), "X", wear=0.3, bare=E["timber_dark"]),
        "wood_z": craft.timber(H(0x8E5E3E), "Z", wear=0.3, bare=E["timber_dark"]),
        "keg": craft.timber(H(0xA06A3E), "Z", wear=0.2, bare=E["timber_dark"]),
        "lamp": craft.glow(H(0xFFC27A), 2.0),
    }


def _stone_row(b, mat, x0, x1, y0, y1, z, h, rng, n=None, tint=None):
    """A row of chunky stones across x0..x1 (each a bevelled block a hair different)."""
    n = n or max(1, round((x1 - x0) / 0.62))
    w = (x1 - x0) / n
    for i in range(n):
        jit = rng.uniform(-0.06, 0.06) if 0 < i < n else 0.0
        a = x0 + i * w + (jit if i else 0.0)
        c = x0 + (i + 1) * w + (rng.uniform(-0.06, 0.06) if i < n - 1 else 0.0)
        b.box(mat, (c - a - 0.025, y1 - y0 - 0.025, h), ((a + c) / 2, (y0 + y1) / 2, z - h / 2), bevel=0.03,
              tint=tint or b.vary(0.82, 1.12))


def _field_wall(b, P, x0, x1, y0, y1, z0, z1, cap=True, faces=(-1, 1), course=0.32, stone=0.55):
    """A fieldstone wall block: courses of rounded stones on a backing (on the `faces` that are seen: -1 the low side,
    1 the high side of the wall's thin axis), a flat cap on top."""
    b.box(P["stone"], (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), bevel=0, tint=0.7)
    rows = max(1, int((z1 - z0) / course))
    hgt = (z1 - z0) / rows
    long_y = (y1 - y0) > (x1 - x0)
    for r in range(rows):
        zc = z0 + (r + 0.5) * hgt
        length = (y1 - y0) if long_y else (x1 - x0)
        n = max(1, round(length / stone))
        sw = length / n
        off = sw * 0.5 if r % 2 else 0.0
        for i in range(n + (1 if r % 2 else 0)):
            a = max(0.0, i * sw - off)
            c = min(length, (i + 1) * sw - off)
            if c - a < 0.12:
                continue
            m = (a + c) / 2
            for side in faces:
                if long_y:
                    x = x0 if side < 0 else x1
                    b.box(P["field"], (0.06, c - a - 0.03, hgt - 0.03), (x + side * 0.02, y0 + m, zc), bevel=0.02,
                          tint=b.vary(0.8, 1.15))
                else:
                    y = y0 if side < 0 else y1
                    b.box(P["field"], (c - a - 0.03, 0.06, hgt - 0.03), (x0 + m, y + side * 0.02, zc), bevel=0.02,
                          tint=b.vary(0.8, 1.15))
    if cap:
        b.box(P["cap"], (x1 - x0 + 0.08, y1 - y0 + 0.08, 0.09), ((x0 + x1) / 2, (y0 + y1) / 2, z1 + 0.04), bevel=0.02, tint=b.vary(0.9, 1.05))


def _little_lantern(b, craft, P, x, y, z):
    """A small square lantern on a short iron post (its glass is `Lamp_Glow`)."""
    ink = lc(E["ink"])
    b.rod(P["paint"], (x, y, z), (x, y, z + 0.45), 0.02, 6, ink)
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "Lamp"
    b.lathe(P["lamp"], [(0.0, 0.0), (0.08, 0.0), (0.09, 0.08), (0.08, 0.18), (0.0, 0.18)], 4, T(x, y, z + 0.47) @ R("Z", 45))
    b.glow_tag = prev
    for k in range(4):
        a = math.radians(45 + 90 * k)
        p = Vector((x + math.cos(a) * 0.092, y + math.sin(a) * 0.092, z + 0.47))
        b.rod(P["paint"], p, p + Vector((0, 0, 0.18)), 0.007, 4, ink)
    b.lathe(P["paint"], [(0.0, 0.0), (0.12, 0.0), (0.04, 0.09), (0.0, 0.1)], 4, T(x, y, z + 0.65) @ R("Z", 45), tint=lc(E["orange"]))


def build_steps(craft):
    b = lh.Builder(131 + 10 * LOD[0])
    P = paints(craft)
    rng = b.rng
    # the ramp: flagstone rows climbing at the ramp's pitch, a fieldstone kerb either side
    pitch = math.degrees(math.atan2(RAMP_TOP, RAMP_Y1 - RAMP_Y0))
    rows = 9
    run = (RAMP_Y1 - RAMP_Y0) / rows
    for i in range(rows):
        y0 = RAMP_Y0 + i * run
        zc = RAMP_TOP * (y0 + run / 2 - RAMP_Y0) / (RAMP_Y1 - RAMP_Y0)
        with b.at(T(0, y0 + run / 2, zc) @ R("X", pitch)):
            _stone_row(b, P["flag"], -RAMP_HALF + 0.3, RAMP_HALF - 0.3, -run / 2, run / 2, 0.02, 0.14, rng, n=3 + (i % 2))
    b.box(P["stone"], (2 * RAMP_HALF, RAMP_Y1 - RAMP_Y0, 0.4), (0, (RAMP_Y0 + RAMP_Y1) / 2, RAMP_TOP / 2 - 0.25), bevel=0, tint=0.6,
          rot=R("X", pitch))
    for sx in (-1, 1):  # the kerbs: a wedge of fieldstone rising with the ramp
        n = 8
        for i in range(n):
            ya, yc = RAMP_Y0 + i * (RAMP_Y1 - RAMP_Y0) / n, RAMP_Y0 + (i + 1) * (RAMP_Y1 - RAMP_Y0) / n
            top = RAMP_TOP * ((ya + yc) / 2 - RAMP_Y0) / (RAMP_Y1 - RAMP_Y0) + 0.12
            b.box(P["field"], (0.3, yc - ya - 0.03, top), (sx * (RAMP_HALF - 0.15), (ya + yc) / 2, top / 2), bevel=0.03,
                  tint=b.vary(0.82, 1.1))
    # the steps: five stone treads with their risers, between fieldstone cheeks
    for i in range(1, STEP_N + 1):
        y0 = RAMP_Y1 + STEP_TREAD * (i - 1)
        top = RAMP_TOP + STEP_RISE * i
        _stone_row(b, P["cap"], -STEPS_HALF, STEPS_HALF, y0, STEPS_END if i == STEP_N else y0 + STEP_TREAD + 0.03, top, 0.1, rng, n=3)
        b.box(P["stone"], (2 * STEPS_HALF - 0.04, 0.06, top - 0.1), (0, y0 + 0.03, (top - 0.1) / 2), bevel=0, tint=0.75)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * STEPS_HALF, sx * LANDING_HALF))
        _field_wall(b, P, x0, x1, RAMP_Y1, STEPS_END, 0.0, LANDING_Y - 0.05, faces=(-1,))
    # the landing (it runs on under the table and the wall behind it) and its parapets
    _stone_row(b, P["flag"], -LANDING_HALF, LANDING_HALF, STEPS_END, LANDING_END, LANDING_Y, 0.08, rng, n=6)
    for k in range(1, 4):
        y = STEPS_END + k * (LANDING_END - STEPS_END) / 4
        b.box(P["stone"], (2 * LANDING_HALF - 0.1, 0.03, 0.02), (0, y, LANDING_Y + 0.001), bevel=0, tint=0.6)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (LANDING_HALF - 0.35), sx * LANDING_HALF))
        _field_wall(b, P, x0, x1, RAMP_Y1, LANDING_END, 0.0, LANDING_Y + 0.5, course=0.4, stone=0.7)
        b.box(P["stone"], (0.9, LANDING_END - STEPS_END, LANDING_Y), (sx * (LANDING_HALF - 0.45), (STEPS_END + LANDING_END) / 2, LANDING_Y / 2),
              bevel=0, tint=0.6)
    # beyond the table: the steps go on up toward Bramble Row between stone walls (out of reach, decoration)
    up_n, up_rise, up_tread = 6, 0.19, 0.95
    for i in range(up_n):
        y0 = LANDING_END + i * up_tread
        top = LANDING_Y + up_rise * (i + 1)
        _stone_row(b, P["cap"], -STEPS_HALF, STEPS_HALF, y0, y0 + up_tread + 0.02, top, 0.1, rng, n=3)
        b.box(P["stone"], (2 * STEPS_HALF, up_tread, top), (0, y0 + up_tread / 2, top / 2), bevel=0, tint=0.6)
    y_top = LANDING_END + up_n * up_tread
    for sx in (-1, 1):
        x0, x1 = sorted((sx * STEPS_HALF, sx * (STEPS_HALF + 0.5)))
        _field_wall(b, P, x0, x1, LANDING_END, y_top, 0.0, LANDING_Y + up_rise * up_n + 0.35, faces=(-sx,), course=0.42, stone=0.8)
        # grassy banks out to the hedge rows either side of the slot
        x0, x1 = sorted((sx * (STEPS_HALF + 0.5), sx * 3.05))
        b.prism(P["grass"], [(LANDING_END - 0.1, 0.0), (y_top, 0.0), (y_top, LANDING_Y + up_rise * up_n), (LANDING_END - 0.1, LANDING_Y)],
                x1 - x0, T(x1, 0, 0) @ R("Z", 90), tint=b.vary(0.85, 1.05))
    # an invitation: little lanterns on the cheeks, jack-o'-lanterns by the ramp's foot and on the landing
    for sx in (-1, 1):
        _little_lantern(b, craft, P, sx * (STEPS_HALF + 0.45), RAMP_Y1 + 0.35, LANDING_Y - 0.01)
    if not LOD[0]:
        lh.jack(b, craft, -RAMP_HALF + 0.55, RAMP_Y0 + 0.5, 0.06, 0.3, 0, 12)
        lh.jack(b, craft, RAMP_HALF - 0.6, RAMP_Y0 + 0.35, 0.05, 0.24, 2, -18, H(0xF59A23))
        lh.jack(b, craft, LANDING_HALF - 0.8, STEPS_END + 0.4, LANDING_Y, 0.22, 1, -20)
    b.finish("BendSteps")


def build_table(craft):
    b = lh.Builder(141)
    P = paints(craft)
    hw, hd, h = TABLE_HALF_W, TABLE_HALF_D, TABLE_H
    wood, wood_z = P["wood"], P["wood_z"]
    # the trestles and the top
    for sx in (-1, 1):
        x = sx * (hw - 0.25)
        for sy in (-1, 1):
            b.box(wood_z, (0.06, 0.06, h - 0.04), (x, sy * (hd - 0.12), (h - 0.04) / 2), bevel=0.01, rot=R("X", sy * 8))
        b.box(wood, (0.06, 2 * hd - 0.1, 0.06), (x, 0, h * 0.35), bevel=0.01)
    b.box(wood, (2 * hw, 2 * hd, 0.05), (0, 0, h - 0.025), bevel=0.012)
    cloth = craft.striped_cloth(H(0xEE7F2D), H(0xF4E6C8), 0.16, "X")
    b.box(cloth, (2 * hw + 0.06, 2 * hd + 0.04, 0.02), (0, 0, h + 0.01), bevel=0.008, tint=1.0)
    drape = el.scallop_strip(2 * hw + 0.06, 0.32, 9, 0.08, 4)
    b.prism(cloth, drape, 0.015, T(-hw - 0.03, -hd - 0.035, h - 0.3), tint=1.0)
    pr.bunting(b, craft, (-hw + 0.05, -hd - 0.05, h - 0.02), (hw - 0.05, -hd - 0.05, h - 0.02), 0.06, 8, w=0.18, h=0.22, n=10, start=2)
    top = h + 0.02
    paint = P["paint"]
    # the cider keg on its cradle, a brass tap toward the front
    kx = -0.62
    b.box(wood, (0.42, 0.34, 0.08), (kx, 0.02, top + 0.04), bevel=0.01)
    with b.at(T(kx, 0.02, top + 0.27) @ R("Y", 90)):
        b.lathe(P["keg"], [(0.0, -0.26), (0.17, -0.26), (0.205, -0.12), (0.215, 0.0), (0.205, 0.12), (0.17, 0.26), (0.0, 0.26)], 14)
        for zz in (-0.2, -0.07, 0.07, 0.2):
            r = 0.205 if abs(zz) > 0.1 else 0.218
            b.ring(paint, r - 0.005, r + 0.012, 0.03, T(0, 0, zz), segs=14, tint=lc(H(0x3A3440)))
    b.rod(paint, (kx, -0.2, top + 0.2), (kx, -0.27, top + 0.2), 0.016, 6, lc(E["brass"]))
    b.rod(paint, (kx, -0.27, top + 0.2), (kx, -0.27, top + 0.14), 0.012, 6, lc(E["brass"]))
    b.lathe(paint, [(0.0, 0.0), (0.02, 0.0), (0.0, 0.03)], 6, T(kx, -0.27, top + 0.235), tint=lc(E["brass"]))
    # paper cups in a little stack and two set out, a jug, a bowl of apples
    paper = P["paper"]
    cols = (E["orange"], H(0x7A3E6E), E["green"], E["candy"])
    for k in range(4):
        b.lathe(paper, [(0.0, 0.0), (0.03, 0.0), (0.042, 0.095), (0.0, 0.095)], 8, T(-0.25, -0.12, top + k * 0.03),
                tint=lc(cols[k % 4]))
    for k, (cx, cy) in enumerate(((-0.06, -0.2), (0.08, -0.16))):
        b.lathe(paper, [(0.0, 0.0), (0.03, 0.0), (0.042, 0.095), (0.0, 0.095)], 8, T(cx, cy, top), tint=lc(cols[(k + 1) % 4]))
    jug = craft.tinted(H(0xD9C29A), 0.4, 0.15, 6.0)
    b.lathe(jug, [(0.0, 0.0), (0.07, 0.0), (0.09, 0.08), (0.07, 0.2), (0.045, 0.25), (0.055, 0.28), (0.0, 0.28)], 12, T(0.3, 0.08, top))
    b.ring(jug, 0.045, 0.06, 0.02, T(0.39, 0.08, top + 0.15) @ R("X", 90), segs=10)
    bowl = craft.tinted(H(0x6E2F5E), 0.5, 0.15, 6.0)
    b.lathe(bowl, [(0.0, 0.0), (0.09, 0.0), (0.17, 0.07), (0.18, 0.1), (0.0, 0.1)], 14, T(0.72, -0.05, top))
    red = craft.tinted(H(0xB8352E), 0.45, 0.15, 6.0)
    green = craft.tinted(H(0x8DBF3F), 0.45, 0.15, 6.0)
    for k in range(6):
        a = 2 * math.pi * k / 6
        b.lathe(red if k % 3 else green, [(0.0, 0.0), (0.05, 0.012), (0.055, 0.05), (0.025, 0.09), (0.0, 0.085)], 8,
                T(0.72 + math.cos(a) * 0.08, -0.05 + math.sin(a) * 0.08, top + 0.07), tint=b.vary(0.85, 1.1))
    # a lantern on a post at the table's corner, and a crate of apples on the landing beside it
    lx, ly = hw + 0.22, -hd + 0.1
    b.rod(paint, (lx, ly, 0.0), (lx, ly, 1.45), 0.025, 6, lc(E["ink"]))
    b.rod(paint, (lx, ly, 1.42), (lx - 0.22, ly, 1.42), 0.015, 6, lc(E["ink"]))
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "Lamp"
    b.lathe(P["lamp"], [(0.0, -0.11), (0.07, -0.11), (0.085, -0.03), (0.08, 0.06), (0.0, 0.08)], 8, T(lx - 0.22, ly, 1.24))
    b.glow_tag = prev
    b.lathe(paint, [(0.0, 0.0), (0.1, 0.0), (0.03, 0.07), (0.0, 0.08)], 8, T(lx - 0.22, ly, 1.32), tint=lc(E["ink"]))
    b.rod(paint, (lx - 0.22, ly, 1.4), (lx - 0.22, ly, 1.33), 0.006, 4, lc(E["ink"]))
    cx, cy = -hw - 0.35, 0.05
    for sx in (-1, 1):
        b.box(wood, (0.03, 0.42, 0.3), (cx + sx * 0.25, cy, 0.15), bevel=0.006)
    for sy in (-1, 1):
        b.box(wood, (0.5, 0.03, 0.3), (cx, cy + sy * 0.2, 0.15), bevel=0.006)
    for k in range(7):
        a = 2 * math.pi * k / 7
        b.lathe(red if k % 4 else green, [(0.0, 0.0), (0.05, 0.012), (0.055, 0.05), (0.025, 0.09), (0.0, 0.085)], 8,
                T(cx + math.cos(a) * 0.12, cy + math.sin(a) * 0.1, 0.24), tint=b.vary(0.85, 1.1))
    lh.jack(b, craft, 0.25, 0.05, 0.0, 0.2, None, 25, H(0xF59A23))
    b.finish("CiderTable")


def build_skyline(craft):
    """Bramble Row's skyline: four tall narrow houses on a bank, washing lines between them. Far detail only."""
    b = lh.Builder(151)
    P = paints(craft)
    rng = b.rng
    # the bank's fieldstone face down to the lane's ground (2.6 m below), its grassy top
    b.box(P["grass"], (15.0, 6.0, 0.2), (0, 2.6, -0.1), bevel=0, tint=0.9)
    _field_wall(b, P, -7.6, 7.6, -0.6, -0.2, -SKYLINE_BASE, 0.0, cap=True, faces=(-1,), course=0.5, stone=0.9)
    houses = [  # x, width, depth, wall height, roof pitch, body colour, roof colour, accent
        (-5.5, 3.6, 4.0, 6.2, 58.0, H(0x5A4A6E), H(0x2E2A44), E["orange"]),
        (-1.6, 3.4, 4.0, 7.0, 60.0, H(0x4A5E5A), H(0x2B2E40), E["candy"]),
        (2.2, 3.8, 4.0, 6.6, 56.0, H(0x6E5440), H(0x2E2A44), H(0x7A3E6E)),
        (5.9, 3.0, 4.0, 5.8, 60.0, H(0x5E4058), H(0x2B2E40), E["green"]),
    ]
    tops = []
    for i, (x, w, d, wall_h, pitch, body, roof, accent) in enumerate(houses):
        P2 = st.far_paints(craft, body, roof, accent=accent)
        half = w / 2
        with b.at(T(x, 0.0, 0.0)):
            st.plinth(b, P2, -half, half, 0.0, d)
            wins = ((-half * 0.45, 0.9, 0.6, 1.0, False, False), (half * 0.45, 0.9, 0.6, 1.0, False, False),
                    (0.0, 3.2, 0.7, 1.1, False, True), (0.0, 5.0 if wall_h > 6 else 4.4, 0.55, 0.9, False, False))
            front = wins[:3] + ((wins[3],) if wall_h > 6.3 else ())
            ops = [(c - ww / 2, c + ww / 2, z, z + hh) for c, z, ww, hh, *_ in front] + [(-0.57, 0.57, 0.0, 2.1)]
            with b.at(T(0, 0.0, st.PLINTH)):
                st.far_wall(b, P2, w, wall_h, ops)
                for c, z, ww, hh, lit, shut in front:
                    st.far_window(b, P2, c, z, ww, hh, lit, shut)
                st.far_door(b, P2, 0.0)
            for sx in (-1, 1):  # the sides: plain boards, seen edge-on from the lane
                with b.at(T(sx * half, d / 2, st.PLINTH) @ R("Z", sx * 90)):
                    st.far_wall(b, P2, d, wall_h, (), boards=False, base=False, frieze=False)
            st.corner_boards(b, P2, [(-half, 0.0, -1, -1), (half, 0.0, 1, -1)], st.PLINTH, wall_h)
            eave = st.PLINTH + wall_h
            rise = half * math.tan(math.radians(pitch))
            with b.at(T(0, 0, eave)):
                st.far_gable(b, P2, [(-half, 0.0), (half, 0.0), (0.0, rise)])
                b.box(P2["trim_x"], (w + 0.1, 0.08, 0.16), (0, -0.04, 0.02), bevel=0)
            ridge = st.gable_roof_y(b, P2, half, d, eave, pitch, over=0.3)
            st.chimney(b, P2, half * 0.4 * (1 if i % 2 else -1), d * 0.6, ridge - 1.4, ridge + 0.9, size=0.5, lean=1.5 * (1 - 2 * (i % 2)))
        tops.append((x, half, eave))
    # washing lines from house to house under the eaves, paper washing pegged on
    cloth = ((E["orange"], "shirt"), (H(0x7A3E6E), "sock"), (E["candy"], "towel"), (E["green"], "shirt"), (H(0xC9442E), "sock"),
             (E["bone"], "towel"), (H(0x5B3A7A), "shirt"))
    k = 0
    for (xa, ha, ea), (xb, hb, eb) in zip(tops, tops[1:]):
        # from window to window across the two fronts, between the upper storey's windows and the ground floor's
        p0 = Vector((xa + ha * 0.45, -0.3, 2.75))
        p1 = Vector((xb - hb * 0.45, -0.3, 2.95))
        pts = el.catenary(tuple(p0), tuple(p1), 0.3, 8)
        for a, c in zip(pts, pts[1:]):
            b.rod(P["paint"], a, c, 0.008, 3, lc(E["bone_dim"]))
        for t in (0.25, 0.55, 0.8):
            pos = Vector(p0).lerp(Vector(p1), t) - Vector((0, 0, 0.3 * 4 * t * (1 - t)))
            rgb, kind = cloth[k % len(cloth)]
            k += 1
            if kind == "shirt":
                outline = [(-0.22, 0.0), (0.22, 0.0), (0.3, -0.1), (0.2, -0.18), (0.17, -0.5), (-0.17, -0.5), (-0.2, -0.18), (-0.3, -0.1)]
            elif kind == "sock":
                outline = [(-0.05, 0.0), (0.05, 0.0), (0.05, -0.24), (0.13, -0.3), (0.12, -0.36), (-0.04, -0.36), (-0.05, -0.3)]
            else:
                outline = [(-0.24, 0.0), (0.24, 0.0), (0.24, -0.42), (-0.24, -0.42)]
            outline = [(x * 1.7, z * 1.7) for x, z in outline]  # big enough to read from the lane
            b.paper(P["paper"], outline, T(*pos) @ R("Z", rng.uniform(-6, 6)), lc(rgb), fold=0.05, curl=0.12, cuts=0)
            for s in (-1, 1):
                b.box(P["paint"], (0.03, 0.03, 0.1), (pos.x + s * 0.2, pos.y - 0.01, pos.z + 0.01), bevel=0, tint=lc(H(0xB98A5A)))
    b.finish("BrambleRowSkyline")


def models(Model, atlas):
    """The bend's models for env_export_west.py."""
    return [
        Model("BendSteps", atlas, build_steps, 0.9, min_size=0.02),
        Model("CiderTable", atlas, build_table, 1.6, min_size=0.01, glow="Lamp"),
        Model("BrambleRowSkyline", atlas, build_skyline, 0.25, min_size=0.04, ground=False),
    ]
