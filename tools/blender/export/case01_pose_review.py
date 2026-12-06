"""Review sheets and contact checks for the case 01 "Lantern" poses (case01_anims.py), rendered from the RE-IMPORTED FBX
files (the files the game loads, with the committed textures) and the committed props.

    blender -b -t 2 --python tools/blender/export/case01_pose_review.py -- <out_dir> [--chars DIR] [--only Pip.Measure,…]
                                    [--draft] [--samples 32] [--no-sheet] [--no-check] [--regress]

One sheet per clip, <out_dir>/<Character>_<Clip>.png, four rows (as gesture_review.py):
  1. eight frames across the clip from the front three-quarter, close
  2. the same eight frames from the other side (from behind for Pip, whom the game camera follows; from the side for
     the badge, which sits on the back of Pip's cape)
  3. four frames at the GAMEPLAY camera (3.8 m, 50 degrees vertical, a phone-shaped frame)
  4. three close-ups of the hands at work, then the clip's last frame beside its rest loop's frame 0
The props ride where the contract (Core/World/Case01PoseArt.cs) says: the lantern table, the pail standing on it, the paper and the
bat lantern in Pip's hands; June's stool and star paper (on her left hand, with its offset at StarPaper frame 0), the
bat lantern hanging plumb from her right knuckles and then on the hook in a stand-in round window; Pip in Idle in
front of Aunt Kit with the badge in Kit's left hand until the pin, then on Pip's cape. Stand-ins (stool, hook, window
ring, the flat paper) are plain shapes, labelled as such in the notes.

The check (every frame, printed and written to <out_dir>/case01_pose_check.json): triangles of each hand that
intersect any other part of the body, costume, hair or hat (the wrist's own skin is left out), the lowest point of
each character and prop above the floor, the pail against the table, Kit's fingertips against the badge spot, the
lantern ring against the hook, and the start and end frames against the rest loop's frame 0.
`--regress` also writes <Character>_existing_case01.png: key frames of the clips each character already had.
"""
import json
import math
import os
import re
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
REPO = os.path.dirname(os.path.dirname(TOOLS))
for sub in ("style", "pip", "chars", "export", "env"):
    if os.path.join(TOOLS, sub) not in sys.path:
        sys.path.insert(0, os.path.join(TOOLS, sub))

import case01_anims as c01  # noqa: E402
import costume as co  # noqa: E402
import env_game_review as gr  # noqa: E402
import gesture_review as gv  # noqa: E402
import witness_review as wr  # noqa: E402
from pip_review import label  # noqa: E402

MODELS = os.path.join(REPO, "Assets", "SpookyStreet", "Content", "Resources", "Models")
ENV = os.path.join(MODELS, "Environment")
W = 2000
LEVEL_LANTERN = 0.9  # GlowLevels.PaperLantern

CLIPS = {
    "Pip.Measure": dict(rest="Idle", frames=(0, 10, 20, 30, 44, 56, 72, 86), close=(30, 46, 57), follow="Foot_L",
                        cam=((0.95, -0.75, 0.35), 50), yaw1=-35, yaw2=180, look=0.55, dist=4.2),
    "Pip.FoldLantern": dict(rest="Idle", frames=(0, 12, 30, 44, 58, 76, 92, 112), close=(36, 50, 92),
                            follow="Hand_L", cam=((0.75, -0.55, 0.45), 60), yaw1=-75, yaw2=150, look=0.7, dist=4.6),
    "June.ShyHello": dict(rest="Idle", frames=(0, 8, 16, 24, 32, 40, 50, 62), close=(20, 30, 42), follow="Head",
                          cam=((-0.45, -0.95, 0.0), 70), yaw1=-25, yaw2=55, look=0.85, dist=5.6),
    "June.StarPaper": dict(rest="StarPaper", frames=(0, 15, 30, 45, 60, 75, 90, 105), close=(20, 40, 80),
                           follow="Hand_L", cam=((-0.1, -0.8, 0.2), 55), yaw1=-25, yaw2=60, look=0.6, dist=4.6),
    "June.StarPaperLookUp": dict(rest="StarPaper", frames=(0, 8, 16, 24, 36, 48, 60, 68), close=(10, 30, 50),
                                 follow="Head", cam=((-0.3, -0.9, -0.05), 70), yaw1=-25, yaw2=60, look=0.6, dist=4.6),
    "June.HangLantern": dict(rest="Idle", frames=(0, 12, 26, 40, 52, 62, 76, 94), close=(44, 54, 70), follow="Hand_R",
                             cam=((0.45, -0.85, -0.1), 60), yaw1=-30, yaw2=60, look=0.9, dist=5.6),
    "Kit.PinBadge": dict(rest="Idle", frames=(0, 14, 28, 42, 54, 76, 100, 126), close=(54, 76, 86), follow="Hand_L",
                         cam=((0.9, -0.2, 0.15), 60), yaw1=-115, yaw2=90, look=0.75, dist=6.0),
}
EXISTING = gv.EXISTING
ARM_BONES = re.compile(r"((UpperArm|LowerArm|Hand|Fingers|Thumb|Index|FingerTips)_[LR]|Pail|Lantern)$")  # held props too
HAND_BONES = re.compile(r"(Hand|Fingers|Thumb)_[LR]$")


