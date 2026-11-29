"""Review renders of the side alley and the backyards (backyards.py), from the EXPORTED FBX files and atlases (the files
the game loads), in the lane review's approximation of the game's night (lane_review.py: the trilight ambient, the moon,
glow at the game's levels), laid out as `BackyardsLayout` places them (backyards_layout.py mirrors it) with the south
row's houses, the lanes' south hedges (with the alley's and the gate's gaps), the heart's south hedge and Pip's house.

    blender -b -t 2 --python tools/blender/env/backyards_review.py -- <out_dir> [models=DIR] [art=DIR] [shots=a,b]
                                                                     [samples=24] [scale=1.0] [pip=1]

`models` is where the backyards' files are (default: the game folder), `art` where the street's are (default: the
game folder). Tiles (compose with backyards_sheet.py): alley_lane, alley_in, alley_mouth, overview, overview_grey,
west_yard, patch, pip_yard, tyre, fort, stoop, east_yard, gate, fence_walk, fence_close, laundry.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
for sub in ("style", "pip", "chars", "export", "crowd", "env"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import backyards_layout as bl  # noqa: E402
import env_export as ex  # noqa: E402
import env_lib as el  # noqa: E402
import lane_review as lr  # noqa: E402
from env_lib import H  # noqa: E402

lr.GLOW.update({"PaperLantern": 0.9, "Lamp": 1.3, "Face": 1.8, "RoomCard": 1.2})
HOUSES = [("LaneHouseSaltbox", -26.3, -8.6, 180.0), ("LaneHouseCedar", -37.2, -8.6, 180.0), ("LaneHouseAbbotts", 32.6, -8.6, 180.0),
          ("LaneHouseHallorans", -28.4, 10.6, 0.0), ("PipHouse", 0.0, -21.8, 180.0)]


def hedge_runs():
    """The south rows as the game lays them: the heart's (no middle module), the lanes' with the alley's and gate's gaps."""
    out = [(x, -17.5) for x in (-18, -12, -6, 6, 12, 18)]

    def run(a, b, z):
        d = 1 if b > a else -1
        at = a
        while abs(b - at) > 1e-3:
            if abs(b - at) >= 6 - 1e-3:
                out.append((at + d * 3, z))
                at += d * 6
            else:
                out.append((b - d * 3, z - 0.12))
                at = b
    run(-22, -29.7, -13.5)
    run(-32.7, -46, -13.5)
    run(22, 36.6, -13.5)
    run(39.4, 46, -13.5)
    return out


def place(lib, model, atlas, x, z, yaw, y=0.0, sx=1.0, name=None):
    e = bpy.data.objects.new(name or ("P_" + model), None)
    el.pm.link(e)
    e.location = (x, z, y)
    e.rotation_euler = (0, 0, math.radians(-yaw))
    e.scale = (sx, 1.0, 1.0)
    parts = lib.load(model, e, atlas)
    for n, p in parts.items():
        if n.endswith("_LOD1"):
            p.hide_render = True
    return e, parts


def main():
    out, opts = lr.args()
    os.makedirs(out, exist_ok=True)
    models = opts.get("models", ex.OUT_DIR)
    art = opts.get("art", ex.OUT_DIR)
    shots = set(opts["shots"].split(",")) if "shots" in opts else None
    k = float(opts.get("scale", 1.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = lr.setup(int(opts.get("samples", 24)))
    mine = lr.Lib(models)
    street = lr.Lib(art)
    # ground: the street set's lawn tiles where the game has them, a dark outer ground beyond
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -10, -0.3))
    o = bpy.context.active_object
    o.scale = (160, 120, 0.4)
    o.data.materials.append(lr.flat("Outer", H(0x1C2A2C)))
    tiles = bl.lawn() + [(x0 + 2, z0 + 2) for x0 in range(-50, 46, 4) for z0 in range(-18, 2, 4)]
    for x, z in tiles:
        place(street, "Lawn", "Lawn", x, z, 0.0)
    for x, z in hedge_runs():
        place(street, "BoundaryHedgeLong", "Street", x, z, 180.0)
    for model, x, z, yaw in HOUSES:
        place(street, model, model, x, z, yaw)
    for x in (-26.7, -20.0):
        pass
    # the backyards
    for model, x, z, yaw in bl.placements():
        place(mine, model, bl_atlas(), x, z, yaw)
    for model, x, z, yaw, length in bl.panels():
        place(mine, model, bl_atlas(), x, z, yaw, sx=(length / bl.PANEL) if length > 0 else 1.0)
    for model, x, z, yaw in bl.stones():
        place(mine, model, bl_atlas(), x, z, yaw)
    for model, x, z, yaw in bl.REUSED:
        place(street, model, "Street" if model.startswith("Leaf") else "Env", x, z, yaw)
    place(street, "Crate", "Env", bl.CRATE[0], bl.CRATE[1], bl.CRATE[2])
    place(street, "StreetLamp", "Env", -28.8, -4.5, 180.0)
    bpy.context.view_layer.update()
    pip = None
    if opts.get("pip", "1") == "1":
        try:
            import witness_review as wr
            pip = wr.import_model(opts.get("pipdir", lr.PIPDIR), "Pip", leaf_bones=True)
            mover = bpy.data.objects.new("Mover_Pip", None)
            el.pm.link(mover)
            top = pip["rig"]
            while top.parent is not None:
                top = top.parent
            top.parent = mover
            pip["mover"] = mover
            mover.location = (0, 0, -50)
        except Exception as exc:
            print("no Pip:", exc, flush=True)

    def want(name):
        return shots is None or name in shots

    def pip_at(x, z, y, face_x, face_z):
        if pip is None:
            return
        pip["mover"].location = (x, z, y)
        pip["mover"].rotation_euler = (0, 0, math.atan2(face_z - z, face_x - x) - math.pi / 2)
        lr.pose(pip, "Idle", 0)

    def pip_away():
        if pip is not None:
            pip["mover"].location = (0, 0, -50)
    W, Hh = int(1278 * k), int(590 * k)
    ax = bl.ALLEY_X
    views = [
        ("alley_lane", (ax + 0.2, 0.2, 0.0), (ax, -14.0), (ax + 0.4, 3.6, 2.2), (ax, -12.0, 1.4)),
        ("alley_in", (ax, -8.0, 0.0), (ax, -20.0), (ax + 0.2, -4.4, 2.1), (ax, -16.0, 1.6)),
        ("alley_mouth", (ax, -18.4, 0.0), (-24.0, -24.0), (ax - 1.2, -14.8, 2.2), (-25.0, -24.0, 1.0)),
        ("west_yard", None, None, (-33.0, -16.0, 2.6), (-24.0, -25.0, 0.8)),
        ("patch", None, None, (-19.5, -32.0, 2.3), (-10.0, -21.5, 1.2)),
        ("pip_yard", (-1.0, -34.6, 0.0), (1.1, -30.0), (-3.6, -36.2, 2.2), (1.0, -27.0, 1.3)),
        ("tyre", None, None, (-0.6, -35.6, 1.4), (1.1, -33.2, 0.9)),
        ("fort", None, None, (-0.4, -32.6, 1.9), (-3.1, -29.4, 0.8)),
        ("stoop", None, None, (-1.6, -29.8, 1.8), (-2.4, -25.4, 1.4)),
        ("east_yard", (20.0, -28.2, 0.0), (30.0, -20.0), (17.0, -31.5, 2.3), (30.0, -20.0, 1.2)),
        ("gate", (37.2, -16.3, 0.0), (38.0, -10.0), (34.6, -16.2, 2.0), (38.4, -11.5, 1.4)),
        ("fence_walk", (-17.0, -19.15, 1.2), (-11.0, -19.15), (-20.6, -20.4, 3.3), (-9.0, -20.4, 2.0)),
        ("fence_close", None, None, (-25.2, -21.6, 2.0), (-23.15, -18.0, 1.0)),
        ("laundry", None, None, (-1.8, -31.8, 1.8), (1.3, -27.9, 1.6)),
    ]
    for name, pip_pos, pip_face, eye, target in views:
        if not want(name):
            continue
        if pip_pos is not None:
            pip_at(pip_pos[0], pip_pos[1], pip_pos[2], *pip_face)
        lr.render(cam, eye, target, W, Hh, os.path.join(out, name + ".png"))
        pip_away()
    if want("overview"):
        lr.render(cam, (-6.0, -6.0, 15.0), (2.0, -27.0, 0.0), W, Hh, os.path.join(out, "overview.png"), lens=18)
        lr.render(cam, (6.0, -46.0, 14.0), (0.0, -24.0, 0.0), W, Hh, os.path.join(out, "overview_south.png"), lens=16)
    print("done", flush=True)


def bl_atlas():
    return "Backyards"


if __name__ == "__main__":
    main()
