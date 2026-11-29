"""Review renders of the west lane (west_lane.py, west_bend.py), from the EXPORTED FBX files and atlases (the files the
game loads), in the east lane review's approximation of the game's night (lane_review.py: the trilight ambient, the
moon, glow at the game's levels, no porch point lights) and laid out as `LivingStreetLayout.WestDoors` and
`WestLaneLayout` place them (Unity x, z is Blender x, y).

    blender -b -t 2 --python tools/blender/env/west_review.py -- <out_dir> [models=DIR] [crowd=DIR] [shots=a,b]
                                                                 [samples=24] [scale=1.0]

Tiles (compose with west_sheet.py): gap.png (the gameplay camera at the heart's west gap looking down the lane),
lane_back.png (from the bend looking east), bend.png (the ramp, the steps and the cider table from the lane),
door_<House>_closed/open.png and door_<House>_near.png, lod_<House>_0/1.png, leaf_<House>.png.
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

import env_export as ex  # noqa: E402
import env_lib as el  # noqa: E402
import lane_review as lr  # noqa: E402
import west_lane as wl  # noqa: E402
from env_lib import H  # noqa: E402

# LivingStreetLayout.WestDoors: placement (Unity x, z), yaw; gag: open degrees, bounce, lamp boost
lr.PLACE.update({"Hallorans": (-28.4, 10.6, 0.0), "Saltbox": (-26.3, -8.6, 180.0), "Cedar": (-37.2, -8.6, 180.0)})
lr.GAG.update({"Hallorans": (105.0, 0.12, 0.0), "Saltbox": (85.0, 0.0, 0.0), "Cedar": (100.0, 0.06, 0.0)})
lr.NEIGHBOURS.update({"Hallorans": ["Neighbour_HalloranA", "Neighbour_HalloranB"], "Saltbox": ["Neighbour_Saltbox"],
                      "Cedar": ["Neighbour_Cedar"]})
BEND = ("BendSteps", "CiderTable", "BrambleRowSkyline")
BEND_AT = {"BendSteps": (-37.0, 0.0, 0.0), "CiderTable": (-37.0, 14.4, 1.5), "BrambleRowSkyline": (-37.0, 22.5, 2.6)}
CHATTERS = [(-37.75, 15.35, 150.0, "Bramble_A"), (-36.3, 15.45, 215.0, "Bramble_B")]
# the heart's own street pieces the west lane is seen with (a stand-in: hedges as boxes)
HEDGE = H(0x244F3A)


def ground():
    def box(name, mat, c, s):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=c)
        o = bpy.context.active_object
        o.name = name
        o.scale = s
        o.data.materials.append(mat)
        return o
    box("Lawn", lr.flat("Lawn", H(0x24433F)), (-30.0, 2.0, -0.05), (60, 50, 0.1))
    box("Sidewalk", lr.flat("Slab", H(0x5A5070)), (-33.0, 3.5, 0.02), (24, 2, 0.04))
    hedge = lr.flat("Hedge", HEDGE)
    box("HedgeN1", hedge, (-28.0, 17.5, 0.65), (12, 0.8, 1.3))
    box("HedgeN2", hedge, (-43.0, 17.5, 0.65), (6, 0.8, 1.3))
    box("HedgeS", hedge, (-34.0, -13.5, 0.65), (24, 0.8, 1.3))
    box("HedgeW", hedge, (-45.5, 2.0, 0.65), (0.8, 31, 1.3))
    box("HeartHedgeS", hedge, (-21.5, -10.5, 0.65), (0.8, 15, 1.3))
    box("HeartHedgeN", hedge, (-21.5, 10.5, 0.65), (0.8, 15, 1.3))


def main():
    out, opts = lr.args()
    os.makedirs(out, exist_ok=True)
    models = opts.get("models", ex.OUT_DIR)
    crowd = opts.get("crowd", lr.CROWD)
    shots = set(opts["shots"].split(",")) if "shots" in opts else None
    k = float(opts.get("scale", 1.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = lr.setup(int(opts.get("samples", 24)))
    ground()
    lib = lr.Lib(models)
    frames, leaves, lamps = {}, {}, {}
    for h in wl.HOUSES:
        frames[h] = lr.house_frame(h)
        parts = lib.load(wl.MODEL[h], frames[h], wl.MODEL[h])
        frames[h + "_lod1"] = parts.get(wl.MODEL[h] + "_LOD1")
        frames[h + "_lod0"] = parts.get(wl.MODEL[h] + "_LOD0")
        dx, wy = wl.DOORS[h]
        hinge = bpy.data.objects.new("Hinge_" + h, None)
        el.pm.link(hinge)
        hinge.parent = frames[h]
        hinge.location = (dx - wl.DOOR_W / 2, wy - 0.08, wl.SILL)
        lib.load(wl.LEAF[h], hinge, wl.MODEL[h])
        leaves[h] = hinge
        lamp = bpy.data.objects.new("Lamp_" + h, None)
        el.pm.link(lamp)
        lamp.parent = frames[h]
        lamp.location = (dx + 0.89, wy - 0.12, 2.25)
        lamps[h] = lib.load(wl.LAMP[h], lamp, wl.MODEL[h])
        if frames[h + "_lod1"] is not None:
            frames[h + "_lod1"].hide_render = True
    for name in BEND:
        if not os.path.exists(os.path.join(models, name + ".fbx")):
            continue
        e = bpy.data.objects.new("Bend_" + name, None)
        el.pm.link(e)
        x, y, z = BEND_AT[name]
        e.location = (x, y, z)
        lib.load(name, e, "WestBend")
    for (x, z, yaw, rid) in CHATTERS:
        try:
            m = lr.neighbour(crowd, rid)
        except Exception as exc:  # the chatters' art may not be exported yet
            print("no", rid, exc, flush=True)
            continue
        m["mover"].location = (x, z, 1.5)
        m["mover"].rotation_euler = (0, 0, math.radians(-yaw + 180.0))
        f = lr.pose(m, "Talk", 10)
        bpy.context.scene.frame_set(f)
    bpy.context.view_layer.update()
    pip = None
    try:
        import witness_review as wr
        pip = wr.import_model(opts.get("pip", lr.PIPDIR), "Pip", leaf_bones=True)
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
    W, Hh = int(1278 * k), int(590 * k)
    if want("gap"):  # the gameplay camera behind Pip at the heart's west gap, looking west down the lane
        if pip is not None:
            pip["mover"].location = (-21.8, -0.4, 0.0)
            pip["mover"].rotation_euler = (0, 0, math.radians(90))
            lr.pose(pip, "Idle", 0)
        lr.render(cam, (-18.4, 0.4, 2.3), (-30.0, 1.0, 1.6), W, Hh, os.path.join(out, "gap.png"))
        if pip is not None:
            pip["mover"].location = (0, 0, -50)
    if want("lane_back"):  # from the bend's foot looking back east toward the heart
        lr.render(cam, (-41.0, 0.6, 2.4), (-26.0, -0.4, 2.0), W, Hh, os.path.join(out, "lane_back.png"))
    if want("bend"):  # the ramp, the steps and the cider table from the lane
        lr.render(cam, (-36.0, -1.5, 2.6), (-37.2, 13.5, 2.6), W, Hh, os.path.join(out, "bend.png"))
    if want("bend_near"):  # from the landing's foot: the table, the chatters, Bramble Row's roofs beyond
        lr.render(cam, (-36.4, 9.2, 3.0), (-37.4, 18.0, 4.2), int(844 * k), int(560 * k), os.path.join(out, "bend_near.png"))
    for h in wl.HOUSES:
        dx, wy = wl.DOORS[h]
        stand = lr.to_world(h, (dx, wl.STAND[h] + 0.1, 0.0))
        door = lr.to_world(h, (dx, wy, 1.6))
        away = (stand - door)
        away.z = 0
        away.normalize()
        side = Vector((-away.y, away.x, 0))
        eye = stand + away * 3.4 + side * 1.3 + Vector((0, 0, 2.15))
        if pip is not None:
            pip["mover"].location = stand
            pip["mover"].rotation_euler = (0, 0, math.atan2(-away.y, -away.x) + math.pi / 2)
            lr.pose(pip, "Idle", 0)
        if want("door_" + h):
            leaves[h].rotation_euler = (0, 0, 0)
            lr.render(cam, eye, door, int(844 * k), int(390 * k), os.path.join(out, f"door_{h}_closed.png"))
        if want("open_" + h):
            leaves[h].rotation_euler = (0, 0, math.radians(-lr.swing_peak(h)))
            ms = []
            ids = lr.NEIGHBOURS[h]
            for i, rid in enumerate(ids):
                try:
                    m = lr.neighbour(crowd, rid)
                except Exception as exc:
                    print("no", rid, exc, flush=True)
                    continue
                across = 0.18 if len(ids) == 1 else (-0.22 if i == 0 else 0.38)
                m["mover"].location = lr.to_world(h, (dx + across, wy - 0.3, wl.SILL))
                m["mover"].rotation_euler = (0, 0, math.radians(-lr.PLACE[h][2]))
                f = lr.pose(m, "Talk" if i else "Idle", 12 + 6 * i)
                bpy.context.scene.frame_set(f)
                ms.append(m)
            lr.render(cam, eye, door, int(844 * k), int(390 * k), os.path.join(out, f"door_{h}_open.png"))
            close = lr.to_world(h, (dx + 0.9, wy - 2.4, 1.7))
            lr.render(cam, close, lr.to_world(h, (dx - 0.2, wy, 1.4)), int(560 * k), int(390 * k), os.path.join(out, f"door_{h}_near.png"))
            for m in ms:
                for o in m["meshes"] + [m["rig"]]:
                    o.hide_render = True
            leaves[h].rotation_euler = (0, 0, 0)
    if pip is not None:
        pip["mover"].location = (0, 0, -50)
    for h in wl.HOUSES:
        if not want("lod_" + h):
            continue
        front = lr.to_world(h, (6.0, -21.0, 3.2))
        target = lr.to_world(h, (0.0, 0.0, 3.2))

        def top(o):
            while o.parent is not None:
                o = o.parent
            return o
        others = [o for o in bpy.data.objects if top(o).name.startswith(("House_", "Bend_", "Mover_")) and top(o) is not frames[h]]
        hidden = [o for o in others if not o.hide_render]
        for o in hidden:
            o.hide_render = True
        for level in (0, 1):
            frames[h + "_lod0"].hide_render = level == 1
            frames[h + "_lod1"].hide_render = level == 0
            lr.render(cam, front, target, int(520 * k), int(420 * k), os.path.join(out, f"lod_{h}_{level}.png"), lens=85)
        frames[h + "_lod0"].hide_render = False
        frames[h + "_lod1"].hide_render = True
        for o in hidden:
            o.hide_render = False
    if want("leaves"):
        for h in wl.HOUSES:
            leaves[h].rotation_euler = (0, 0, math.radians(-lr.GAG[h][0] * 0.6))
            dx, wy = wl.DOORS[h]
            lr.render(cam, lr.to_world(h, (dx + 0.7, wy - 2.2, 1.45)), lr.to_world(h, (dx - 0.55, wy - 0.55, 1.15)), int(420 * k),
                      int(520 * k), os.path.join(out, f"leaf_{h}.png"), lens=55)
            leaves[h].rotation_euler = (0, 0, 0)
    print("done", flush=True)


if __name__ == "__main__":
    main()
