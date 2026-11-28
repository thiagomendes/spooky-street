"""Review renders of Pip's family house (`pip_house.py`) from the EXPORTED FBX and its committed atlas (the files the
game loads), standing behind the shipped arrival porch (the porch kit, crate, candy bowl, path props and the
boundary hedges at their `EnvironmentLayout` placements) with Pip on her spawn, in the approximation of the game's
night that `lane_review.py` uses (the trilight ambient and the moon of `Atmosphere.cs`, glow at `GlowLevels`), plus
the arrival street lamp's warm point light (`Atmosphere` ArrivalPorchLamp, 6 m range).

    blender -b -t 2 --python tools/blender/env/pip_house_review.py -- <out_dir> [models=DIR] [samples=24] [scale=1.0]
                                                                        [shots=a,b]

Writes PNG tiles into <out_dir>; compose them with `pip_house_sheet.py`:
  play.png          the play camera behind Pip at the start (C01Cutscenes.PorchPlayView): the house stays behind it
  town.png          the opening's first shot (the crane over the lane): the roof stays out of it
  boxes.png         the opening's second shot (the moving boxes on the porch)
  turned.png        the play camera turned round behind Pip: her porch and her house
  street.png        the porch from the street (the plaza, gameplay height); street_grey.png its greyscale
  far.png           from the owl house's gate, across the plaza
  east.png          from the east side of the lawn, the porch and the house's east side
  door.png, window.png   the door and a moving-boxes window close; porchside.png the porch roof meeting the eave
  back.png          from behind and above (the back and the chimney)
  lod0.png, lod1.png     the house alone at 22 m, near and far mesh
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
from mathutils import Matrix, Vector  # noqa: E402

import env_export as ex  # noqa: E402
import env_lib as el  # noqa: E402
import lane_review as lr  # noqa: E402
import pip_house as ph  # noqa: E402
from env_lib import H  # noqa: E402

ENV = ex.OUT_DIR
PIPDIR = os.path.join(ex.REPO, "Assets", "SpookyStreet", "Content", "Resources", "Models", "Characters", "Pip")
GLOW = {"RoomCard": 1.2, "Face": 1.8, "Lamp": 1.3}
# Unity placements (x, y up, z, yaw) of the shipped arrival porch and its path (EnvironmentLayout.Street), the
# boundary hedges near it (EnvironmentLayout.BoundaryHedges without the module the house replaces)
PORCH = [("Kit_Floor", (-1.0, 0.0, -13.0, 180.0)), ("Kit_Floor", (1.0, 0.0, -13.0, 180.0)), ("Kit_Steps", (0.0, 0.0, -13.0, 180.0)),
         ("Kit_Rail", (-1.95, 0.6, -14.0, 90.0)), ("Kit_Rail", (1.95, 0.6, -14.0, 90.0)), ("Crate", (-1.4, 0.6, -13.45, 15.0)),
         ("CandyBowl", (-1.4, 1.21, -13.45, -20.0)), ("Pumpkin", (1.35, 0.0, -11.7, 0.0)), ("JackOLantern", (1.8, 0.0, -11.25, -15.0)),
         ("Mailbox", (-1.45, 0.0, -10.6, 12.0)), ("StreetLamp", (2.2, 0.0, -9.6, 0.0)), ("JackOLantern", (-1.5, 0.0, -8.2, 20.0)),
         ("Pumpkin", (1.45, 0.0, -6.9, 40.0)), ("LanternHook", (-1.95, 0.6, -13.15, 180.0)),
         ("DressUpTrunk", (0.7, 0.6, -14.62, 180.0))]
HEDGES = [(x, -17.5, 180.0) for x in (-18.0, -12.0, -6.0, 6.0, 12.0, 18.0)]
HOUSE_AT = (0.0, 0.0, ph.PLACE_Z, 180.0)
SPAWN = (0.0, 0.62, -13.4)
PHONE = (844, 390)


def to_scene(place):
    x, y, z, yaw = place
    return Matrix.Translation((x, z, y)) @ Matrix.Rotation(-math.radians(yaw), 4, "Z")


def P(x, y, z):
    """A Unity point as a Blender one."""
    return Vector((x, z, y))


class Lib:
    def __init__(self, house_dir):
        self.house_dir, self.mats = house_dir, {}

    def material(self, folder, atlas, glow=0.0):
        key = (folder, atlas, glow)
        if key not in self.mats:
            self.mats[key] = lr.atlas_material(folder, atlas, glow)
        return self.mats[key]

    def load(self, model, place, folder=ENV, atlas="Env"):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, model + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        holder = bpy.data.objects.new(model + "_at", None)
        el.pm.link(holder)
        holder.matrix_world = to_scene(place)
        parts = {}
        for o in new:
            if o.parent is None:
                o.parent = holder
            base = o.name.split(".")[0]
            parts[base] = o
            if o.type != "MESH":
                continue
            o.data.materials.clear()
            if base.endswith("_Glow"):
                o.data.materials.append(self.material(folder, atlas, GLOW.get(base[:-5], 1.5)))
            else:
                o.data.materials.append(self.material(folder, atlas))
        bpy.context.view_layer.update()
        return holder, parts


def ground():
    mat = lr.flat("Lawn", H(0x24433F))
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=(0, -15.0, -0.005))
    o = bpy.context.active_object
    o.scale = (90, 70, 1)
    o.data.materials.append(mat)
    stone = lr.flat("Path", H(0x5A5070))
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, -5.0, 0.0))
    o = bpy.context.active_object
    o.scale = (1.6, 16.0, 0.02)
    o.data.materials.append(stone)


def pip(at, yaw):
    import witness_review as wr
    m = wr.import_model(os.path.normpath(PIPDIR), "Pip", leaf_bones=True)
    holder = bpy.data.objects.new("Pip_at", None)
    el.pm.link(holder)
    top = m["rig"]
    while top.parent is not None:
        top = top.parent
    top.parent = holder
    holder.matrix_world = to_scene((at[0], at[1], at[2], yaw + 180.0))
    act = m["actions"].get("Idle")
    if act is not None:
        m["rig"].animation_data_create()
        m["rig"].animation_data.action = act
        bpy.context.scene.frame_set(int(act.frame_range[0]))
    return holder


def gameplay(target, yaw, pitch=4.0, dist=3.8):
    """The play camera `dist` behind `target` (Unity) looking along Unity yaw `yaw`, pitched down `pitch`."""
    t = P(*target)
    a, e = math.radians(yaw), math.radians(pitch)
    fwd = Vector((math.sin(a), math.cos(a), 0.0))
    return t - fwd * dist * math.cos(e) + Vector((0, 0, dist * math.sin(e))), t


def render(cam, eye, aim, fov, w, h, path):
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = w, h
    cam.data.sensor_fit = "VERTICAL"
    cam.data.angle_y = math.radians(fov)
    cam.location = Vector(eye)
    cam.rotation_euler = (Vector(aim) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("rendered", path, flush=True)


def main():
    out, opts = lr.args()
    os.makedirs(out, exist_ok=True)
    house_dir = opts.get("models", ENV)
    shots = set(opts["shots"].split(",")) if "shots" in opts else None
    k = float(opts.get("scale", 1.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = lr.setup(int(opts.get("samples", 24)))
    cam.data.clip_start = 0.05
    ground()
    lib = Lib(house_dir)
    house, parts = lib.load(ph.MODEL, HOUSE_AT, house_dir, ph.MODEL)
    lod0, lod1 = parts.get(ph.MODEL + "_LOD0"), parts.get(ph.MODEL + "_LOD1")
    if lod1 is not None:
        lod1.hide_render = True
    scenery = []
    for model, place in PORCH:
        try:
            atlas = {"LanternHook": "Lanterns", "DressUpTrunk": "Keepsakes"}.get(model, "Env")
            scenery.append(lib.load(model, place, ENV, atlas)[0])
        except Exception as exc:  # a missing prop only thins the scene
            print("skip", model, exc, flush=True)
    for x, z, yaw in HEDGES:
        scenery.append(lib.load("BoundaryHedgeLong", (x, 0.0, z, yaw), ENV, "Street")[0])
    # the arrival street lamp's light (Atmosphere ArrivalPorchLamp: amber, 2.2, range 6), above its lantern
    el.point_light("ArrivalLamp", P(3.05, 2.75, -9.6), 90.0, (1.0, 0.7, 0.38), 0.12, True)
    figure = pip(SPAWN, 0.0)

    def want(name):
        return shots is None or name in shots
    W, Hh = int(PHONE[0] * k), int(PHONE[1] * k)
    views = {
        "play": (P(0.17, 2.18, -17.2), P(0.17, 1.48, -7.2), 50.0, W, Hh),
        "town": (P(1.2, 7.4, -21.5), P(0.0, 3.6, 6.0), 42.0, W, Hh),
        "boxes": (P(-1.0, 1.35, -16.9), P(0.4, 0.95, -13.2), 46.0, W, Hh),
        "turned": (*gameplay((0.0, 1.57, -13.4), 180.0, 8.0), 50.0, W, Hh),
        "street": (P(2.6, 1.9, -3.2), P(0.0, 2.1, -17.0), 50.0, W, Hh),
        "far": (P(1.2, 2.3, 4.0), P(0.0, 2.2, -16.0), 50.0, W, Hh),
        "east": (P(8.5, 2.2, -10.5), P(0.0, 2.0, -18.0), 50.0, W, Hh),
        "door": (P(0.9, 1.7, -15.4), P(0.0, 1.9, -18.3), 45.0, int(560 * k), int(420 * k)),
        "window": (P(-1.4, 2.0, -15.8), P(-2.6, 2.1, -18.3), 40.0, int(560 * k), int(420 * k)),
        "porchside": (P(3.4, 2.5, -15.2), P(0.4, 2.9, -17.8), 45.0, int(560 * k), int(420 * k)),
        "back": (P(-9.0, 9.0, -33.0), P(0.0, 3.0, -21.8), 45.0, int(560 * k), int(420 * k)),
    }
    for name, (eye, aim, fov, w, h) in views.items():
        if want(name):
            render(cam, eye, aim, fov, w, h, os.path.join(out, name + ".png"))
    if want("lod") and lod1 is not None:
        for o in scenery + [figure]:
            for c in [o] + list(o.children_recursive):
                c.hide_render = True
        eye, aim = P(4.0, 3.2, -0.6), P(0.0, 3.2, -21.8)
        for level, (show, hide) in enumerate(((lod0, lod1), (lod1, lod0))):
            show.hide_render, hide.hide_render = False, True
            render(cam, eye, aim, 30.0, int(560 * k), int(420 * k), os.path.join(out, f"lod{level}.png"))
    print("done", flush=True)


if __name__ == "__main__":
    main()
