"""Review sheet of the GAME versions of case 01's new objects: re-imports the FBX files written by
`env_export_case01.py` and renders them on the committed `Case01Props` / `Case01Yard` atlases with back-face culling on
(like URP Lit), every `*_Glow` part at the level `GlowLevels.IntensityFor` gives it in the game (read from
`GlowLevels.cs`), beside Pip and the shipped porch, Pip's house, the owl house, the lantern table and the hook, at the
placements proposed in `Case01Art.cs`, so size, findability and the brightness order can be judged at play distance.

Tiles (each also written as its own PNG next to the sheet):
  porch_play      the play camera on Pip's porch (C01Cutscenes.PorchPlayView): the star on her hook, the owl house far
  window_tele     the same eye zoomed 3x on the round window: the lamp card, June's hat peeking
  window_close    the round window close, the hat up and ducked (side by side)
  house_street    Pip's house from the street: the star, the lantern string with two small and the big lantern lit
  string_pair     the string unlit (top) and lit (bottom), front
  star_trio       the star at yaw 0, 45 and 90 (it sways on its ring)
  table_phone     the gameplay camera behind Pip at the lantern table with the star offcuts; table_close
  gate_phone      the gameplay camera behind Pip in the street, at the side gate (open, latch up) and the hedge
  passage         the play camera in the east yard, Pip beside the pumpkin bed facing the prints
  measure         Pip's boot print beside a pointy print, as the Measure beat frames it
  gate_states     the gate shut and latched / open with the latch up, close
  badge_play      the gameplay camera behind Pip: the badge on her cape; badge_close
  props           the orange scrap, June's star paper, the old drawing, the badge (lit like the porch)
  *_grey          greyscale of porch_play and gate_phone

Run: blender -b -t 2 --python tools/blender/env/case01_review.py -- out.png [draft|final] [models_dir] [tile ...]"""
import math
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
REPO = os.path.dirname(os.path.dirname(TOOLS))
for sub in ("env", "export", "style", "pip", "chars"):
    if os.path.join(TOOLS, sub) not in sys.path:
        sys.path.insert(0, os.path.join(TOOLS, sub))

import bpy
import numpy as np
from mathutils import Matrix, Vector

import case01 as c1
import env_export as ex
import env_game_review as gr
import env_lib as el
import lanterns_review as lr
import witness_review as wr
from env_lib import H, lin

ENV = ex.OUT_DIR
OURS = {c1.STAR, c1.SCRAP, c1.TABLE_SCRAPS, c1.STRING, c1.BADGE, c1.STAR_PAPER, c1.DRAWING, c1.WINDOW_CARD, c1.GATE, c1.HEDGE, c1.BED,
        c1.PRINTS, c1.BOOT}


def glow_levels():
    """GlowLevels.IntensityFor, read from the C# source so the review cannot drift from the game."""
    src = open(os.path.join(REPO, "Assets", "SpookyStreet", "Core", "World", "GlowLevels.cs")).read()
    consts = {k: float(v) for k, v in re.findall(r"public const float (\w+) = ([\d.]+)f;", src)}
    order = re.findall(r'StartsWith\("(\w+)".*?return (\w+);', src, re.S)

    def level(name):
        for prefix, const in order:
            if name.startswith(prefix):
                return consts[const]
        return consts["Default"]
    return level


LEVEL = glow_levels()

# --- placements (Unity x, y, z, yaw), mirrored from Case01Art.cs's proposals ------------------------------------------
PIP_HOUSE = (0.0, 0.0, -21.8, 180.0)
OWL_HOUSE = (0.0, 0.0, 13.0, 0.0)
WINDOW_CARD = (0.0, 4.3, 11.0, 0.0)  # the owl house's front wall plane: its origin (z 13) is 2 m behind it
STRING_AT = (0.0, 2.86, -16.34, 180.0)
GATE_AT = (6.0, 0.0, -17.5, 180.0)
HEDGES_AT = [(4.185, 0.0, -17.5, 180.0), (7.815, 0.0, -17.5, 180.0)]
BED_AT = (5.6, 0.0, -20.35, 90.0)
PRINTS_AT = (5.32, c1.SOIL_TOP + 0.0004, -20.3, 180.0)
# Pip in the east yard past the bed's end, facing north up the passage: the prints are left of her, clear of her
PASSAGE_AT = (6.3, 0.0, -21.3)
PASSAGE_YAW = 0.0
TABLE_AT = (30.0, 0.0, 30.0, 180.0)
PIP_AT_TABLE = (30.0, 0.0, 31.05)
LINEUP = (-30.0, 0.0, 30.0)


