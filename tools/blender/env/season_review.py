"""Review renders of the season's street art kit (season.py, lens_finds.py; progression plan P3) from the EXPORTED FBX
files and atlases (the files the game loads), in the lane review's approximation of the game's night (lane_review.py:
the trilight ambient, the moon, glow at `GlowLevels.cs`'s levels), laid out where `SeasonArt.cs` and `LensSpotsArt.cs`
propose (Unity x, y, z, yaw), among the committed street: the backyards and their houses, the heart's hedges, Pip's
house, the owl house, the bench.

    blender -b -t 2 --python tools/blender/env/season_review.py -- <out_dir> [models=DIR] [shots=a,b] [samples=24]
                                                                     [scale=1.0]

Tiles (1278 x 590, the phone's frame, times `scale`):
  ctx_<spot>          a look down at each find's place (to settle it among the street's things)
  close_<spot>        the close shot (`LensSpotsArt.Close*`): the find framed by the magnifier's ring
  play_<spot>, play_<spot>_off   the gameplay camera behind Pip a step from the find, with it and without it
  parcel_play, parcel_close, parcel_open, rail_close   June's parcel on the doormat, the ribbon on the porch rail
  run_plaza, run_bench, run_hedge, seg_close, seg_unlit  the lantern string's eight segments (seven later ones)
  wave_close, wave_street   June waving at the round window
  lc_side_00 .. lc_side_84, lc_play, lc_hand   Pip's LookCloser (frames 0, 18, 34, 48, 66, 84 from her left; the
                      gameplay camera and the hand at frame 48) at the mushrooms, the magnifier riding her Hand_L;
                      `pip=DIR` loads Pip.fbx (and its textures) from DIR, e.g. season_takes.py's --into folder
Compose the sheets with season_sheet.py.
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

import backyards_layout as bl  # noqa: E402
import backyards_review as byr  # noqa: E402
import case01_review as cr  # noqa: E402
import env_export as ex  # noqa: E402
import env_lib as el  # noqa: E402
import lane_review as lane  # noqa: E402
import lens_finds as lf  # noqa: E402
import season as se  # noqa: E402
from env_lib import H  # noqa: E402

ENV = ex.OUT_DIR
SEASON = os.path.join(os.path.dirname(ex.OUT_DIR), "Season")

# --- proposals, mirrored from Core/World/LensSpotsArt.cs and SeasonArt.cs (Unity x, y, z, yaw) -----------------------
FINDS = {
    "ants": (-44.5, 0.0, -2.6, 180.0),
    "snail": (-32.55, 0.485, -8.75, -90.0),
    "leaf_cup": (-33.4, 0.0, -16.95, 180.0),
    "owl_crest": (-1.9, 0.3, 11.4, 90.0),
    "ladybird": (-26.2, 0.0, -16.6, 0.0),
    "bee": (-29.85, 0.485, -8.3, 90.0),
    "mushrooms": (-22.25, 0.0, -6.0, 180.0),
    "frog": (-9.9, 0.0, -22.15, 0.0),
}
# close shot per find, in its own frame (builder axes: x right, -y toward the camera, z up): the point looked at, the
# camera's distance from it, how far it looks down (degrees) and the vertical field of view
CLOSE = {
    "ants": ((-0.03, 0.0, 0.03), 0.26, 50.0, 40.0), "snail": ((0.0, 0.0, 0.045), 0.22, 28.0, 40.0),
    "leaf_cup": ((0.0, 0.0, 0.015), 0.22, 56.0, 40.0), "owl_crest": ((0.04, -0.02, 0.0), 0.24, 2.0, 40.0),
    "ladybird": ((0.012, 0.0, 0.015), 0.2, 46.0, 40.0), "bee": ((0.0, 0.0, 0.115), 0.2, 26.0, 40.0),
    "mushrooms": ((-0.01, -0.01, 0.035), 0.26, 18.0, 40.0), "frog": ((0.05, -0.17, 0.02), 0.22, 14.0, 40.0),
}
LENS_FILL = 0.86  # the ring's inner edge at this fraction of the frame's half height
PARCEL_AT = (-0.12, 0.635, -17.85, 180.0)  # on the doormat (pip_house: 1.0 x 0.6 at (0, -17.85)), front to the street
RAIL_RIBBON_AT = (-1.95, 1.45, -17.45, 0.0)  # on the west porch rail's cap (PipHouseArt.RailTop)
WINDOW_AT = (0.0, 4.3, 11.0, 0.0)  # the round window's frame origin on the owl house's front wall (Case01Art)
STRING_AT = (0.0, 2.86, -16.34, 180.0)  # case 01's porch string (segment 1)
SEG_START_X, SEG_Z = -7.6, -16.75  # the first later segment's near stake; the cord's line
LOOK_SHOW, LOOK_HIDE = 6, 78  # the magnifier's markers in LookCloser (SeasonArt.LookCloser*, season_anims.py)
LOOK_STAGE = (-3.0, -5.0, 90.0)  # the LookCloser review: Pip on the open lawn (Unity x, z), facing east


def segment_place(night):
    """Night n >= 2: its segment's origin (Unity), turned to face the street (+Z): builder -X (near) is Unity +X."""
    k = night - 2
    return (SEG_START_X - se.SEG_SPAN * (k + 0.5), 0.0, SEG_Z, 180.0)


