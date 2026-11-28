"""Pip's family house behind the arrival porch (docs/living-street.md "Pip's house"; art bible §5; living-street §3.4
rule 6 and §8). The family has just moved in: a one-and-a-half-storey clay-red clapboard cottage under one big
side-gabled roof, bone trim, witch-green shutters and front door, a porch roof with a striped valance, warm light in every
front window and moving boxes stacked in them (no curtains up yet), a lantern by the door and a stack of flattened
boxes tied with string by the wall. Welcoming, never spooky.

It stands behind and around the shipped arrival porch, which it does NOT rebuild (the porch kit deck, steps, rails,
crate, candy bowl, lantern hook and moving boxes stay where `EnvironmentLayout.Street` puts them): the house brings
the back half of the porch, a deck at the kit's 0.6 m from the kit deck's back edge to the front door, with the kit's
rails continued along both sides to the wall, and a planted bed either side closing the gap to the boundary hedges.

Reserved looks (§3.4 rule 6): no round window and no attic window at all (side gables, no dormer; the gables carry
only a louvred vent), nothing in cloth silver or lavender, no owl, fox, moth, moon, star, bell or bat motif. Lit
parts stay at the street's levels (`RoomCard_Glow` 1.2 for the windows, the door's panes and the door lantern;
`Face_Glow` 1.8 for the jack-o'-lantern), far under the owl house's attic window.

Placement (Unity, `PipHouseArt`): origin at (0, 0, -21.8), yaw 180, so the front faces the plaza (+Z). In this
builder's frame (x across, front toward -Y, z up) a world point is (x, z) = (-bx, -21.8 - by): the front wall's face
is at by = -3.5 (world z = -18.3), the deck's front edge at by = -6.8 (world z = -15.0, the kit deck's back edge).
The opening's cameras stay outside the house (Core `PipHouseArt.Contains`, tested): the roof is a single storey
plus a 40 degree roof so the opening's crane shot passes over it, and the porch roof ends 0.7 m short of the play
camera behind Pip, its valance above that camera's view.

`lod=1` (lane_houses.LOD) builds the far mesh: broad boards and shingle tabs, no small dressing; the lit parts are
shared with LOD0.
"""
import math

from mathutils import Vector

import env_lib as el
import lane_houses as lh
import owl_house as oh
import porch_kit as pk
import props as pr
import street as st
from env_lib import E, H, R, T, lc, shade

MODEL = "PipHouse"
PLACE_Z = -21.8  # Unity z of the origin; yaw 180

FLOOR = pk.FLOOR  # 0.6: the arrival porch's deck, and the house's ground floor
X0, X1 = -5.0, 5.0
FRONT, BACK = -3.5, 3.5
WALL_H = 3.0
EAVE = FLOOR + WALL_H
PITCH = 40.0
OVER = 0.35  # eave overhang at the back
OVER_FRONT = 0.2  # at the front, where the porch roof tucks under it
RAKE = 0.3  # gable overhang
DECK_FRONT = -6.8  # world z -15.0
DECK_HALF = 2.0
RAIL_X = 1.95
DOOR_X = 0.0
WIN_X = 2.75  # the front windows, clear of the porch roof's ends
# the porch roof over the back of the porch: from under the eave to the posts at world z -16.62; its valance stays
# above the play camera's view (C01Cutscenes.PorchPlayView, 0.7 m behind its edge) and every cutscene eye
PORCH_PITCH = 9.0
PORCH_WALL_Z = 3.15
PORCH_FRONT = -5.3  # world z -16.5
POST_Y = -5.18  # world z -16.62
PORCH_HALF = 2.2
VALANCE = 0.2  # the scallops' depth below the porch roof's front edge
BED_X = (2.04, 2.98)  # the planted beds between the rails and the boundary hedges (|x|)
BED_Y0 = -4.75  # world z -17.05: the hedges' front
CHIMNEY_X = 3.0  # world x -3: clear of the opening's crane shot (world x 0.6 .. 1.2)

BODY = H(0xB4644C)  # clay red
ROOF = H(0x3E3058)
DOOR = H(0x5E9A3C)  # witch green, toned for a door
SHUTTER = H(0x4E8A3A)
KRAFT = {"front": (0.86, 0.62, 0.34), "top": (0.95, 0.74, 0.44), "side": (0.6, 0.38, 0.19), "tape": (0.97, 0.87, 0.62),
         "line": (0.36, 0.2, 0.11)}


def lod():
    return lh.lod()


def world(bx, by):
    """Unity (x, z) of a builder point."""
    return -bx, PLACE_Z - by


# --- the moving boxes, painted on the lit room cards -------------------------------------------------------------