def glow_material():
    mat = bpy.data.materials.new("LanternGlow")
    mat.use_nodes = True
    b = mat.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0, 0, 0, 1)
    b.inputs["Emission Color"].default_value = (1.0, 0.62, 0.25, 1)
    b.inputs["Emission Strength"].default_value = LEVEL_LANTERN
    return mat


def load_prop(model):
    """The committed prop on its atlas, under a holder empty: (holder, {part name: object})."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ENV, model + ".fbx"))
    new = [o for o in bpy.data.objects if o not in before]
    holder = bpy.data.objects.new(model + "_at", None)
    bpy.context.scene.collection.objects.link(holder)
    atlas = next((o.data.materials[0].name.split(".")[0] for o in new if o.type == "MESH" and o.data.materials
                  and o.data.materials[0] is not None and not o.name.split(".")[0].endswith("_Glow")), None)
    parts = {}
    for o in new:
        if o.parent is None:
            o.parent = holder
        parts[o.name.split(".")[0]] = o
        if o.type == "MESH":
            o.data.materials.clear()
            if o.name.split(".")[0].endswith("_Glow"):
                o.data.materials.append(gr.atlas_material(ENV, atlas, glow=LEVEL_LANTERN))
            else:
                o.data.materials.append(gr.atlas_material(ENV, atlas))
    return holder, parts


def plain(name, bm, rgb):
    mat = bpy.data.materials.new(name + "Mat")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*rgb, 1)
    mat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    o.data.materials.append(mat)
    bpy.context.scene.collection.objects.link(o)
    return o


def stool():
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=0.17, radius2=0.17, depth=0.3,
                          matrix=Matrix.Translation((0, 0.03, 0.15)))
    return plain("StoolStandIn", bm, (0.32, 0.17, 0.08))


def window_ring():
    """A stand-in round window's upper arc (radius 0.56, as the owl house's) beyond the hook, and the hook."""
    bm = bmesh.new()
    c = c01.HANG_POINT + Vector((0.0, -0.1, -0.2))
    for i in range(7, 18):  # only the upper arc, so it never hides her in the front shots
        a0, a1 = 2 * math.pi * i / 48, 2 * math.pi * (i + 1) / 48
        verts = [bm.verts.new(c + Vector((r * math.cos(a), 0.0, r * math.sin(a))))
                 for r, a in ((0.56, a0), (0.66, a0), (0.66, a1), (0.56, a1))]
        bm.faces.new(verts)
    hook = c01.HANG_POINT
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(hook + Vector((0, -0.045, 0.012)))
                          @ Matrix.Diagonal((0.012, 0.11, 0.012, 1)))
    o = plain("WindowStandIn", bm, (0.75, 0.6, 0.35))
    o.data.materials[0].use_backface_culling = False
    return o


def paper_square(size=0.26):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Diagonal((size, size, 0.002, 1)))
    o = plain("FoldPaperStandIn", bm, (0.13, 0.12, 0.3))
    return o


def table_box():
    """The lantern table's top as a box, for the pail and hands check."""
    bm = bmesh.new()
    y0 = -c01.FOLD_EDGE
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation((0, y0 - 0.3, c01.TABLE_TOP - 0.02))
                          @ Matrix.Diagonal((1.3, 0.6, 0.04, 1)))
    me = bpy.data.meshes.new("TableCheck")
    bm.to_mesh(me)
    bm.free()
    return me