class World:
    def __init__(self, season_dir):
        self.season, self.templates, self.mats = season_dir, {}, {}
        self.groups = {}

    def material(self, folder, atlas, glow):
        key = (folder, atlas, glow)
        if key not in self.mats:
            self.mats[key] = lane.atlas_material(folder, atlas, glow)
        return self.mats[key]

    def _template(self, model, folder):
        key = (model, folder)
        if key in self.templates:
            return self.templates[key]
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, model + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        atlas = None
        for o in new:
            if o.type == "MESH" and o.data.materials and o.data.materials[0] is not None:
                n = o.data.materials[0].name.split(".")[0]
                if n != "Glow":
                    atlas = n
                    break
        for o in new:
            if o.type != "MESH":
                continue
            name = o.name.split(".")[0]
            o.data.materials.clear()
            glow = cr.LEVEL(name) if name.endswith(ex.GLOW_SUFFIX) else 0.0
            o.data.materials.append(self.material(folder, atlas, glow))
        holder = bpy.data.objects.new("T_" + model, None)
        el.pm.link(holder)
        for o in new:
            if o.parent is None:
                o.parent = holder
        holder.location = (0, 0, -500)
        self.templates[key] = (holder, new)
        return self.templates[key]

    def place(self, model, at, group="world", folder=None, ours=False):
        """A linked copy of `model` at a Unity placement (x, y, z, yaw) or a scene matrix. Returns (holder, parts)."""
        folder = folder or (self.season if ours else ENV)
        src_holder, src = self._template(model, folder)
        holder = bpy.data.objects.new(f"{model}_at", None)
        el.pm.link(holder)
        holder.matrix_world = at if isinstance(at, Matrix) else lane_place(at)
        copies = {}
        for o in src:
            c = o.copy()
            el.pm.link(c)
            copies[o] = c
        parts = {}
        for o, c in copies.items():
            c.parent = copies.get(o.parent, holder)
            c.matrix_parent_inverse = o.matrix_parent_inverse.copy()
            parts[o.name.split(".")[0]] = c
            if o.name.split(".")[0].endswith("_LOD1"):
                c.hide_render = True
        self.groups.setdefault(group, []).append(holder)
        bpy.context.view_layer.update()
        return holder, parts

    def show(self, group, on):
        for h in self.groups.get(group, []):
            for o in [h] + list(h.children_recursive):
                if o.name.split(".")[0].endswith("_LOD1"):
                    o.hide_render = True
                    continue
                o.hide_render = not on