def _poly_box(cut, x0, z0, w, h, d, flaps=False, tape=True):
    """A cardboard box seen from the front, a little from above and to the right: an ink outline layer, the front,
    the top and the side, the tape across the top and down the front."""
    k = d * 0.55
    out = [(x0 - 0.012, z0 - 0.012), (x0 + w + 0.012, z0 - 0.012), (x0 + w + k + 0.012, z0 + k * 0.6),
           (x0 + w + k + 0.012, z0 + h + k * 0.6 + 0.012), (x0 + k - 0.012, z0 + h + k * 0.6 + 0.012), (x0 - 0.012, z0 + h + 0.012)]
    cut(out, oh.ROOM["dark"])
    cut([(x0, z0), (x0 + w, z0), (x0 + w, z0 + h), (x0, z0 + h)], KRAFT["front"])
    cut([(x0, z0 + h), (x0 + w, z0 + h), (x0 + w + k, z0 + h + k * 0.6), (x0 + k, z0 + h + k * 0.6)], KRAFT["top"])
    cut([(x0 + w, z0), (x0 + w + k, z0 + k * 0.6), (x0 + w + k, z0 + h + k * 0.6), (x0 + w, z0 + h)], KRAFT["side"])
    if tape:
        t = min(w, h) * 0.09
        cx = x0 + w / 2
        cut([(cx - t, z0 + h * 0.55), (cx + t, z0 + h * 0.55), (cx + t, z0 + h), (cx - t, z0 + h)], KRAFT["tape"])
        cut([(cx - t, z0 + h), (cx + t, z0 + h), (cx + t + k, z0 + h + k * 0.6), (cx - t + k, z0 + h + k * 0.6)], KRAFT["tape"])
    # the flap line and a hand-drawn arrow (no words: "this way up")
    cut([(x0, z0 + h * 0.9), (x0 + w, z0 + h * 0.9), (x0 + w, z0 + h * 0.92), (x0, z0 + h * 0.92)], KRAFT["line"])
    ax, az = x0 + w * 0.22, z0 + h * 0.22
    s = min(w, h) * 0.12
    cut([(ax - s * 0.25, az), (ax + s * 0.25, az), (ax + s * 0.25, az + s), (ax + s * 0.6, az + s), (ax, az + s * 1.6), (ax - s * 0.6, az + s),
         (ax - s * 0.25, az + s)], KRAFT["line"])
    if flaps:  # an open box: the four flaps stand up
        for fx0, fx1, lean in ((x0, x0 + w * 0.5, -1), (x0 + w * 0.5, x0 + w, 1)):
            cut([(fx0, z0 + h), (fx1, z0 + h), (fx1 + lean * w * 0.12 + (k if lean > 0 else 0), z0 + h + h * 0.32),
                 (fx0 + lean * w * 0.12 + (k * 0.3 if lean > 0 else 0), z0 + h + h * 0.36)], KRAFT["side"] if lean < 0 else KRAFT["top"])