def world_bone(m, bone):
    return m["rig"].matrix_world @ m["rig"].pose.bones[bone].matrix


def evaluated(objs):
    """(vertices, triangles, dominant bone per vertex) of the posed meshes, world space."""
    dg = bpy.context.evaluated_depsgraph_get()
    out = []
    for o in objs:
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        vs = [o.matrix_world @ v.co for v in me.vertices]
        tris = [tuple(t.vertices) for t in me.loop_triangles]
        names = {g.index: g.name for g in o.vertex_groups}
        dom = []
        for v in o.data.vertices:
            best = max(v.groups, key=lambda g: g.weight, default=None)
            dom.append(names[best.group] if best is not None else "")
        out.append((o.name, vs, tris, dom))
        ev.to_mesh_clear()
    return out


def hand_hits(meshes, extra=()):
    """For each hand side: how many hand triangles intersect a non-arm triangle (any mesh of the character, or the
    extra objects' triangles)."""
    hand = {"L": ([], []), "R": ([], [])}
    other_v, other_t, other_d = [], [], []
    for _name, vs, tris, dom in meshes:
        for t in tris:
            ds = [dom[i] for i in t]
            if all(HAND_BONES.match(d) for d in ds):
                side = ds[0][-1]
                hv, ht = hand[side]
                base = len(hv)
                hv.extend(vs[i] for i in t)
                ht.append((base, base + 1, base + 2))
            elif not any(ARM_BONES.match(d) for d in ds):
                base = len(other_v)
                other_v.extend(vs[i] for i in t)
                other_t.append((base, base + 1, base + 2))
                other_d.append(_name + ":" + ds[0])
    for vs, tris in extra:
        base = len(other_v)
        other_v.extend(vs)
        other_t.extend(tuple(i + base for i in t) for t in tris)
        other_d.extend("extra" for _t in tris)
    other = BVHTree.FromPolygons(other_v, other_t, epsilon=0.0)
    out = {}
    for S, (hv, ht) in hand.items():
        if ht:
            pairs = BVHTree.FromPolygons(hv, ht, epsilon=0.0).overlap(other)
            out[S] = len(pairs)
            if pairs and os.environ.get("CASE01_HIT_DETAIL"):  # which parts the hand meets, for tuning
                seen = {}
                for _a, b in pairs:
                    seen[other_d[b]] = seen.get(other_d[b], 0) + 1
                print("[case01_pose_review] HIT", S, sorted(seen.items(), key=lambda x: -x[1])[:4], flush=True)
    return out