def place(p):
    return lr.to_scene(p)


HIDDEN = set()  # objects a state hides (an unlit lantern's glow, the other latch, a far LOD): `solo` keeps them hidden


class Scene(lr.Scene):
    def solo(self, names):
        super().solo(names)
        for o in HIDDEN:
            o.hide_render = True

    def load(self, model, place_, group, colour=None, scale=1.0):
        folder = self.folder if model in OURS else ENV
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, model + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        holder = bpy.data.objects.new(f"{model}_at", None)
        el.pm.link(holder)
        holder.matrix_world = (place_ if isinstance(place_, Matrix) else place(place_)) @ Matrix.Scale(scale, 4)
        self.groups.setdefault(group, []).append(holder)
        atlas = None
        for o in new:
            if o.type == "MESH" and o.data.materials and o.data.materials[0] is not None:
                n = o.data.materials[0].name.split(".")[0]
                if n != "Glow":
                    atlas = n
                    break
        parts = {}
        for o in new:
            if o.parent is None:
                o.parent = holder
            name = o.name.split(".")[0]
            parts[name] = o
            if o.type != "MESH":
                continue
            o.data.materials.clear()
            if name.endswith(ex.GLOW_SUFFIX):
                o.data.materials.append(self.material(folder, atlas, glow=LEVEL(name)))
            else:
                o.data.materials.append(self.material(folder, atlas))
            if name.endswith("_LOD1"):
                HIDDEN.add(o)
        bpy.context.view_layer.update()
        return parts


def pip_badge(sc, at, yaw, group, badge=True):
    """Pip in her idle pose with the badge on the back of her cape (on the cape's surface, at `c1`'s mount height)."""
    holder = lr.pip(sc, at, yaw, group)
    if not badge:
        return holder
    bpy.context.view_layer.update()
    cape = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.split(".")[0].endswith("_Cape") and el.top_of(o) is holder)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = cape.evaluated_get(dg)
    me = ev.to_mesh()
    inv = holder.matrix_world.inverted()
    pts = [inv @ (cape.matrix_world @ v.co) for v in me.vertices]
    ev.to_mesh_clear()
    band = [p for p in pts if abs(p.x) < 0.04 and abs(p.z - BADGE_Z) < 0.03]
    y = max(p.y for p in band)
    m = holder.matrix_world @ Matrix.Translation((0.0, y + 0.001, BADGE_Z)) @ Matrix.Rotation(math.pi, 4, "Z")
    badge_parts = sc.load(c1.BADGE, m, group)
    for step in c1.BADGE_STEPS[1:]:  # after case 01: the first star only
        show(badge_parts, step, False)
    return holder


BADGE_Z = 0.80  # the badge's centre on Pip's cape, from her soles (her shoulders' cape at 0.85, its hem lower)


def show(parts, name, on):
    o = parts.get(name)
    if o is not None:
        for x in [o] + list(o.children_recursive):
            (HIDDEN.discard if on else HIDDEN.add)(x)


def turn_leaf(parts, deg):
    leaf = parts[c1.GATE_LEAF]
    leaf.matrix_local = leaf.matrix_local @ Matrix.Rotation(math.radians(deg), 4, "Z")