def boxes_card(b, craft, w, h, M, kind="boxes", flip=1):
    """A lit room with the family's moving boxes in it (no curtains up yet): local XZ plane seen from -Y, origin at
    the bottom centre (as `owl_house.room_card`). `kind` "boxes": a stack of three and an open one with a lampshade
    in it under the bare bulb; "boxes2": a rolled rug leaning on a stack, a potted plant on top, a floor lamp."""
    cut0 = oh._card(b, craft, "RoomCard")
    hw = w / 2
    R_ = oh.ROOM

    def cut(outline, rgb):
        cut0([(flip * x, z) for x, z in outline], rgb, M)

    cut(oh._rect(-hw, hw, 0, h), R_["wall"])
    cut(oh._rect(-hw, hw, 0, h * 0.2), R_["floor"])
    cut(oh._rect(-hw, hw, h * 0.2, h * 0.22), R_["dark"])
    if kind == "boxes":
        # the bare bulb on its cord: the family has not unpacked the lampshade yet (it is in the open box)
        cut(oh._round(0.18 * w, h * 0.78, 0.32 * w, 0.17 * h), R_["halo"])
        cut(oh._rect(0.17 * w, 0.19 * w, h * 0.8, h), R_["dark"])
        cut(oh._round(0.18 * w, h * 0.78, 0.05 * w, 0.045 * h), R_["lamp"])
        _poly_box(cut, -0.44 * w, 0.08 * h, 0.4 * w, 0.3 * h, 0.12 * w)
        _poly_box(cut, -0.4 * w, 0.38 * h + 0.04 * w, 0.3 * w, 0.22 * h, 0.1 * w)
        _poly_box(cut, -0.36 * w, 0.6 * h + 0.07 * w, 0.2 * w, 0.14 * h, 0.08 * w, tape=False)
        _poly_box(cut, 0.05 * w, 0.08 * h, 0.34 * w, 0.24 * h, 0.12 * w, flaps=True, tape=False)
        # the lampshade sticking out of the open box (plum, with a candy band)
        sx, sz = 0.22 * w, 0.32 * h + 0.02 * w
        cut([(sx - 0.09 * w, sz), (sx + 0.09 * w, sz), (sx + 0.055 * w, sz + 0.13 * h), (sx - 0.055 * w, sz + 0.13 * h)], (0.5, 0.24, 0.42))
        cut([(sx - 0.083 * w, sz + 0.02 * h), (sx + 0.083 * w, sz + 0.02 * h), (sx + 0.078 * w, sz + 0.04 * h), (sx - 0.078 * w, sz + 0.04 * h)],
            (0.95, 0.8, 0.4))
        return
    # boxes2: a floor lamp with its shade on, a stack, a rolled rug leaning, a potted plant
    cut(oh._round(-0.3 * w, h * 0.66, 0.26 * w, 0.2 * h), R_["halo"])
    cut(oh._rect(-0.31 * w, -0.29 * w, 0.2 * h, 0.6 * h), R_["dark"])
    cut([(-0.4 * w, 0.6 * h), (-0.2 * w, 0.6 * h), (-0.25 * w, 0.74 * h), (-0.35 * w, 0.74 * h)], R_["lamp"])
    _poly_box(cut, -0.08 * w, 0.08 * h, 0.4 * w, 0.28 * h, 0.12 * w)
    _poly_box(cut, -0.02 * w, 0.36 * h + 0.04 * w, 0.3 * w, 0.2 * h, 0.1 * w)
    # the rolled rug leaning on the stack: orange and plum stripes
    rug = [(-0.2 * w, 0.08 * h), (-0.1 * w, 0.08 * h), (0.02 * w, 0.66 * h), (-0.08 * w, 0.68 * h)]
    cut([(x - 0.01, z - 0.01) for x, z in rug], R_["dark"])
    cut(rug, (0.85, 0.42, 0.16))
    for t in (0.25, 0.5, 0.75):
        za, zb = 0.08 * h + t * 0.58 * h, 0.08 * h + (t + 0.07) * 0.58 * h
        xa, xb = -0.2 * w + t * 0.12 * w, -0.2 * w + (t + 0.07) * 0.12 * w
        cut([(xa, za), (xa + 0.1 * w, za), (xb + 0.1 * w, zb), (xb, zb)], (0.45, 0.2, 0.38))
    # the potted plant on top of the stack
    px, pz = 0.13 * w, 0.56 * h + 0.06 * w
    cut([(px - 0.06 * w, pz), (px + 0.06 * w, pz), (px + 0.075 * w, pz + 0.08 * h), (px - 0.075 * w, pz + 0.08 * h)], (0.72, 0.34, 0.2))
    for a in (-50, -20, 10, 40, 70):
        r = math.radians(a + 90)
        tip = (px + math.cos(r) * 0.12 * w, pz + 0.08 * h + math.sin(r) * 0.12 * h)
        cut([(px - 0.012 * w, pz + 0.08 * h), (px + 0.012 * w, pz + 0.08 * h), tip], (0.33, 0.52, 0.24))


# --- pieces -------------------------------------------------------------------------------------------------------

def win(b, craft, P, cx, z0, w, h, kind=None, shutters=True, flip=1):
    """A sash window on the wall plane (x along the wall, z above the floor): lit ones show a moving-boxes room or a
    plain warm room on `RoomCard_Glow` (shared by both levels of detail)."""
    if lod():
        st.far_window(b, P, cx, z0, w, h, bool(kind), shutters)
        return
    pk.window(b, P, cx, z0, w, h, shutters)
    if kind in ("boxes", "boxes2"):
        boxes_card(b, craft, w, h, T(cx, -0.0102, z0), kind, flip)
    elif kind:
        oh.room_card(b, craft, w, h, T(cx, -0.0102, z0), kind, flip)


def walls(b, craft, P):
    """Four clapboard walls on a fieldstone plinth up to the floor."""
    lh.plinth(b, P, X0, X1, FRONT, BACK)
    ops_front = [(DOOR_X - lh.OPEN_W / 2 - 0.02, DOOR_X + lh.OPEN_W / 2 + 0.02, 0.0, lh.OPEN_H + 0.02)]
    fronts = [dict(x=WIN_X, z=0.75, w=1.35, h=1.5, kind="boxes", flip=-1), dict(x=-WIN_X, z=0.75, w=1.35, h=1.5, kind="boxes2")]
    sides = {"left": [dict(x=0.2, z=0.8, w=0.95, h=1.35, kind="window")],  # world east (+x): seen from the lane's gap
             "right": [dict(x=-0.2, z=0.8, w=0.95, h=1.35, kind="boxes", flip=1)]}
    for wn in fronts:
        ops_front.append((wn["x"] - wn["w"] / 2, wn["x"] + wn["w"] / 2, wn["z"], wn["z"] + wn["h"]))
    with b.at(T(0, FRONT, FLOOR)):
        lh.wall(b, P, X1 - X0, WALL_H, ops_front)
        for wn in fronts:
            win(b, craft, P, wn["x"], wn["z"], wn["w"], wn["h"], wn["kind"], True, wn.get("flip", 1))
    for name, M in (("left", T(X0, 0, FLOOR) @ R("Z", -90)), ("right", T(X1, 0, FLOOR) @ R("Z", 90))):
        wins = sides[name]
        with b.at(M):
            lh.wall(b, P, BACK - FRONT, WALL_H, [(w["x"] - w["w"] / 2, w["x"] + w["w"] / 2, w["z"], w["z"] + w["h"]) for w in wins])
            for wn in wins:
                win(b, craft, P, wn["x"], wn["z"], wn["w"], wn["h"], wn["kind"], True, wn.get("flip", 1))
    with b.at(T(0, BACK, FLOOR) @ R("Z", 180)):
        lh.wall(b, P, X1 - X0, WALL_H, [(-0.5, 0.5, 0.8, 2.0)])
        win(b, craft, P, 0.0, 0.8, 1.0, 1.2, None, False)
    for x, y, rz in ((X0, FRONT, 0), (X1, FRONT, 90), (X1, BACK, 180), (X0, BACK, 270)):
        lh.corner(b, P, x, y, rz, WALL_H)