def lane_place(at):
    x, y, z, yaw = at
    return Matrix.Translation((x, z, y)) @ Matrix.Rotation(-math.radians(yaw), 4, "Z")


def build_world(w):
    """The committed street around the spots, as the game lays it (backyards_review's scene, plus the owl house)."""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(-10, 0, -0.3))
    o = bpy.context.active_object
    o.name = "Stage_Outer"
    o.scale = (200, 160, 0.4)
    o.data.materials.append(lane.flat("Outer", H(0x1C2A2C)))
    tiles = set(bl.lawn()) | {(x0 + 2, z0 + 2) for x0 in range(-50, 46, 4) for z0 in range(-18, 34, 4)}
    for x, z in sorted(tiles):
        w.place("Lawn", (x, 0.0, z, 0.0))
    for x, z in byr.hedge_runs():
        w.place("BoundaryHedgeLong", (x, 0.0, z, 180.0))
    for z in (-6.0, -12.0, 6.0, 12.0):  # the heart's west and east rows (the gaps at |z| < 3)
        w.place("BoundaryHedgeLong", (-21.5, 0.0, z, 90.0))
        w.place("BoundaryHedgeLong", (21.5, 0.0, z, -90.0))
    for model, x, z, yaw in byr.HOUSES:
        w.place(model, (x, 0.0, z, yaw))
    for model, x, z, yaw in bl.placements():
        w.place(model, (x, 0.0, z, yaw))
    for model, x, z, yaw, length in bl.panels():
        m = lane_place((x, 0.0, z, yaw)) @ Matrix.Diagonal(((length / bl.PANEL) if length > 0 else 1.0, 1.0, 1.0, 1.0))
        w.place(model, m)
    for model, x, z, yaw in bl.stones():
        w.place(model, (x, 0.0, z, yaw))
    for model, x, z, yaw in bl.REUSED:
        w.place(model, (x, 0.0, z, yaw))
    w.place("StreetLamp", (-28.8, 0.0, -4.5, 180.0))
    w.place("OwlHouse", cr.OWL_HOUSE)
    w.place("OwlHouseDressing", cr.OWL_HOUSE)
    w.place("Bench", (8.0, 0.0, 0.0, 144.0 + 180.0))
    # the west lane's walk: a pale strip down the middle as the lane's paths read at night
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(-34.0, 0.0, 0.004))
    o = bpy.context.active_object
    o.name = "Stage_LanePath"
    o.scale = (24, 3.2, 0.012)
    o.data.materials.append(lane.flat("LanePath", H(0x4A4560)))


def pip_model(folder=None):
    import witness_review as wr
    pip = wr.import_model(folder or lane.PIPDIR, "Pip", leaf_bones=True)
    mover = bpy.data.objects.new("Mover_Pip", None)
    el.pm.link(mover)
    top = pip["rig"]
    while top.parent is not None:
        top = top.parent
    top.parent = mover
    pip["mover"] = mover
    mover.location = (0, 0, -50)
    return pip


def pip_at(pip, x, y, z, yaw, clip="Idle", frame=0):
    """Pip standing at Unity (x, y, z) facing Unity yaw."""
    pip["mover"].location = (x, z, y)
    pip["mover"].rotation_euler = (0, 0, math.radians(-yaw + 180.0))
    f = lane.pose(pip, clip, frame)
    bpy.context.scene.frame_set(f)


