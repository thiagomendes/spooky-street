"""Review renders of the Green (green.py), from the EXPORTED FBX files and atlases (the files the game loads), in the lane
review's approximation of the game's night (lane_review.py: the trilight ambient, the moon, glow at the game's levels), laid
out as `GreenLayout` places them, with the east lane's houses and hedges, the lantern table, the street's lamps and props.

    blender -b -t 2 --python tools/blender/env/green_review.py -- <out_dir> [models=DIR] [art=DIR] [shots=a,b]
                                                                 [samples=24] [scale=1.0] [pip=1]

`models` is where the Green's files are (default: the game folder), `art` where the street's are (default: the game
folder). Tiles (compose with green_sheet.py): from_lane, overview, board_front, board_back, board_close, tub, tub_close,
gate, gate_close, hollow_park, wall_sit, look_west, lights_up.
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

import env_export as ex  # noqa: E402
import env_lib as el  # noqa: E402
import green as gr  # noqa: E402
import lane_review as lr  # noqa: E402
from env_lib import H  # noqa: E402

lr.GLOW.update({"PaperLantern": 0.9, "Lamp": 1.3, "Face": 1.8, "RoomCard": 1.2, "PhotoPaint": 0.55, "PaperLanternSamples": 0.9})
HOUSES = [("LaneHouseFogg", 28.6, 9.6, 0.0), ("LaneHousePearl", 39.2, 10.6, 0.0), ("LaneHouseAbbotts", 32.6, -8.6, 180.0)]
# GreenLayout mirrored (the C# file is the truth)
BOARD = (53.0, 7.6, 0.0)
TUB = (56.6, -6.3, 180.0)
WALL = (55.0, 12.9, 0.0)
REUSED = [("StreetLamp", 50.6, 2.5, 0.0), ("StreetLamp", 59.4, -2.5, 180.0), ("StreetLamp", 44.2, -3.6, 180.0), ("StreetLamp", 36.4, 4.9, 0.0),
          ("JackOLantern", 51.2, 7.0, 200.0), ("Pumpkin", 54.95, 7.05, 30.0), ("Pumpkin", 55.3, 7.45, -40.0), ("JackOLantern", 63.0, 2.75, 250.0),
          ("JackOLantern", 63.0, -2.75, 290.0), ("Pumpkin", 58.1, -7.3, 10.0), ("Pumpkin", 54.0, -3.4, 60.0), ("Pumpkin", 56.2, 3.4, -20.0),
          ("JackOLantern", 57.7, 3.5, 150.0), ("LeafScatterA", 49.4, -5.6, 30.0), ("LeafScatterB", 58.8, 5.6, -70.0),
          ("LeafScatterC", 61.6, -7.6, 110.0), ("LeafScatterA", 52.6, 10.6, 160.0), ("Crate", 43.0, -6.9, 25.0)]
ON_WALL = [("JackOLantern", 47.75, 12.9, 170.0), ("JackOLantern", 62.25, 12.9, 190.0)]
LANTERNS = [(48.6, 1.75), (48.6, -1.75), (61.2, 1.75), (61.2, -1.75)]


def hedges():
    out = []
    for x in (49.0, 55.0, 61.0):
        out += [(x, 14.5, 0.0), (x, -10.5, 180.0)]
    out += [(45.5, 17.9, 90.0), (45.5, -13.9, 90.0)]
    for x in (25.0, 31.0, 37.0, 43.0):
        out.append((x, 17.5, 0.0))
    out += [(25.6, -13.5, 180.0), (31.6, -13.5, 180.0), (33.6, -13.62, 180.0), (42.4, -13.5, 180.0), (43.0, -13.62, 180.0)]
    return out


def railing():
    out = []
    for start, end in ((14.5, 2.1), (-2.1, -10.5)):
        length = start - end
        n = max(1, round(length / gr.RAIL_PANEL))
        each = length / n
        for i in range(n):
            out.append(("ParkRailing", start - i * each, each))
        out.append(("ParkRailingPost", end, 0.0))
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
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(60, 0, -0.3))
    o = bpy.context.active_object
    o.scale = (160, 120, 0.4)
    o.data.materials.append(lr.flat("Outer", H(0x1C2A2C)))
    for x0 in range(22, 70, 4):
        for z0 in range(-18, 22, 4):
            place(street, "Lawn", "Lawn", x0 + 2, z0 + 2, 0.0)
    for x, z, yaw in hedges():
        place(street, "BoundaryHedgeLong", "Street", x, z, yaw)
    for model, x, z, yaw in HOUSES:
        place(street, model, model, x, z, yaw)
    place(street, "LanternTable", "Lanterns", 41.6, -6.4, 200.0)
    for model, x, z, yaw in REUSED:
        place(street, model, "Street" if model.startswith("Leaf") else "Env", x, z, yaw)
    for model, x, z, yaw in ON_WALL:
        place(street, model, "Env", x, z, yaw, y=gr.WALL_TOP)
    for x, z in LANTERNS:
        place(street, "GardenLantern", "Backyards", x, z, 0.0 if z > 0 else 180.0)
    # the Green
    a = gr.ATLAS
    place(mine, "GreenPath", a, gr.ORIGIN_X, 0.0, 0.0)
    place(mine, "GreenLights", a, gr.ORIGIN_X, 0.0, 0.0)
    place(mine, "PhotoBoard", gr.BOARD_ATLAS, *BOARD)
    place(mine, "AppleTub", a, *TUB)
    place(mine, "GreenWall", a, *WALL)
    place(mine, "ParkGate", a, gr.RAILING_X, 0.0, 90.0)
    place(mine, "HollowPark", a, gr.RAILING_X, 0.0, 0.0)
    for model, z, length in railing():
        place(mine, model, a, gr.RAILING_X, z, 90.0, sx=(length / gr.RAIL_PANEL) if length > 0 else 1.0)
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
        pip["mover"].rotation_euler = (0, 0, math.atan2(face_z - z, face_x - x) + math.pi / 2)
        lr.pose(pip, "Idle", 0)

    def pip_away():
        if pip is not None:
            pip["mover"].location = (0, 0, -50)
    W, Hh = int(1278 * k), int(590 * k)
    views = [
        ("from_lane", (40.0, -0.4, 0.0), (60.0, 0.0), (36.2, 0.2, 2.5), (60.0, 0.0, 1.9)),
        ("board_front", (52.22, 7.925, 0.0), (52.22, 3.0), (53.0, 3.0, 1.3), (53.0, 7.6, 1.05)),
        ("board_back", (52.22, 7.925, 0.0), (52.22, 3.0), (55.6, 10.9, 1.9), (53.0, 7.6, 0.9)),
        ("board_close", None, None, (53.0, 5.4, 1.2), (53.0, 7.6, 1.12)),
        ("tub", (56.6, -5.3, 0.0), (56.6, -7.0), (58.6, -3.2, 1.7), (56.6, -6.3, 0.55)),
        ("tub_close", None, None, (56.0, -5.1, 1.35), (56.6, -6.3, 0.72)),
        ("gate", (61.5, 0.3, 0.0), (66.0, 0.0), (57.8, -0.6, 1.9), (66.0, 0.0, 2.4)),
        ("gate_close", None, None, (61.4, -1.6, 1.6), (64.0, 0.0, 1.5)),
        ("hollow_park", None, None, (62.6, -5.5, 2.6), (80.0, 6.0, 6.5)),
        ("wall_sit", (55.5, 12.9, gr.WALL_TOP), (55.5, 8.0), (52.0, 8.3, 1.6), (55.0, 12.9, 0.7)),
        ("look_west", (60.0, 0.4, 0.0), (40.0, 0.0), (62.4, 1.2, 2.3), (40.0, -1.0, 2.4)),
        ("lights_up", None, None, (55.0, -2.5, 1.3), (55.0, 3.5, 4.2)),
    ]
    for name, pip_pos, pip_face, eye, target in views:
        if not want(name):
            continue
        if pip_pos is not None:
            pip_at(pip_pos[0], pip_pos[1], pip_pos[2], *pip_face)
        lr.render(cam, eye, target, W, Hh, os.path.join(out, name + ".png"))
        pip_away()
    if want("overview"):
        lr.render(cam, (42.0, -16.0, 12.0), (57.0, 2.0, 0.0), W, Hh, os.path.join(out, "overview.png"), lens=18)
    print("done", flush=True)


if __name__ == "__main__":
    main()