def roof(b, P):
    """One big side-gabled roof: two shingle planes, a ridge roll, clapboard gables with a louvred vent (no window:
    no attic window of any kind), scalloped bargeboards and the chimney."""
    tan = math.tan(math.radians(PITCH))
    hd = (BACK - FRONT) / 2
    rise = hd * tan
    ridge = EAVE + rise
    length = (hd + OVER) / math.cos(math.radians(PITCH))
    width = X1 - X0 + 2 * RAKE
    lh.shingle_panel(b, P, width, (hd + OVER_FRONT) / math.cos(math.radians(PITCH)), PITCH, T(0, FRONT - OVER_FRONT, EAVE - OVER_FRONT * tan))
    level = lh.LOD[0]
    lh.LOD[0] = 1  # the back slope faces away from the street: broad tabs (seen only from far and above)
    try:
        lh.shingle_panel(b, P, width, length, PITCH, T(0, BACK + OVER, EAVE - OVER * tan) @ R("Z", 180))
    finally:
        lh.LOD[0] = level
    b.box(P["trim_x"], (X1 - X0 + 0.14, 0.09, 0.14), (0, FRONT - 0.045, EAVE - 0.05), bevel=0 if lod() else 0.014)
    b.cyl(P["trim_y"], 0.1, width + 0.08, T(0, 0, ridge + 0.04) @ R("Y", 90), segments=6 if lod() else 8)
    for sx in (-1, 1):
        with b.at(T(sx * X1, 0, EAVE) @ R("Z", sx * 90)):
            lh.gable(b, P, hd, rise)
            # a louvred vent (slats over dark, a triangle: never a window)
            vz = rise * 0.42
            vent = [(-0.42, vz), (0.42, vz), (0.0, vz + 0.56)]
            b.prism(P["ink"], vent, 0.03, T(0, -0.035, 0), tint=1.0)
            b.prism(P["trim_x"], [(-0.52, vz - 0.07), (0.52, vz - 0.07), (0.0, vz + 0.66)], 0.03, T(0, -0.02, 0), tint=1.0)
            if not lod():
                for i in range(4):
                    zz = vz + 0.08 + i * 0.11
                    half = 0.42 * (1 - (zz - vz) / 0.56) - 0.04
                    b.box(P["trim_x"], (2 * half, 0.02, 0.05), (0, -0.05, zz), bevel=0, rot=R("X", 30))
        for sy in (-1, 1):  # bargeboards along both rakes of each gable
            over = OVER if sy > 0 else OVER_FRONT
            rake = (hd + over) / math.cos(math.radians(PITCH))
            b.box(P["trim_x"], (0.08, rake + 0.06, 0.22), (sx * (X1 + RAKE), sy * (hd + over) / 2, EAVE + rise / 2 - 0.06 - over * tan / 2),
                  bevel=0 if lod() else 0.014, rot=R("X", -sy * PITCH))
    # the chimney on the back slope, left of the crane shot's path
    lh.chimney(b, P, CHIMNEY_X, 0.65, EAVE + 0.4, ridge + 1.0, size=0.7, lean=-1.5)
    return ridge