def attach_magnifier(w, pip):
    """The held magnifier riding Pip's Hand_L bone: placed in her model space on the rest pose (as PipCostume attaches
    a piece under the model root), then parented to the bone keeping that placement."""
    rig = pip["rig"]
    rig.data.pose_position = "REST"
    bpy.context.view_layer.update()
    hand = rig.matrix_world @ rig.data.bones["Hand_L"].head_local
    model_hand = Vector((0.1936, -0.0144, 0.516))  # Hand_L's head in Pip's model space (Pip.fbx bind pose)
    best = None
    for a in (0.0, 180.0):
        M = pip["mover"].matrix_world @ Matrix.Rotation(math.radians(a), 4, "Z")
        err = (M @ model_hand - hand).length
        if best is None or err < best[0]:
            best = (err, M)
    print("magnifier frame miss", round(best[0], 4), flush=True)
    holder, parts = w.place(se.MAGNIFIER, best[1], "magnifier", ours=True)
    mw = holder.matrix_world.copy()
    holder.parent = rig
    holder.parent_type = "BONE"
    holder.parent_bone = "Hand_L"
    bpy.context.view_layer.update()
    holder.matrix_world = mw
    rig.data.pose_position = "POSE"
    bpy.context.view_layer.update()
    return holder


def pip_away(pip):
    pip["mover"].location = (0, 0, -50)


def front_dir(yaw):
    """A model's front (its local -Z in Unity) at Unity yaw, as (x, z)."""
    a = math.radians(yaw)
    return (-math.sin(a), -math.cos(a))


def gameplay(target, yaw, pitch=12.0, dist=3.8):
    t = Vector((target[0], target[2], target[1]))
    a, e = math.radians(yaw), math.radians(pitch)
    fwd = Vector((math.sin(a), math.cos(a), 0.0))
    return t - fwd * dist * math.cos(e) + Vector((0, 0, dist * math.sin(e))), t


def lens_for(vfov, w, h):
    hfov = 2 * math.atan(math.tan(math.radians(vfov) / 2) * w / h)
    return 18.0 / math.tan(hfov / 2)


def close_camera(spot):
    """(eye, target) in the scene for the find's close shot."""
    x, y, z, yaw = FINDS[spot]
    (tx, ty, tz), d, pitch, _f = CLOSE[spot]
    M = lane_place((x, y, z, yaw))
    e = math.radians(pitch)
    eye = M @ Vector((tx, ty - d * math.cos(e), tz + d * math.sin(e)))
    tgt = M @ Vector((tx, ty, tz))
    return eye, tgt


def lens_overlay(w, lens_holder, eye, tgt, vfov, near=0.06):
    """The close-shot magnifier in front of the camera, scaled so its ring frames LENS_FILL of the half height."""
    fwd = (tgt - eye).normalized()
    up = Vector((0, 0, 1))
    right = fwd.cross(up).normalized()
    up = right.cross(fwd).normalized()
    want = near * math.tan(math.radians(vfov) / 2) * LENS_FILL
    s = want / se.LENS_CLOSE_IN
    rot = Matrix((right, fwd, up)).transposed().to_4x4()  # model X right, +Y away (its front -Y toward the camera), Z up
    lens_holder.matrix_world = Matrix.Translation(eye + fwd * near) @ rot @ Matrix.Scale(s, 4)