def main():
    out, quality, rest = el.args()
    folder = rest[0] if rest and os.path.isdir(rest[0]) else ENV
    todo = [r for r in rest if not os.path.isdir(r)]
    final = quality == "final"
    bpy.ops.wm.read_factory_settings(use_empty=True)
    craft = el.EnvCraft(1.2)
    el.stage_ground(craft, 400.0, H(0x232041))
    cam = el.setup_render(samples=48 if final else 12, exposure=0.0)
    cam.data.clip_start = 0.02
    el.night_world(0.55, top=H(0x241B4A), horizon=H(0x4A3378))
    el.sun_light("Moon", (1.2, 2.2, -2.0), 1.4, (0.7, 0.74, 1.0), 6.0, 40.0)
    el.sun_light("Rim", (-2.2, -1.6, -1.2), 0.9, (0.6, 0.55, 1.0), 6.0, 40.0)
    sc = Scene(folder)

    # --- Pip's porch and house, the hook with the star, the string; the owl house far away with the card
    for model, p in lr.PORCH:
        parts = sc.load(model, p, "Porch")
        for name, o in parts.items():
            if name == "Lamp_Glow":
                c, _s = gr.centre(o)
                lr.lamp("Porch", c + Vector((0, 0, -0.6)), 70, (1.0, 0.74, 0.42), 0.12, True)
    sc.load("PipHouse", PIP_HOUSE, "Porch")
    hook = sc.load("LanternHook", lr.HOOK_AT, "Porch")
    hang = hook["LanternHang"].matrix_world.translation.copy()
    sc.load(c1.STAR, Matrix.Translation(hang) @ Matrix.Rotation(math.radians(-20), 4, "Z"), "Porch")
    string = sc.load(c1.STRING, STRING_AT, "Porch")
    for n in range(1, c1.STRING_COUNT + 1):  # two small and the big one lit, as after case 01
        show(string, c1.string_glow(n) + ex.GLOW_SUFFIX, n in (2, 3, 4))
    pip_badge(sc, (0.0, 0.6, -13.9), 0.0, "Porch")
    owl = sc.load("OwlHouse", OWL_HOUSE, "Porch")
    sc.load("OwlHouseDressing", OWL_HOUSE, "Porch")
    card = sc.load(c1.WINDOW_CARD, WINDOW_CARD, "Porch")
    for name, o in owl.items():
        if name.startswith("AtticWindow"):
            c, _s = gr.centre(o)
            lr.lamp("Porch", c + Vector((0, 0.6, 0)), 30, (1.0, 0.7, 0.4), 0.2)
    win = Vector((WINDOW_CARD[0], WINDOW_CARD[2], WINDOW_CARD[1]))

    # a second card beside, ducked, for the close pair (on its own wall-less stand)
    duck = sc.load(c1.WINDOW_CARD, (WINDOW_CARD[0] + 1.6, WINDOW_CARD[1], WINDOW_CARD[2] - 0.2, 0.0), "Window")
    duck[c1.WINDOW_HAT].matrix_local = duck[c1.WINDOW_HAT].matrix_local @ Matrix.Translation((0, 0, -c1.WINDOW_HAT_DUCK))

    # --- the string twice on a lineup: unlit and lit
    s_unlit = sc.load(c1.STRING, (LINEUP[0], 2.6, LINEUP[2], 180.0), "String")
    s_lit = sc.load(c1.STRING, (LINEUP[0], 1.55, LINEUP[2], 180.0), "String")
    for n in range(1, c1.STRING_COUNT + 1):
        show(s_unlit, c1.string_glow(n) + ex.GLOW_SUFFIX, False)
        show(s_lit, c1.string_glow(n) + ex.GLOW_SUFFIX, True)

    # --- three stars at 0, 45 and 90 degrees
    for k, yaw in enumerate((0.0, 45.0, 90.0)):
        sc.load(c1.STAR, (LINEUP[0] + 10.0 + 0.55 * (k - 1), 1.6, LINEUP[2], 180.0 + yaw), "Stars")

    # --- the lantern table with the offcuts
    sc.load("LanternTable", TABLE_AT, "Table")
    sc.load(c1.TABLE_SCRAPS, (TABLE_AT[0], 0.62, TABLE_AT[2], TABLE_AT[3]), "Table")
    pip_badge(sc, PIP_AT_TABLE, 180.0, "Table", badge=False)
    lr.lamp("Table", (TABLE_AT[0] + 2.2, TABLE_AT[2] + 1.5, 3.2), 60, (1.0, 0.74, 0.42), 0.12, True)

    # --- the side passage: house, gate (open, latch up), hedges, bed and prints; Pip in the street
    gate = sc.load(c1.GATE, GATE_AT, "Yard")
    turn_leaf(gate, -c1.GATE_OPEN_DEG)
    show(gate, c1.GATE_LATCH, False)
    for h in HEDGES_AT:
        sc.load(c1.HEDGE, h, "Yard")
    sc.load(c1.BED, BED_AT, "Yard")
    sc.load(c1.PRINTS, PRINTS_AT, "Yard")
    sc.load("PipHouse", PIP_HOUSE, "Yard")
    pip_badge(sc, (7.0, 0.0, -15.6), 180.0, "Yard")
    pip_badge(sc, PASSAGE_AT, PASSAGE_YAW, "Passage")
    for h in HEDGES_AT:
        sc.load(c1.HEDGE, h, "Passage")
    pg = sc.load(c1.GATE, GATE_AT, "Passage")
    turn_leaf(pg, -c1.GATE_OPEN_DEG)
    show(pg, c1.GATE_LATCH, False)
    sc.load(c1.BED, BED_AT, "Passage")
    sc.load(c1.PRINTS, PRINTS_AT, "Passage")
    sc.load("PipHouse", PIP_HOUSE, "Passage")
    lr.lamp("Passage", (8.5, -14.5, 3.6), 50, (1.0, 0.74, 0.42), 0.12, True)
    lr.lamp("Yard", (8.5, -14.5, 3.6), 50, (1.0, 0.74, 0.42), 0.12, True)  # a street lamp's spill
    # the measure close: a boot print beside the trail's middle print (Pip lifts her boot away to compare)
    pm = place(PRINTS_AT)
    sc.load(c1.BOOT, pm @ Matrix.Translation((c1.PRINT_GAIT + 0.13, 0.02, 0.0)), "Yard")
    pip_badge(sc, (5.32 + 0.4, c1.SOIL_TOP, -20.05), 240.0, "Measure", badge=False)
    sc.load("PipHouse", PIP_HOUSE, "Measure")
    sc.load(c1.BED, BED_AT, "Measure")
    sc.load(c1.PRINTS, PRINTS_AT, "Measure")
    sc.load(c1.BOOT, pm @ Matrix.Translation((c1.PRINT_GAIT + 0.13, 0.02, 0.0)), "Measure")
    lr.lamp("Measure", (8.5, -14.5, 3.6), 50, (1.0, 0.74, 0.42), 0.12, True)

    # --- the gate shut and open, side by side, close
    g0 = sc.load(c1.GATE, (LINEUP[0] + 20.0 - 0.8, 0.0, LINEUP[2], 0.0), "Gates")
    show(g0, c1.GATE_LATCH_UP, False)
    g1 = sc.load(c1.GATE, (LINEUP[0] + 20.0 + 0.9, 0.0, LINEUP[2], 0.0), "Gates")
    show(g1, c1.GATE_LATCH, False)
    turn_leaf(g1, -c1.GATE_OPEN_DEG)

    # --- Pip with the badge, alone
    pip_badge(sc, (LINEUP[0] + 30.0, 0.0, LINEUP[2]), 0.0, "Badge")

    # --- the small props on a board (lying or standing as in the game's beats)
    bx = LINEUP[0] + 40.0
    sc.load(c1.SCRAP, (bx - 0.36, 0.0, LINEUP[2], 200.0), "Props")
    sc.load(c1.STAR_PAPER, (bx - 0.05, 0.5, LINEUP[2], 180.0), "Props")
    sc.load(c1.DRAWING, (bx + 0.25, 0.5, LINEUP[2], 180.0), "Props")
    sc.load(c1.BADGE, (bx + 0.55, 0.5, LINEUP[2], 180.0), "Props", scale=1.0)
    sc.load(c1.BOOT, (bx - 0.36, 0.0, LINEUP[2] - 0.3, 180.0), "Props")
    lr.lamp("Props", (bx, LINEUP[2] + 1.4, 1.6), 25, (1.0, 0.8, 0.6), 0.2)

    lens = lr.game_lens(lr.PHONE[0] / lr.PHONE[1])
    k = 1.0 if final else 0.5
    tmp = os.path.splitext(out)[0]
    eye = lambda sp: Vector((sp[0], sp[2], sp[1]))
    porch_eye, porch_aim = eye((0.17, 2.18, -17.2)), eye((0.17, 1.48, -7.2))
    tele = 18.0 / math.tan(math.radians(25.0 / 3))  # a 3x zoom of the play camera's 50 degrees
    bx3 = Vector((bx, LINEUP[2], 0))
    views = {
        "porch_play": (porch_eye, porch_aim, lens, *lr.PHONE, ["Porch"]),
        "window_tele": (porch_eye, win, tele, 844, 390, ["Porch"]),
        "window_close": (win + Vector((0.0, -4.5, -0.4)), win + Vector((0, 0, -0.1)), 28, 1000, 420, ["Porch", "Window"]),
        "house_street": (eye((1.6, 1.6, -9.2)), eye((-0.2, 2.2, -16.5)), lens, *lr.PHONE, ["Porch"]),
        "string_pair": (Vector((LINEUP[0], LINEUP[2] + 4.6, 2.1)), Vector((LINEUP[0], LINEUP[2], 2.0)), 40, 1000, 520, ["String"]),
        "star_trio": (Vector((LINEUP[0] + 10.0, LINEUP[2] + 1.6, 1.42)), Vector((LINEUP[0] + 10.0, LINEUP[2], 1.36)), 40, 900, 420, ["Stars"]),
        "table_phone": (*lr.gameplay((PIP_AT_TABLE[0], 0.95, PIP_AT_TABLE[2]), 180.0), lens, *lr.PHONE, ["Table"]),
        "table_close": (Vector((TABLE_AT[0] - 0.9, TABLE_AT[2] + 1.3, 1.5)), Vector((TABLE_AT[0], TABLE_AT[2], 0.66)), 40, 844, 560, ["Table"]),
        "gate_phone": (*lr.gameplay((7.0, 0.95, -15.6), 180.0), lens, *lr.PHONE, ["Yard"]),
        "passage": (*lr.gameplay((PASSAGE_AT[0], 0.95, PASSAGE_AT[2]), PASSAGE_YAW, 18.0), lens, *lr.PHONE, ["Passage"]),
        "measure": (eye((6.05, 1.25, -20.75)), eye((5.36, 0.05, -20.3)), 32, 844, 560, ["Measure"]),
        "gate_states": (Vector((LINEUP[0] + 20.0, LINEUP[2] - 3.6, 1.3)), Vector((LINEUP[0] + 20.0, LINEUP[2], 0.6)), 40, 1000, 520, ["Gates"]),
        "badge_play": (*lr.gameplay((LINEUP[0] + 30.0, 0.95, LINEUP[2]), 0.0), lens, *lr.PHONE, ["Badge"]),
        "badge_close": (Vector((LINEUP[0] + 30.0 + 0.25, LINEUP[2] - 0.9, 1.05)), Vector((LINEUP[0] + 30.0, LINEUP[2] + 0.05, 0.8)), 40, 600, 600, ["Badge"]),
        "props": (bx3 + Vector((0.1, 1.15, 0.85)), bx3 + Vector((0.1, 0.0, 0.36)), 40, 1000, 560, ["Props"]),
    }
    tiles = {}
    world = bpy.context.scene.world.node_tree.nodes["Background"]
    for name, (loc, target, lns, w, h, groups) in views.items():
        if todo and name not in todo:
            continue
        sc.solo(groups)
        world.inputs[1].default_value = 0.55
        tiles[name] = el.render_view(cam, loc, target, lns, int(w * k), int(h * k), f"{tmp}_{name}.png")
        el.co.save_sheet(tiles[name], f"{tmp}_{name}.png")
        print("rendered", name, flush=True)
    for name in ("porch_play", "gate_phone", "passage"):
        if name in tiles:
            tiles[name + "_grey"] = lr.grey(tiles[name])
    order = [["porch_play", "window_tele"], ["house_street", "porch_play_grey"], ["window_close", "star_trio"], ["string_pair"],
             ["table_phone", "table_close"], ["gate_phone", "gate_phone_grey"], ["passage", "passage_grey"], ["measure"], ["gate_states"],
             ["badge_play", "badge_close"], ["props"]]
    rows = []
    for row in order:
        got = [tiles[n] for n in row if n in tiles]
        if got:
            hh = max(t.shape[0] for t in got)
            rows.append(np.concatenate([el.pad(t, t.shape[1], hh) for t in got], axis=1))
    width = max(r.shape[1] for r in rows)
    rows = [el.pad(r, width, r.shape[0]) for r in rows]
    el.co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
    print("case 01 review sheet ->", out)


if __name__ == "__main__":
    main()