def deck(b, craft, P):
    """The back half of the porch: the kit's boards from the kit deck's back edge to the front door, the kit's rails
    continued along both sides, a slatted skirt, posts at the wall."""
    y0, y1 = DECK_FRONT, FRONT
    depth = y1 - y0
    n = round(2 * DECK_HALF / 0.2)
    w = 2 * DECK_HALF / n
    for i in range(n):
        x = -DECK_HALF + (i + 0.5) * w
        b.box(P["deck"], (w - 0.008, depth, 0.05), (x, (y0 + y1) / 2, FLOOR - 0.025), bevel=0, drop=("-z",),
              tint=b.vary(0.86, 1.1))
    # a threshold board where the kit deck ends and the house's begins (a seam that looks meant)
    b.box(P["deck_x"], (2 * DECK_HALF - 0.04, 0.12, 0.025), (0, y0 + 0.04, FLOOR + 0.0115), bevel=0 if lod() else 0.008, drop=("-z",),
          tint=0.72)
    b.box(P["back"], (2 * DECK_HALF - 0.04, depth, 0.1), (0, (y0 + y1) / 2, FLOOR - 0.1), bevel=0, drop=("+z",))
    for sx in (-1, 1):
        with b.at(T(sx * (DECK_HALF - 0.05), (y0 + y1) / 2, 0) @ R("Z", sx * 90)):
            b.box(P["trim_x"], (depth, 0.06, 0.14), (0, -0.02, FLOOR - 0.12), bevel=0 if lod() else 0.012)
            if lod():
                b.box(P["wall_v"], (depth, 0.03, FLOOR - 0.2), (0, 0.0, (FLOOR - 0.2) / 2 + 0.01), bevel=0, tint=0.8, drop=("+y",))
            else:
                m = round(depth / 0.16)
                for k in range(m):
                    x = -depth / 2 + (k + 0.5) * depth / m
                    b.box(P["wall_v"], (0.1, 0.025, FLOOR - 0.2), (x, 0.0, (FLOOR - 0.2) / 2 + 0.01), drop=("+y", "-z", "+z"))
    # the rails: from the kit rail's back post (world z -14.96) to the porch roof's posts and on to posts at the wall
    posts = [POST_Y, FRONT - 0.1]
    stops = [-6.84] + posts
    for sx in (-1, 1):
        x = sx * RAIL_X
        for a, c in zip(stops, stops[1:]):
            length = c - a - 0.2
            with b.at(T(x, (a + c) / 2, FLOOR) @ R("Z", 90)):
                if lod():
                    b.box(P["trim_x"], (length, 0.1, 0.06), (0, 0, 0.8), bevel=0)
                    b.box(P["trim_x"], (length, 0.07, 0.06), (0, 0, 0.13), bevel=0)
                    b.box(P["trim_z"], (length, 0.03, 0.6), (0, 0, 0.45), bevel=0, tint=0.85)
                else:
                    pk.rail(b, P, length)
        with b.at(T(x, posts[1], FLOOR)):
            if lod():
                b.box(P["trim_z"], (0.18, 0.18, 1.0), (0, 0, 0.5), bevel=0)
            else:
                pk.post(b, P, 1.0, ())