def main():
    out, opts = lane.args()
    os.makedirs(out, exist_ok=True)
    season = opts.get("models", SEASON)
    shots = set(opts["shots"].split(",")) if "shots" in opts else None
    k = float(opts.get("scale", 1.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = lane.setup(int(opts.get("samples", 24)))
    cam.data.clip_start = 0.01
    w = World(season)

    def want(name):
        return shots is None or name in shots or any(name.startswith(s.rstrip("*")) for s in shots if s.endswith("*"))
    build_world(w)
    pip = pip_model(opts.get("pip"))
    W, Hh = int(1278 * k), int(590 * k)

    def render(name, eye, tgt, lens=None):
        lane.render(cam, eye, tgt, W, Hh, os.path.join(out, name + ".png"), lens=lens)

    # --- the finds ---------------------------------------------------------------------------------------------
    finds = {}
    for spot, at in FINDS.items():
        finds[spot] = w.place(lf.model_name(spot), at, "find_" + spot, ours=True)
    lens_holder, _ = w.place(se.LENS, Matrix.Translation((0, 0, -100)), "lens", ours=True)
    for spot, (x, y, z, yaw) in FINDS.items():
        fx, fz = front_dir(yaw)
        if want("ctx_" + spot):  # from high up, a magenta marker standing on the spot
            bpy.ops.mesh.primitive_cone_add(radius1=0.12, depth=0.6, location=(x, z, y + 0.3))
            mark = bpy.context.active_object
            mark.data.materials.append(lane.flat("Marker", (1.0, 0.0, 1.0)))
            render("ctx_" + spot, Vector((x + fx * 2.0, z + fz * 2.0, y + 7.0)), Vector((x, z, y)))
            bpy.data.objects.remove(mark, do_unlink=True)
        if want("close_" + spot):
            eye, tgt = close_camera(spot)
            vfov = CLOSE[spot][3]
            lens_overlay(w, lens_holder, eye, tgt, vfov)
            light = el.point_light("CloseLight", eye + Vector((0.0, 0.0, 0.25)) + (tgt - eye) * 0.3, 1.2, (1.0, 0.86, 0.66), 0.05, True)
            render("close_" + spot, eye, tgt, lens=lens_for(vfov, W, Hh))
            bpy.data.objects.remove(light, do_unlink=True)
            lens_holder.matrix_world = Matrix.Translation((0, 0, -100))
        if want("play_" + spot):
            px, pz = x + fx * 0.75, z + fz * 0.75
            face = math.degrees(math.atan2(-fx, -fz))
            pip_at(pip, px, 0.0 if y < 0.3 else 0.0, pz, face)
            eye, tgt = gameplay((px, 0.95, pz), face)
            render("play_" + spot, eye, tgt)
            w.show("find_" + spot, False)
            render("play_" + spot + "_off", eye, tgt)
            w.show("find_" + spot, True)
            pip_away(pip)

    # --- June's parcel and its ribbon --------------------------------------------------------------------------
    _ph, parcel = w.place(se.PARCEL, PARCEL_AT, "parcel", ours=True)
    w.place(se.RAIL_RIBBON, RAIL_RIBBON_AT, "rail", ours=True)

    def parcel_state(opened):
        for name, show_when_open in (("ParcelLid", False), ("ParcelRibbon", False), ("ParcelLidOff", True), ("ParcelMagnifier", True)):
            o = parcel.get(name)
            if o is not None:
                for c in [o] + list(o.children_recursive):
                    c.hide_render = show_when_open != opened
    parcel_state(False)
    if want("parcel_play"):  # Pip coming up her porch steps from the path: the parcel on the mat ahead of her
        pip_at(pip, 0.0, 0.0, -13.6, 180.0)
        eye, tgt = gameplay((0.0, 0.95, -13.6), 180.0)
        render("parcel_play", eye, tgt)
        pip_away(pip)
    if want("parcel_close"):
        render("parcel_close", Vector((0.7, -16.7, 1.45)), Vector((-0.1, -17.85, 0.72)))
    if want("parcel_open"):
        parcel_state(True)
        render("parcel_open", Vector((0.7, -16.7, 1.45)), Vector((0.0, -17.85, 0.72)))
        parcel_state(False)
    if want("rail_close"):
        render("rail_close", Vector((-0.7, -16.6, 1.75)), Vector((-1.95, -17.45, 1.4)))

    # --- the string ---------------------------------------------------------------------------------------------
    w.place("LanternString", STRING_AT, "string", folder=ENV)
    for night in range(2, 9):
        _h, parts = w.place(se.SEGMENT, segment_place(night), "seg%d" % night, ours=True)
        if night != 2:
            o = parts.get(se.NEAR_STAKE)
            if o is not None:
                o.hide_render = True
        if night == 8:
            for name, o in parts.items():
                if name.endswith("_Glow") and "String4" in name:
                    o.hide_render = True  # tonight's fourth lantern not lit yet
    if want("run_plaza"):  # the gameplay camera at the heart's south, Pip looking along the hedge toward the west lane
        pip_at(pip, -8.0, 0.0, -13.0, 250.0)
        eye, tgt = gameplay((-8.0, 0.95, -13.0), 250.0, 14.0, 4.6)
        render("run_plaza", eye, tgt)
        pip_away(pip)
    if want("run_bench"):  # case 01's bench shot (LanternShots.Bench): later segments must stay out of it
        render("run_bench", Vector((8.36, 0.26, 1.07)), Vector((1.30, -14.20, 0.55)), lens=lens_for(13.5, W, Hh))
    if want("run_hedge"):  # from the middle of the heart, looking back at the porch and the hedge run
        render("run_hedge", Vector((-4.0, -4.0, 4.0)), Vector((-9.0, -16.8, 1.0)))
    if want("seg_close"):
        render("seg_close", Vector((-8.4, -14.6, 1.55)), Vector((-8.4, -16.75, 1.4)))

    # --- June at the round window ------------------------------------------------------------------------------
    _wh, wave = w.place(se.WINDOW_WAVE, WINDOW_AT, "wave", ours=True)
    if want("wave_close"):
        render("wave_close", Vector((0.0, 8.6, 4.3)), Vector((0.0, 11.0, 4.3)))
        arm = wave.get(se.WAVE_ARM)
        if arm is not None:
            arm.rotation_euler.rotate_axis("Y", math.radians(-22))
            render("wave_close2", Vector((0.0, 8.6, 4.3)), Vector((0.0, 11.0, 4.3)))
    if want("wave_street"):  # from the parcel on Pip's porch, as the child looks up when it opens
        render("wave_street", Vector((0.0, -15.0, 1.6)), Vector((0.0, 11.0, 4.3)), lens=lens_for(16.0, W, Hh))

    # --- Pip's LookCloser on the open lawn, the mushrooms find on her spot ---------------------------------------------
    lc = ["lc_side_%02d" % f for f in (0, 18, 34, 48, 66, 84)] + ["lc_play", "lc_hand"]
    if any(want(n) for n in lc):
        px, pz, face = LOOK_STAGE
        a = math.radians(face)
        dx, dz = math.sin(a), math.cos(a)  # her facing
        lx, lz = -dz, dx  # her left
        # LookCloser's spot (season_anims.LOOK_SPOT) is 0.62 m ahead of her and 0.04 m to her left
        w.place(lf.model_name("mushrooms"), (px + dx * 0.62 + lx * 0.04, 0.0, pz + dz * 0.62 + lz * 0.04, face),
                "lc_find", ours=True)
        pip_at(pip, px, 0.0, pz, face, "LookCloser", 0)
        held = attach_magnifier(w, pip)
        side_eye = Vector((px + lx * 2.1 + dx * 0.3, pz + lz * 2.1 + dz * 0.3, 0.8))
        side_tgt = Vector((px + dx * 0.3, pz + dz * 0.3, 0.58))
        for f in (0, 18, 34, 48, 66, 84):
            if want("lc_side_%02d" % f):
                pip_at(pip, px, 0.0, pz, face, "LookCloser", f)
                for o in [held] + list(held.children_recursive):  # shown only between the clip's markers
                    o.hide_render = not (LOOK_SHOW <= f <= LOOK_HIDE)
                render("lc_side_%02d" % f, side_eye, side_tgt, lens=lens_for(44.0, W, Hh))
        for o in [held] + list(held.children_recursive):
            o.hide_render = False
        pip_at(pip, px, 0.0, pz, face, "LookCloser", 48)
        if want("lc_play"):
            eye, tgt = gameplay((px, 0.95, pz), face)
            render("lc_play", eye, tgt)
        if want("lc_hand"):  # from ahead and to her left, low: the fist round the handle, the glass over the spot
            eye = Vector((px + lx * 0.7 + dx * 1.1, pz + lz * 0.7 + dz * 1.1, 0.55))
            render("lc_hand", eye, Vector((px + dx * 0.35, pz + dz * 0.35, 0.45)), lens=lens_for(36.0, W, Hh))
        pip_away(pip)

    print("done", flush=True)


if __name__ == "__main__":
    main()