def tris_of(objs):
    res = []
    for _n, vs, tris, _d in evaluated(objs):
        res.append((vs, tris))
    return res


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out_dir = argv[0]

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    chars = opt("--chars", os.path.join(MODELS, "Characters"))
    only = [g for g in opt("--only", ",".join(CLIPS)).split(",") if g]
    draft = "--draft" in argv
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = co.stage()
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = int(opt("--samples", "12" if draft else "32"))
    bpy.data.objects["Ground"].scale = (4, 4, 1)
    who = sorted({g.split(".")[0] for g in only} | ({"Pip"} if "Kit.PinBadge" in only else set()))
    models = {n: wr.import_model(os.path.join(chars, n), n, leaf_bones=True) for n in who}
    props = {}

    def prop(model):
        if model not in props:
            props[model] = load_prop(model)
        return props[model]
    extras = {}

    def extra(name, build):  # the stand-ins are built once (not on every frame) and hidden by stage()
        if name not in extras:
            extras[name] = build()
        return extras[name]
    tmp = os.path.join(out_dir, "_tile")
    count = [0]
    report = {}

    def hide_all():
        for m in models.values():
            for o in m["all"]:
                o.hide_render = True
        for holder, parts in props.values():
            holder.hide_render = True
            for o in parts.values():
                o.hide_render = True
        for o in extras.values():
            o.hide_render = True

    def show_model(n, on=True):
        for o in models[n]["all"]:
            o.hide_render = not on

    def show_prop(model, on=True):
        holder, parts = prop(model)
        holder.hide_render = not on
        for o in parts.values():
            o.hide_render = not on

    def set_pose(m, clip, frame):
        rig = m["rig"]
        rig.animation_data_create()
        act = m["actions"][clip]
        rig.animation_data.action = act
        lo, hi = int(act.frame_range[0]), int(act.frame_range[1])
        scene.frame_set(lo + min(frame, hi - lo))
        bpy.context.view_layer.update()

    def shot(location, target, lens, w, h, text="", size=0.03):
        count[0] += 1
        lab = None
        if text:
            scene.render.resolution_x, scene.render.resolution_y = w, h
            cam.data.lens = lens
            cam.location = Vector(location)
            cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
            lab = label(cam, text, size)
        px = co.render_view(cam, location, target, lens, w, h, f"{tmp}_{count[0]}.png")
        if lab:
            bpy.data.objects.remove(lab, do_unlink=True)
        return px

    def orbit(target, dist, yaw, pitch):
        a, e = math.radians(yaw), math.radians(pitch)
        return Vector(target) + dist * Vector((-math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))

    def row(tiles):
        r = np.concatenate(tiles, axis=1)
        if r.shape[1] < W:
            r = np.pad(r, ((0, 0), (0, W - r.shape[1]), (0, 0)), constant_values=0.07)
            r[:, :, 3] = 1.0
        return r[:, :W]

    # ---- staging per clip: called with the frame after the character is posed; places the props -------------------
    def stage_fold(frame):
        m = models["Pip"]
        holder, _parts = prop("LanternTable")
        holder.matrix_world = Matrix.Translation((0, -c01.FOLD_EDGE - 0.312, 0)) @ Matrix.Rotation(math.pi, 4, "Z")
        show_prop("LanternTable")
        paper = extra("paper", paper_square)
        lant, _lp = prop("PaperLanternBat")
        knuckle = world_bone(m, "Fingers_L")
        tip = knuckle.translation + knuckle.to_3x3() @ Vector((0, 0.03, 0))
        paper.hide_render = True
        show_prop("PaperLanternBat", False)
        if frame < 80:
            paper.hide_render = False
            paper.matrix_world = Matrix.Translation(c01.FOLD_PAPER + Vector((0, 0, 0.002)))
        elif frame < c01.FOLD_SHOW:
            paper.hide_render = False
            paper.matrix_world = Matrix.Translation(tip) @ Matrix.Rotation(math.radians(70), 4, "X") @ Matrix.Scale(0.45, 4)
        elif frame < c01.FOLD_SET_DOWN:
            show_prop("PaperLanternBat")
            lant.matrix_world = Matrix.Translation(tip)
        else:
            show_prop("PaperLanternBat")
            lay = c01.FOLD_LAY
            lant.matrix_world = (Matrix.Translation((lay.x, lay.y - 0.01, c01.TABLE_TOP + 0.06))
                                 @ Matrix.Rotation(math.radians(-90), 4, "X"))

    def stage_measure(frame):
        holder, _ = prop("PointyPrints")
        boot = c01.MEASURE_ANKLE
        holder.matrix_world = Matrix.Translation((boot.x + 0.17, boot.y - 0.053, 0.0)) @ Matrix.Rotation(math.pi, 4, "Z")
        show_prop("PointyPrints")

    paper_local = {}

    def stage_paper(frame, clip):
        m = models["June"]
        s = extra("stool", stool)
        s.hide_render = False
        holder, parts = prop("JuneStarPaper")
        show_prop("JuneStarPaper")
        hand = world_bone(m, "Hand_L")
        if "L" not in paper_local:
            set_pose(m, "StarPaper", 0)
            h0 = world_bone(m, "Hand_L")
            px, pn = c01.PAPER_X, c01.PAPER_NORMAL
            R = Matrix((px, -pn, px.cross(-pn))).transposed()
            M0 = Matrix.Translation(c01.PAPER_CENTRE) @ R.to_4x4()
            paper_local["L"] = h0.inverted() @ M0
            set_pose(m, clip, frame)
            hand = world_bone(m, "Hand_L")
        holder.matrix_world = hand @ paper_local["L"]

    def stage_hang(frame):
        m = models["June"]
        w = extra("window", window_ring)
        w.hide_render = False
        lant, _ = prop("PaperLanternBat")
        show_prop("PaperLanternBat", frame >= c01.HANG_SHOW)
        if frame < c01.HANG_RELEASE:
            k = world_bone(m, "Fingers_R")
            lant.matrix_world = Matrix.Translation(k.translation - Vector((0, 0, c01.HANG_RING_DROP)))
        else:
            lant.matrix_world = Matrix.Translation(c01.HANG_POINT)

    badge_local = {}

    def pip_idle(pip):
        """Pip loops Idle at the scene's frame (Kit's clip frame): a cyclic copy of the action, so posing Pip never
        moves the scene frame that Kit is evaluated at."""
        rig = pip["rig"]
        rig.animation_data_create()
        act = pip["actions"]["Idle"]
        if not any(m.type == "CYCLES" for fc in act.fcurves for m in fc.modifiers):
            for fc in act.fcurves:
                fc.modifiers.new("CYCLES")
        rig.animation_data.action = act
        scene.frame_set(scene.frame_current)
        bpy.context.view_layer.update()

    def stage_pin(frame):
        pip, kit = models["Pip"], models["Kit"]
        show_model("Pip")
        pip_at = Matrix.Translation((c01.KIT_RIGHT_OF_PIP, -c01.KIT_BEHIND_PIP, 0))
        place_pip(pip_at)
        pip_idle(pip)
        if os.environ.get("CASE01_HIT_DETAIL") and frame in (0, 76):
            for mm in (pip, kit):
                for n, vs, _t, _d in evaluated(mm["meshes"]):
                    print("[case01_pose_review] BBOX", frame, n, [round(min(v[i] for v in vs), 3) for i in range(3)],
                          [round(max(v[i] for v in vs), 3) for i in range(3)], flush=True)
        holder, parts = prop("DetectiveBadge")
        show_prop("DetectiveBadge")
        for step in ("BadgeStar2", "BadgeRibbon", "BadgeStar3", "BadgeRim"):
            if step in parts:
                parts[step].hide_render = True
        if "cape" not in badge_local:
            set_pose(kit, "PinBadge", c01.PIN_AT)
            pip_idle(pip)
            capeo = next(o for o in pip["meshes"] if o.name.startswith("Pip_Cape"))
            _n, vs, _t, _d = evaluated([capeo])[0]
            x0 = c01.KIT_RIGHT_OF_PIP
            band = [v for v in vs if abs(v.x - x0) < 0.04 and abs(v.z - c01.BADGE_HEIGHT) < 0.03]
            y = max(v.y for v in band)
            M = Matrix.Translation((x0, y + 0.001, c01.BADGE_HEIGHT)) @ Matrix.Rotation(math.pi, 4, "Z")
            badge_local["cape"] = world_bone(pip, "Cape_M1").inverted() @ M
            badge_local["hand"] = world_bone(kit, "Hand_L").inverted() @ M
            badge_local["spot"] = M.translation.copy()
            set_pose(kit, "PinBadge", frame)
            pip_idle(pip)
        if frame >= c01.PIN_AT:
            holder.matrix_world = world_bone(pip, "Cape_M1") @ badge_local["cape"]
        else:
            holder.matrix_world = world_bone(kit, "Hand_L") @ badge_local["hand"]

    def stage(key, frame):
        name, clip = key.split(".")
        if "Pip" in models and key != "Kit.PinBadge":
            place_pip(Matrix.Identity(4))
        for o in extras.values():
            o.hide_render = True
        for model in list(props):
            show_prop(model, False)
        if name == "Kit" and clip == "PinBadge":
            stage_pin(frame)
        elif clip == "FoldLantern":
            stage_fold(frame)
        elif clip == "Measure":
            stage_measure(frame)
        elif clip in ("StarPaper", "StarPaperLookUp"):
            stage_paper(frame, clip)
        elif clip == "HangLantern":
            stage_hang(frame)
        bpy.context.view_layer.update()

    def pose(key, frame):
        name, clip = key.split(".")
        set_pose(models[name], clip, frame)
        stage(key, frame)

    bases = {}
    for m in models.values():  # the roots' own placement, so Pip can be moved in front of Kit and back
        for o in m["all"]:
            if o.parent is None:
                bases[o.name] = o.matrix_world.copy()

    # Pip rides an empty: her FBX root is animated by each take, so moving the root itself would be undone by the
    # next frame change; the empty carries her in front of Aunt Kit (and back to the origin for her own clips).
    pip_place = None
    if "Pip" in models:
        pip_place = bpy.data.objects.new("PipPlace", None)
        scene.collection.objects.link(pip_place)
        for o in models["Pip"]["all"]:
            if o.parent is None:
                o.parent = pip_place
                o.matrix_parent_inverse = Matrix.Identity(4)
                o.matrix_basis = bases[o.name] if not (o.animation_data and o.animation_data.action) else o.matrix_basis

    def place_pip(M):
        pip_place.matrix_world = M
        bpy.context.view_layer.update()

    # ---- the numeric check ---------------------------------------------------------------------------------------
    def check(key):
        name, clip = key.split(".")
        m = models[name]
        g = CLIPS.get(key) or dict(rest=clip)  # a shipped clip (the baseline): against its own frame 0
        act = m["actions"][clip]
        length = int(act.frame_range[1] - act.frame_range[0])
        res = {"frames": length, "hand_hits": {}, "low": {}, "notes": []}
        table = table_box() if clip == "FoldLantern" else None
        table_tris = None
        if table is not None:
            table_tris = ([v.co.copy() for v in table.vertices], [tuple(p.vertices) for p in table.polygons])
        worst_low = 9.0
        for frame in range(0, length + 1, 1 if not draft else 3):
            pose(key, frame)
            meshes = evaluated(m["meshes"])
            hits = hand_hits(meshes)
            for S, n in hits.items():
                if n:
                    res["hand_hits"].setdefault(S, []).append((frame, n))
            low = min(min((v.z, n + ":" + d[i]) for i, v in enumerate(vs)) for n, vs, _t, d in meshes)
            if low[0] < -0.01:  # more than a centimetre into the floor
                res.setdefault("below_floor", []).append((frame, round(low[0], 3), low[1]))
            if low[0] < worst_low:
                worst_low = low[0]
                res["low_at"] = [frame, low[1]]
            if clip == "FoldLantern":
                pail = [x for x in meshes if x[0].startswith("Pip_Pail")]
                if pail:
                    pv = [(vs, tris) for _n, vs, tris, _d in pail]
                    a = BVHTree.FromPolygons(pv[0][0], pv[0][1], epsilon=0.0)
                    b = BVHTree.FromPolygons(table_tris[0], [list(t) for t in table_tris[1]], epsilon=0.0)
                    n = len(a.overlap(b))
                    if n:
                        res["notes"].append(f"frame {frame}: pail meets the table top ({n} pairs)")
                hits_t = hand_hits(meshes, extra=[table_tris])
                for S, n in hits_t.items():
                    if n > hits.get(S, 0):
                        res["notes"].append(f"frame {frame}: {S} hand into the table top ({n - hits.get(S, 0)} pairs)")
            if clip == "PinBadge":
                pip_meshes = evaluated([o for o in models["Pip"]["meshes"]])
                extra = [(vs, tris) for _n, vs, tris, _d in pip_meshes]
                kh = hand_hits(meshes, extra=extra)
                for S, n in kh.items():
                    if n > hits.get(S, 0):
                        res["notes"].append(f"frame {frame}: Kit's {S} hand into Pip ({n - hits.get(S, 0)} pairs)")
                if frame == c01.PIN_AT:
                    tip = world_bone(m, "Fingers_L")
                    tipp = tip.translation + tip.to_3x3() @ Vector((0, c01.PIN_GRIP, 0))
                    res["pin_tip_to_badge_m"] = round((tipp - badge_local["spot"]).length, 4)
            if clip == "HangLantern" and frame == c01.HANG_RELEASE:
                k = world_bone(m, "Fingers_R")
                res["ring_to_hook_m"] = round((k.translation - Vector((0, 0, c01.HANG_RING_DROP)) - c01.HANG_POINT).length, 4)
        res["low"] = round(worst_low, 4)
        # first and last frames against the rest loop's frame 0
        pose(key, 0)
        a = {b.name: b.matrix.copy() for b in m["rig"].pose.bones}
        pose(key, length)
        z = {b.name: b.matrix.copy() for b in m["rig"].pose.bones}
        set_pose(m, g["rest"], 0)
        r = {b.name: b.matrix.copy() for b in m["rig"].pose.bones}

        def gap(x, y):
            return max(max((x[b].translation - y[b].translation).length for b in x),
                       0.0) * 1000, max(math.degrees(x[b].to_quaternion().rotation_difference(y[b].to_quaternion()).angle)
                                        for b in x)
        res["start_vs_rest_mm_deg"] = [round(v, 3) for v in gap(a, r)]
        res["end_vs_rest_mm_deg"] = [round(v, 3) for v in gap(z, r)]
        print(f"[case01_pose_review] CHECK {key}: {json.dumps(res)}", flush=True)
        return res

    hide_all()
    lens = gv.game_lens(gv.PHONE[0] / gv.PHONE[1])
    for key in only:
        name, clip = key.split(".")
        g, m = CLIPS.get(key), models[name]
        if clip not in m["actions"]:
            print(f"[case01_pose_review] {name}.fbx has no {clip} take: skipped")
            continue
        hide_all()
        show_model(name)
        if "--no-check" not in argv:
            report[key] = check(key)
        if "--no-sheet" in argv or g is None:  # shipped clips named in --only get the check alone (a baseline)
            continue
        length = int(m["actions"][clip].frame_range[1] - m["actions"][clip].frame_range[0])
        target = Vector((0, -0.2 if name == "Kit" else 0, g["look"]))
        tw, th = (125, 200) if draft else (250, 400)
        rows = []
        for yaw, note in ((g["yaw1"], f"{name} {clip}  {length} frames at 30 fps"), (g["yaw2"], "")):
            tiles = []
            for i, frame in enumerate(g["frames"]):
                pose(key, frame)
                tiles.append(shot(orbit(target, g["dist"], yaw, 8), target, 85, tw, th,
                                  f"{frame}" + (f"  {note}" if i == 0 and note else ""), 0.075))
            rows.append(row(tiles))
        tiles = []
        for frame in (g["frames"][0], g["frames"][3], g["frames"][5], g["frames"][6]):
            pose(key, frame)
            if name == "Pip":
                look = Vector((0, 0, 0.9))
                at = orbit(look, gv.GAME_DISTANCE, 180 if clip == "Measure" else 160, gv.GAME_PITCH + 8)
            else:
                look = Vector((0, -0.3, 0.85))
                at = orbit(look, gv.GAME_DISTANCE, g["yaw2"] if name == "Kit" else -30, gv.GAME_PITCH + 8)
            tiles.append(shot(at, look, lens, tw * 2, int(th * 0.578), f"game camera  {frame}", 0.035))
        rows.append(row(tiles))
        tiles = []
        offset, clens = g["cam"]
        for frame in g["close"]:
            pose(key, frame)
            at = world_bone(m, g["follow"]).translation + Vector((0, 0, 0.1 if g["follow"] == "Head" else 0.0))
            tiles.append(shot(at + Vector(offset), at, clens, int(tw * 1.6), int(tw * 1.6), f"{frame}", 0.05))
        pose(key, length)
        tiles.append(shot(orbit(target, g["dist"], g["yaw1"], 8), target, 85, tw, th, f"last frame {length}", 0.075))
        set_pose(m, g["rest"], 0)
        stage(key, 0)
        tiles.append(shot(orbit(target, g["dist"], g["yaw1"], 8), target, 85, tw, th, f"{g['rest']} 0", 0.075))
        rows.append(row(tiles))
        out = os.path.join(out_dir, f"{name}_{clip}.png")
        co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
        print("[case01_pose_review] sheet ->", out, flush=True)
    if report:
        with open(os.path.join(out_dir, "case01_pose_check.json"), "w") as fh:
            json.dump(report, fh, indent=1)
    if "--regress" in argv:
        for name in [n for n in ("Pip", "June", "Kit") if n in models]:
            m = models[name]
            hide_all()
            show_model(name)
            target = Vector((0, 0, gv.LOOK[name]))
            tiles = []
            for i, (clip, frame) in enumerate(EXISTING[name]):
                set_pose(m, clip, frame)
                tiles.append(shot(orbit(target, gv.DIST[name], 25 if i % 2 == 0 else -40, 8), target, 85, 250, 400,
                                  f"{clip} {frame}", 0.075))
            rows = [row(tiles[i:i + 8]) for i in range(0, len(tiles), 8)]
            out = os.path.join(out_dir, f"{name}_existing_case01.png")
            co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
            print("[case01_pose_review] sheet ->", out, flush=True)


if __name__ == "__main__":
    main()