def door(b, craft, P):
    """The front door (closed, part of the house): witch-green, four lit panes over two raised panels, a brass knob
    and letter plate, a paper jack-o'-lantern a child cut out and taped on; the casing, a lit transom, the mat."""
    hw = lh.OPEN_W / 2
    bev = 0 if lod() else 0.016
    with b.at(T(DOOR_X, FRONT, FLOOR)):
        # casing and head
        for sx in (-1, 1):
            b.box(P["trim_z"], (0.13, 0.11, lh.OPEN_H + 0.12), (sx * (hw + 0.075), -0.045, (lh.OPEN_H + 0.12) / 2), bevel=bev)
        b.box(P["trim_x"], (lh.OPEN_W + 0.44, 0.13, 0.12), (0, -0.05, lh.OPEN_H + 0.12), bevel=bev)
        b.box(P["trim_x"], (lh.OPEN_W + 0.52, 0.17, 0.05), (0, -0.06, lh.OPEN_H + 0.2), bevel=bev * 0.7, tint=1.06)
        b.box(P["trim_x"], (lh.OPEN_W + 0.16, 0.24, 0.05), (0, -0.06, -0.02), bevel=bev * 0.6, tint=0.9)  # threshold
        # the leaf
        dz0, dz1 = 0.0, lh.OPEN_H
        b.box(P["door"], (lh.OPEN_W, 0.05, dz1 - dz0), (0, 0.0, (dz0 + dz1) / 2), bevel=0, tint=0.95, drop=("+y",))
        if lod():
            b.box(P["door"], (0.32, 0.03, 0.62), (-0.2, -0.035, 0.45), bevel=0, tint=1.12, drop=("+y",))
            b.box(P["door"], (0.32, 0.03, 0.62), (0.2, -0.035, 0.45), bevel=0, tint=1.12, drop=("+y",))
        else:
            for x in (-hw + 0.07, hw - 0.07):
                b.box(P["door"], (0.13, 0.03, dz1 - 0.04), (x, -0.035, dz1 / 2), bevel=0.01)
            for z, h in ((0.1, 0.18), (0.98, 0.14), (dz1 - 0.08, 0.14)):
                b.box(P["door_x"], (lh.OPEN_W - 0.26, 0.03, h), (0, -0.035, z), bevel=0.01)
            b.box(P["door"], (0.1, 0.03, 0.78), (0, -0.035, 0.6), bevel=0.01)
            for px in (-0.2, 0.2):
                b.box(P["door"], (0.28, 0.025, 0.66), (px, -0.042, 0.56), bevel=0.02, tint=1.08)
            b.lathe(P["paint"], [(0.0, 0.0), (0.024, 0.0), (0.018, 0.03), (0.04, 0.055), (0.035, 0.085), (0.0, 0.095)], 10,
                    T(hw - 0.12, -0.05, 0.98) @ R("X", 90), tint=lc(E["brass"]))
            b.box(P["paint"], (0.07, 0.012, 0.16), (hw - 0.12, -0.05, 0.98), bevel=0.005, tint=lc(E["brass"]))
            b.box(P["paint"], (0.32, 0.012, 0.07), (0, -0.052, 0.86), bevel=0.005, tint=lc(E["brass"]))  # letter plate
            for z in (0.25, 1.05, 1.85):
                b.box(P["paint"], (0.05, 0.02, 0.1), (-hw + 0.02, -0.03, z), bevel=0.004, tint=lc(E["ink"]))
            # a paper jack-o'-lantern taped on below the panes (a child's cut-out, its face cut through)
            paper = craft.paper_white()
            pumpkin = [(0.16 * math.cos(math.radians(a)) * (1.0 + 0.06 * math.cos(math.radians(4 * a))),
                        0.13 * math.sin(math.radians(a)) + 0.13) for a in range(0, 360, 20)]
            b.paper(paper, pumpkin, T(0.0, -0.06, 1.0) @ R("Y", 4), lc(E["orange"]), fold=0.02, curl=0.04, cuts=0)
            b.paper(paper, [(-0.02, 0.25), (0.02, 0.25), (0.035, 0.31), (-0.005, 0.3)], T(0.0, -0.062, 1.0), lc(H(0x4E7A3A)), fold=0.0, curl=0.0, cuts=0)
            for s in (-1, 1):
                b.paper(paper, [(s * 0.035, 0.15), (s * 0.085, 0.15), (s * 0.06, 0.2)], T(0, -0.064, 1.0), lc(E["ink"]), fold=0.0, curl=0.0, cuts=0)
            b.paper(paper, [(-0.08, 0.07), (0.08, 0.07), (0.06, 0.1), (0.03, 0.08), (0.0, 0.1), (-0.03, 0.08), (-0.06, 0.1)],
                    T(0, -0.064, 1.0), lc(E["ink"]), fold=0.0, curl=0.0, cuts=0)
            for s in (-1, 1):
                b.box(P["paint"], (0.06, 0.004, 0.02), (s * 0.13, -0.066, 1.27), bevel=0, tint=lc(H(0xE9DCC4)))
        # four lit panes in the leaf's top: warm hall light
        cut = oh._card(b, craft, "RoomCard")
        pz0, pz1 = 1.32, 1.96
        cut(oh._rect(-0.38, 0.38, pz0, pz1), (0.9, 0.64, 0.32), T(0, -0.03, 0))
        if not lod():
            for x in (0.0,):
                b.box(P["door"], (0.04, 0.03, pz1 - pz0), (x, -0.045, (pz0 + pz1) / 2), bevel=0.004)
            b.box(P["door_x"], (0.76, 0.03, 0.04), (0, -0.045, (pz0 + pz1) / 2), bevel=0.004)
            mat = craft.striped_cloth(H(0xEE7F2D), H(0x5E3A6E), 0.1, "X")
            b.box(mat, (1.0, 0.6, 0.02), (0, -0.45, 0.01), bevel=0, drop=("-z",), tint=1.0)  # the mat


def porch_roof(b, craft, P):
    """A shallow porch roof over the back of the porch, tucked under the house's eave: shingles on a deck, a beam on
    two porch posts with fretwork brackets (the posts the side rails run into) and an orange-and-plum striped scalloped
    valance along its front."""
    tan = math.tan(math.radians(PORCH_PITCH))
    run = FRONT - PORCH_FRONT
    zf = PORCH_WALL_Z - run * tan
    length = run / math.cos(math.radians(PORCH_PITCH))
    lh.shingle_panel(b, P, 2 * PORCH_HALF, length + 0.02, PORCH_PITCH, T(0, PORCH_FRONT, zf))
    beam_top = zf - 0.03
    b.box(P["trim_x"], (2 * PORCH_HALF - 0.1, 0.16, 0.16), (0, POST_Y, beam_top - 0.08), bevel=0 if lod() else 0.016)
    for sx in (-1, 1):  # the roof's open ends: a board under each edge back to the wall
        b.box(P["trim_y"], (0.08, run, 0.12), (sx * (PORCH_HALF - 0.08), (FRONT + PORCH_FRONT) / 2, (PORCH_WALL_Z + zf) / 2 - 0.08),
              bevel=0 if lod() else 0.012, rot=R("X", PORCH_PITCH))
        with b.at(T(sx * RAIL_X, POST_Y, FLOOR)):
            height = beam_top - 0.16 - FLOOR
            if lod():
                b.box(P["trim_z"], (0.18, 0.18, height), (0, 0, height / 2), bevel=0)
            else:
                pk.post(b, P, height, (-sx,))
    b.box(P["trim_x"], (2 * PORCH_HALF, 0.08, 0.1), (0, FRONT - 0.04, PORCH_WALL_Z - 0.12), bevel=0 if lod() else 0.012)
    stripe = craft.striped_cloth(H(0xEE7F2D), H(0x6E2F5E), 0.25, "X")
    if lod():
        b.box(stripe, (2 * PORCH_HALF, 0.02, VALANCE * 0.8), (0, PORCH_FRONT - 0.03, zf - 0.03 - VALANCE * 0.4), bevel=0, tint=1.0)
    else:
        val = el.scallop_strip(2 * PORCH_HALF, VALANCE - 0.07, 11, 0.07, 5)
        b.prism(stripe, val, 0.02, T(-PORCH_HALF, PORCH_FRONT - 0.04, zf - 0.03), tint=1.0)
    return zf


