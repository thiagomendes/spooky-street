"""Review sheet and picker pictures of the GAME versions of the pumpkin carving art: re-imports the FBX files written
by `env_export_pumpkin.py` and renders them on the committed `PumpkinCarving` atlas with back-face culling on (like
URP Lit), the cut-outs at the street jack-o'-lanterns' level (`GlowLevels.JackFace`), beside Pip and a shipped
jack-o'-lantern so the brightness and size can be judged.

  sheet  rows: the four faces lit, front and three-quarter; the table with the pumpkin at each step (waiting, lid off
         and pulp scooped into the bowl, the face drawn, cut and dark, lit) with the tools; Pip at the table from the
         gameplay camera; the tools close; the lit pumpkin on Pip's porch steps from the path.
  tiles  the picker's pictures, 256 x 256, transparent: `pumpkin_face_<id>.png`, a lit pumpkin with that face and an
         ink outline (drawn as they are: `Image.color` white).

Run: blender -b -t 2 --python tools/blender/env/pumpkin_carving_review.py -- sheet out.png [draft|final] [models_dir]
     blender -b -t 2 --python tools/blender/env/pumpkin_carving_review.py -- tiles [out_dir] [models_dir]"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
for sub in ("env", "export", "style", "pip", "chars"):
    if os.path.join(TOOLS, sub) not in sys.path:
        sys.path.insert(0, os.path.join(TOOLS, sub))

import bpy
import numpy as np
from mathutils import Matrix, Vector

import env_export as ex
import env_lib as el
import lanterns_review as lr
import lanterns_tiles as lt
import pumpkin_carving as pc
from env_lib import H

ATLAS = "PumpkinCarving"
JACK = 1.8  # GlowLevels.JackFace
DARK_CUT = H(0x3A1E14)  # a cut that is not lit yet: the dark inside (PumpkinCarvingArt.DarkCutRgb)
OURS = (pc.PUMPKIN, pc.TABLE, pc.KNIFE, pc.SPOON, pc.PEN)
TILES = os.path.join(ex.REPO, "Assets", "SpookyStreet", "Content", "Resources", "UI", "PumpkinPicker")

# Unity placements (x, y up, z, yaw) as the game sets them (Core PumpkinCarvingLayout), moved to a stage near 0.
TABLE_AT = (0.0, 0.0, 0.0, 0.0)
PUMPKIN_ON_TABLE = (0.0, pc.TABLE_TOP + 0.002, 0.0, 0.0)
PIP_AT = (0.0, 0.0, -0.66)
STEPS = [("Kit_Floor", (-1.0, 0.0, -13.0, 180.0)), ("Kit_Floor", (1.0, 0.0, -13.0, 180.0)), ("Kit_Steps", (0.0, 0.0, -13.0, 180.0)),
         ("Kit_Rail", (-1.95, 0.6, -14.0, 90.0)), ("Kit_Rail", (1.95, 0.6, -14.0, 90.0)), ("Crate", (-1.4, 0.6, -13.45, 15.0)),
         ("CandyBowl", (-1.4, 1.21, -13.45, -20.0)), ("Pumpkin", (1.35, 0.0, -11.7, 0.0)), ("JackOLantern", (1.8, 0.0, -11.25, -15.0))]
PIP_PUMPKIN_AT = (0.62, 0.4, -12.86, 165.0)  # PumpkinCarvingLayout.StepPumpkin*


class Scene:
    def __init__(self, folder):
        self.folder, self.mats, self.groups = folder, {}, {}

    def material(self, folder, atlas, glow=0.0, flat=None):
        key = (folder, atlas, glow, flat)
        if key not in self.mats:
            if flat is not None:
                mat = bpy.data.materials.new(f"Flat_{flat}")
                mat.use_nodes = True
                mat.use_backface_culling = True
                bsdf = mat.node_tree.nodes["Principled BSDF"]
                bsdf.inputs["Base Color"].default_value = el.lin(flat)
                bsdf.inputs["Roughness"].default_value = 0.9
                self.mats[key] = mat
            else:
                self.mats[key] = lr.lit_material(folder, atlas, glow=glow)
        return self.mats[key]

    def load(self, model, place, group, face=None, step="lit"):
        """Import a model at a Unity placement. `face`/`step` pick what a pumpkin shows: "waiting" (lid on, nothing
        drawn), "open" (lid off, pulp in), "scooped", "drawn", "cut" (dark holes), "lit" (lid back, holes glowing)."""
        ours = model in OURS
        folder = self.folder if ours else ex.OUT_DIR
        atlas = ATLAS if ours else "Env"
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, model + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        holder = bpy.data.objects.new(f"{model}_at", None)
        el.pm.link(holder)
        holder.matrix_world = lr.to_scene(place)
        self.groups.setdefault(group, []).append(holder)
        parts = {}
        for o in new:
            if o.parent is None:
                o.parent = holder
            parts[o.name.split(".")[0]] = o
        bpy.context.view_layer.update()
        for name, o in list(parts.items()):
            if o.type != "MESH":
                continue
            o.data.materials.clear()
            glow = name.endswith(ex.GLOW_SUFFIX)
            if model == pc.PUMPKIN and not self.shown(name, face, step):
                bpy.data.objects.remove(o, do_unlink=True)
                del parts[name]
                continue
            if model == pc.PUMPKIN and glow and step != "lit":
                o.data.materials.append(self.material(folder, atlas, flat=DARK_CUT))
            elif glow:
                o.data.materials.append(self.material(folder, atlas, glow=JACK if name.startswith("Face") else 1.3))
            else:
                o.data.materials.append(self.material(folder, atlas))
        if model == pc.PUMPKIN and pc.LID in parts and step in ("open", "scooped", "drawn", "cut"):
            # set aside on the table, upside down, beside the pumpkin
            lid = parts[pc.LID]
            base = holder.matrix_world.translation
            lid.parent = None
            lid.matrix_world = Matrix.Translation(base + Vector((-0.27, 0.1, 0.105))) @ Matrix.Rotation(math.radians(180), 4, "X")
        bpy.context.view_layer.update()
        return parts

    @staticmethod
    def shown(name, face, step):
        if name == pc.PULP:
            return step in ("waiting", "open", "lit") and step != "lit"
        if name.startswith("Ink"):
            return face is not None and name.startswith(pc.ink_name(face, 0)[:-1]) and step == "drawn"
        if name.startswith("Face"):
            return face is not None and name.startswith(pc.cut_tag(face, 0)[:-1]) and step in ("cut", "lit")
        return True

    def solo(self, names):
        keep = {h for g in names for h in self.groups.get(g, [])}
        for o in bpy.data.objects:
            top = el.top_of(o)
            if o.type in ("MESH", "EMPTY", "ARMATURE"):
                o.hide_render = not (top in keep or top.name == "Stage")
            elif o.type == "LIGHT" and o.data.type == "POINT":
                o.hide_render = not any(o.name.startswith(g + "_") for g in names)


def candle(group, at, energy=4.0):
    el.point_light(f"{group}_candle", Vector((at[0], at[2], at[1] + pc.CENTRE_Z)), energy, (1.0, 0.65, 0.3), 0.04, False)


def sheet(out, quality, folder):
    final = quality == "final"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    craft = el.EnvCraft(1.2)
    el.stage_ground(craft, 400.0, H(0x232041))
    cam = el.setup_render(samples=48 if final else 16)
    cam.data.clip_start = 0.02
    el.night_world(0.55, top=H(0x241B4A), horizon=H(0x4A3378))
    el.sun_light("Moon", (1.2, 2.2, -2.0), 1.4, (0.7, 0.74, 1.0), 6.0, 40.0)
    el.sun_light("Rim", (-2.2, -1.6, -1.2), 0.9, (0.6, 0.55, 1.0), 6.0, 40.0)
    sc = Scene(folder)
    # Row 1: the four faces lit, and a shipped jack-o'-lantern beside them for size and brightness.
    for i, face in enumerate(pc.FACES):
        at = (20.0 + 0.5 * i, 0.0, 0.0, 0.0)
        sc.load(pc.PUMPKIN, at, "Faces", face, "lit")
        candle("Faces", at, 1.2)
    sc.load("JackOLantern", (22.15, 0.0, 0.05, 0.0), "Faces")
    # Row 2: the table at each step (one table per step, side by side).
    steps = ["waiting", "open", "drawn", "cut", "lit"]
    for i, step in enumerate(steps):
        x = 40.0 + 1.4 * i
        g = "Step_" + step
        parts = sc.load(pc.TABLE, (x, 0.0, 0.0, 0.0), g)
        if step == "waiting" and pc.BOWL_PULP in parts:
            bpy.data.objects.remove(parts[pc.BOWL_PULP], do_unlink=True)
        at = (x, pc.TABLE_TOP + 0.002, 0.0, 0.0)
        sc.load(pc.PUMPKIN, at, g, "happy", step)
        if step == "lit":
            candle(g, at, 1.2)
        if step == "open":
            sc.load(pc.SPOON, (x - 0.12, pc.TABLE_TOP + 0.3, -0.16, 0.0), g)
        if step == "drawn":
            sc.load(pc.PEN, (x + 0.18, pc.TABLE_TOP + 0.016, -0.14, 0.0), g)
        if step == "cut":
            sc.load(pc.KNIFE, (x + 0.2, pc.TABLE_TOP + 0.26, 0.02, 0.0), g)
        el.point_light(f"{g}_lamp", Vector((x + 1.4, -1.2, 2.6)), 40, (1.0, 0.74, 0.42), 0.12, True)
    # Row 3: Pip at the table (gameplay camera), the tools close.
    sc.load(pc.TABLE, (60.0, 0.0, 0.0, 0.0), "Pip")
    sc.load(pc.PUMPKIN, (60.0, pc.TABLE_TOP + 0.002, 0.0, 0.0), "Pip", "cheeky", "drawn")
    lr.pip(sc, (60.0 + PIP_AT[0], 0.0, PIP_AT[2]), 0.0, "Pip")
    el.point_light("Pip_lamp", Vector((61.6, -1.0, 2.8)), 50, (1.0, 0.74, 0.42), 0.12, True)
    for i, model in enumerate((pc.KNIFE, pc.SPOON, pc.PEN)):
        sc.load(model, (80.0 + 0.12 * i, 0.06, 0.0, 0.0), "Tools")
    # Row 4: Pip's porch steps with her pumpkin lit.
    for model, place in STEPS:
        sc.load(model, place, "Porch")
    sc.load(pc.PUMPKIN, PIP_PUMPKIN_AT, "Porch", "surprised", "lit")
    candle("Porch", PIP_PUMPKIN_AT, 1.2)
    el.point_light("Porch_jack", Vector((1.8, -11.25, 0.35)), 6, (1.0, 0.65, 0.35), 0.1, False)
    lens = lr.game_lens(lr.PHONE[0] / lr.PHONE[1])
    k = 1.0 if final else 0.6
    views = {
        "faces": (Vector((20.85, -2.3, 0.55)), Vector((20.85, 0.0, 0.17)), 40, 1200, 480, ["Faces"]),
        "faces_side": (Vector((22.3, -1.8, 0.8)), Vector((20.85, 0.0, 0.17)), 40, 1200, 480, ["Faces"]),
    }
    for i, step in enumerate(steps):
        x = 40.0 + 1.4 * i
        views["step_" + step] = (Vector((x - 0.25, -1.25, 1.25)), Vector((x, 0.0, 0.62)), 40, 420, 420, ["Step_" + step])
    views["pip_phone"] = (*lr.gameplay((60.0, 0.95, PIP_AT[2]), 0.0, 14.0, 2.6), lens, *lr.PHONE, ["Pip"])
    views["tools"] = (Vector((80.12, -0.6, 0.12)), Vector((80.12, 0.0, 0.09)), 50, 420, 420, ["Tools"])
    views["porch_path"] = (*lr.gameplay((0.4, 1.0, -9.8), 180.0, 12.0), lens, *lr.PHONE, ["Porch"])
    views["porch_close"] = (Vector((1.0, -11.6, 0.95)), Vector((0.62, -12.86, 0.55)), 40, 600, 420, ["Porch"])
    tiles = {}
    tmp = os.path.splitext(out)[0]
    for name, (loc, target, lns, w, h, groups) in views.items():
        sc.solo(groups)
        tiles[name] = el.render_view(cam, loc, target, lns, int(w * k), int(h * k), f"{tmp}_{name}.png")
        print("rendered", name, flush=True)
    order = [["faces"], ["faces_side"], ["step_" + s for s in steps], ["pip_phone", "tools"], ["porch_path", "porch_close"]]
    rows = []
    for row in order:
        got = [tiles[n] for n in row if n in tiles]
        hh = max(t.shape[0] for t in got)
        rows.append(np.concatenate([el.pad(t, t.shape[1], hh) for t in got], axis=1))
    width = max(r.shape[1] for r in rows)
    rows = [el.pad(r, width, r.shape[0]) for r in rows]
    el.co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
    print("pumpkin carving review sheet ->", out)


def tiles(out, folder, size=256):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = el.setup_render(samples=32)
    scene = bpy.context.scene
    scene.render.film_transparent = True
    scene.eevee.use_gtao = False
    el.night_world(0.8, top=(0.8, 0.8, 0.9), horizon=(0.8, 0.8, 0.9))
    el.sun_light("Key", (0.6, 1.5, -1.0), 2.2, (1.0, 0.95, 0.9), 6.0, 10.0)
    os.makedirs(out, exist_ok=True)
    sc = Scene(folder)
    inner = int(size - 2 * (lt.OUTLINE + 4))
    for face in pc.FACES:
        before = set(bpy.data.objects)
        sc.load(pc.PUMPKIN, (0.0, 0.0, 0.0, 0.0), "Tile", face, "lit")
        new = [o for o in bpy.data.objects if o not in before]
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == "MESH" for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        centre = (lo + hi) / 2
        span = max(hi.x - lo.x, hi.z - lo.z) * size / inner
        loc = centre + 3.0 * Vector((0.0, -1.0, 0.1))
        px = el.render_view(cam, loc, centre, 50, size, size, os.path.join(out, "_tmp.png"), ortho=span * 1.02)
        el.co.save_sheet(lt.outlined(px, size), os.path.join(out, f"pumpkin_face_{face}.png"))
        for o in new:
            bpy.data.objects.remove(o, do_unlink=True)
        print("tile", face, flush=True)
    tmp = os.path.join(out, "_tmp.png")
    if os.path.exists(tmp):
        os.remove(tmp)


def main():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    mode = rest[0] if rest else "sheet"
    if mode == "tiles":
        out = rest[1] if len(rest) > 1 else TILES
        folder = rest[2] if len(rest) > 2 else ex.OUT_DIR
        tiles(out, folder)
        return
    out = rest[1]
    quality = rest[2] if len(rest) > 2 else "draft"
    folder = rest[3] if len(rest) > 3 else ex.OUT_DIR
    sheet(out, quality, folder)


if __name__ == "__main__":
    main()