def lantern(b, craft, P, x, z):
    """The door lantern: a square iron lantern on a wall bracket, its glass on `RoomCard_Glow` (one draw call with
    the windows; the street's lit-room level, under the lamps')."""
    glass = craft.glow(H(0xFFC27A), 1.0)
    y = FRONT - 0.14
    rr, hh = 0.1, 0.28
    prev = getattr(b, "glow_tag", None)
    b.glow_tag = "RoomCard"
    b.lathe(glass, [(0.0, -hh / 2), (rr * 0.9, -hh / 2), (rr, -hh * 0.2), (rr, hh * 0.35), (rr * 0.85, hh / 2), (0.0, hh / 2)], 4,
            T(x, y, z) @ R("Z", 45))
    b.glow_tag = prev
    ink = lc(E["ink"])
    paint = P["paint"]
    if not lod():
        for i in range(4):
            a = math.radians(45 + 90 * i + 45)
            p = Vector((x + math.cos(a) * rr * 1.02, y + math.sin(a) * rr * 1.02, z))
            b.rod(paint, p + Vector((0, 0, -hh / 2)), p + Vector((0, 0, hh / 2)), 0.008, 4, ink)
    b.lathe(paint, [(0.0, -hh / 2 - 0.05), (rr * 0.7, -hh / 2 - 0.05), (rr * 1.05, -hh / 2 - 0.01), (rr * 1.05, -hh / 2 + 0.005), (0.0, -hh / 2 + 0.005)],
            4, T(x, y, z) @ R("Z", 45), tint=ink)
    b.lathe(paint, [(0.0, hh / 2 - 0.005), (rr * 1.15, hh / 2 - 0.005), (rr * 1.15, hh / 2 + 0.02), (rr * 0.5, hh / 2 + 0.1), (0.07, hh / 2 + 0.12),
                    (0.0, hh / 2 + 0.13)], 4, T(x, y, z) @ R("Z", 45), tint=lc(E["orange"]))
    b.box(paint, (0.12, 0.02, 0.26), (x, FRONT - 0.01, z + 0.05), bevel=0 if lod() else 0.006, tint=ink)
    b.rod(paint, (x, FRONT - 0.02, z + hh / 2 + 0.16), (x, y, z + hh / 2 + 0.16), 0.012, 6, ink)


def flat_boxes(b, craft, P, x, y):
    """Flattened moving boxes tied with string, leaning on the wall beside the door (the family's unpacking)."""
    kraft = craft.timber(H(0xC08A52), "Z", wear=0.05, bare=H(0x9A6A3A), rough=0.9)
    string = lc(H(0xE9DCC4))
    with b.at(T(x, y, FLOOR) @ R("X", -9)):
        for i, (w, h, dx) in enumerate(((0.92, 1.02, 0.0), (0.82, 0.9, 0.06), (1.0, 0.82, -0.05), (0.7, 0.72, 0.1))):
            b.box(kraft, (w, 0.03, h), (dx, -0.04 * i - 0.02, h / 2), bevel=0 if lod() else 0.006, tint=b.vary(0.85, 1.08))
            if not lod():
                b.box(P["paint"], (w - 0.06, 0.004, 0.05), (dx, -0.04 * i - 0.037, h * 0.55), bevel=0, tint=lc(KRAFT["tape"]))
        if not lod():  # the string: one turn round the bundle, tied in a bow on the front
            b.box(P["paint"], (0.94, 0.2, 0.014), (0.0, -0.08, 0.5), bevel=0, tint=string, drop=("+y",))
            b.box(P["paint"], (0.014, 0.2, 0.74), (0.12, -0.08, 0.37), bevel=0, tint=string, drop=("+y",))
            for s in (-1, 1):
                b.prism(P["paint"], [(0.0, 0.0), (s * 0.07, 0.04), (s * 0.07, -0.04)], 0.01, T(0.12, -0.19, 0.5), tint=string)


def bed(b, craft, P, sx):
    """A planted bed between the rail and the boundary hedge: a plank border, dark soil, two pumpkins and felt
    asters (closes the gap, never reads as a step: 0.32 m)."""
    x0, x1 = sx * BED_X[0], sx * BED_X[1]
    xa, xb = min(x0, x1), max(x0, x1)
    y0, y1 = BED_Y0, FRONT - 0.02
    cx, cy = (xa + xb) / 2, (y0 + y1) / 2
    soil = craft.tinted(H(0x3A2A30), 0.95, 0.35, 6.0)
    top = 0.32
    b.box(soil, (xb - xa - 0.08, y1 - y0 - 0.08, top - 0.04), (cx, cy, (top - 0.04) / 2), bevel=0, drop=("-z",), tint=1.0)
    for (w, d, px, py) in ((xb - xa, 0.07, cx, y0 + 0.035), (0.07, y1 - y0, xa + 0.035, cy), (0.07, y1 - y0, xb - 0.035, cy)):
        b.box(P["trim_x"] if d < 0.1 else P["trim_y"], (w, d, top), (px, py, top / 2), bevel=0 if lod() else 0.01, drop=("-z",), tint=b.vary(0.8, 1.0))
    lh.jack(b, craft, cx - sx * 0.12, cy + 0.12, top - 0.04, 0.2, None, 25 * sx, H(0xF59A23))
    lh.jack(b, craft, cx + sx * 0.18, cy - 0.28, top - 0.04, 0.14, None, -15 * sx, H(0xF0E3C4))
    if lod():
        return
    felt = craft.tinted((1.0, 1.0, 1.0), 0.95, 0.18, 30.0, sheen=0.35)
    rng = b.rng
    for i in range(4):
        fx = cx + rng.uniform(-0.32, 0.32)
        fy = cy + rng.uniform(-0.5, 0.5)
        if abs(fx - (cx - sx * 0.12)) < 0.22 and abs(fy - (cy + 0.12)) < 0.22:
            continue
        top_z = top + rng.uniform(0.2, 0.42)
        b.rod(P["paint"], (fx, fy, top - 0.03), (fx, fy, top_z), 0.008, 4, lc(H(0x4E7A3A)))
        col = (H(0xA83A5C), E["candy"], H(0x8A5AA8), E["orange"])[i % 4]
        with b.at(T(fx, fy, top_z) @ R("X", rng.uniform(55, 80))):
            for k in range(5):
                a = 2 * math.pi * k / 5
                b.lathe(felt, [(0.0, 0.0), (0.03, 0.005), (0.0, 0.01)], 5, T(math.cos(a) * 0.033, math.sin(a) * 0.033, 0), tint=lc(col))
            b.lathe(felt, [(0.0, 0.0), (0.018, 0.006), (0.0, 0.015)], 6, T(0, 0, 0.004), tint=lc(E["candy"] if i % 4 else E["ink"]))
        pr.leaf(b, craft, T(fx, fy - 0.04, top_z - 0.14) @ R("Z", rng.uniform(-40, 40)) @ R("X", 70), 0.08, H(0x4E7A3A), low=True)


# --- the house -------------------------------------------------------------------------------------------------------

def build(craft):
    sill = lh.SILL
    lh.SILL = FLOOR  # the lane's helpers (plinth, corner trim) stand on their sill: ours is the porch's floor
    try:
        b = lh.Builder(301 + 10 * lod())
        P = lh.paints(craft, BODY, ROOF, DOOR, trim=E["bone_dim"], accent=SHUTTER,
                      roof_tints=[(1, 1, 1)] * 5 + [(1.15, 0.92, 1.05), (0.85, 0.88, 1.2), (0.82, 0.8, 0.92)])
        P["brick"] = craft.tinted(shade(H(0x8E4A3C), 0.9), 0.9, 0.3, 9.0)
        walls(b, craft, P)
        roof(b, P)
        deck(b, craft, P)
        door(b, craft, P)
        porch_roof(b, craft, P)
        lantern(b, craft, P, DOOR_X - 1.27, FLOOR + 1.78)
        flat_boxes(b, craft, P, DOOR_X + 1.35, FRONT - 0.12)
        for sx in (-1, 1):
            bed(b, craft, P, sx)
            lh.flower_box(b, craft, P, sx * WIN_X, FRONT, FLOOR + 0.72, 1.3)
        # a jack-o'-lantern and a little white pumpkin by the door, on the deck (the family's first Halloween here)
        lh.jack(b, craft, DOOR_X - 1.45, FRONT - 0.42, FLOOR, 0.27, 1, 15)
        lh.jack(b, craft, DOOR_X - 1.15, FRONT - 0.3, FLOOR, 0.16, None, -20, H(0xF0E3C4))
        b.finish(MODEL + ("_far" if lod() else ""))
    finally:
        lh.SILL = sill
