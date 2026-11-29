"""Review sheets of crowd kit v2, rendered from the EXPORTED FBX files and their atlases (the files the game loads),
beside Pip's committed model (docs/living-street-crowd-art.md "Kit v2").

    blender -b -t 2 --python tools/blender/crowd/crowd_v2_review.py -- <out_dir> [--crowd DIR] [--samples 24]
                                                                       [--bodies CrowdOlder,...] [--no-lineup]
                                                                       [--clips Walker,...] [--residents]

Sheets:
  v2_lineup_<Body>.png     every v2 walker and resident of the body with Pip: the GAMEPLAY camera (3.8 m, 50 degrees,
                           phone frame) from the front and from behind in the review light, from behind and from the
                           front in a night light matched to the capture frames (crowd_fix_review.Lights), the greyscale
                           of the night back view, the LOD1 meshes at 12 m, and the close lineup front and back at night
  v2_clips_<Walker>.png    every clip of the body on one walker: Walk (eight frames, front three-quarter and profile,
                           four from behind), Wave, Talk, HoldPail and Cheer (child bodies) or GiveTreat and OpenDoorPeek
                           (grown-ups), WalkStart and WalkStop in profile, Idle with the blink, and each one-shot's last
                           frame beside Idle frame 0
  v2_residents.png         the named residents close, front, back and profile, at night
"""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
for sub in ("style", "pip", "chars", "export", "crowd"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import costume as co  # noqa: E402
import crowd_fix_review as fr  # noqa: E402
import crowd_kit as kit  # noqa: E402
import crowd_review as cr  # noqa: E402
import witness_review as wr  # noqa: E402
from pip_review import label  # noqa: E402

W = cr.W
GAME_DISTANCE, GAME_PITCH = cr.GAME_DISTANCE, cr.GAME_PITCH
PHONE = cr.PHONE


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out_dir = argv[0]

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    folder = opt("--crowd", os.path.join(wr.MODELS, "Characters", "Crowd"))
    bodies = [b for b in opt("--bodies", ",".join(kit.V2_BODIES)).split(",") if b]
    clip_walkers = [w for w in opt("--clips", "").split(",") if w]
    recipes = {**kit.V2_WALKERS, **kit.RESIDENTS}
    cr.RECIPES.update(recipes)
    os.makedirs(out_dir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = co.stage(lineup=True)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = int(opt("--samples", "24"))
    lights = fr.Lights()
    tmp = os.path.join(out_dir, "_tile")
    count = [0]

    def shot(location, target, lens, w, h, text="", size=0.03):
        count[0] += 1
        lab = None
        if text:
            cam.location = Vector(location)
            cam.data.lens = lens
            scene.render.resolution_x, scene.render.resolution_y = w, h
            cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
            lab = label(cam, text, size)
        px = co.render_view(cam, location, target, lens, w, h, f"{tmp}_{count[0]}.png")
        if lab:
            bpy.data.objects.remove(lab, do_unlink=True)
        return px

    mats = {b: cr.crowd_material(folder, kit.ATLAS[b]) for b in kit.V2_BODIES}
    pip = wr.import_model(os.path.join(wr.MODELS, "Characters", "Pip"), "Pip", leaf_bones=True)
    phone_lens = cr.game_lens(PHONE[0] / PHONE[1])
    loaded = []

    def show(visible):
        for m in loaded + [pip]:
            for o in m["all"]:
                o.hide_render = m not in visible

    def grey(px):
        g = px.copy()
        y = 0.299 * g[:, :, 0] + 0.587 * g[:, :, 1] + 0.114 * g[:, :, 2]
        g[:, :, 0] = g[:, :, 1] = g[:, :, 2] = y
        return g

    for body in bodies if "--no-lineup" not in argv else []:
        ids = [w for w, r in recipes.items() if r[0] == body]
        models = [cr.walker(folder, w, mats[body]) for w in ids]
        loaded.extend(models)
        adult = kit.kind(body) == "adult"
        spacing = 0.86 if adult else 0.74
        n = len(models) + 1
        xs = [(i - (n - 1) / 2) * spacing for i in range(n)]
        lineup = models[:n // 2] + [pip] + models[n // 2:]
        for m, x in zip(lineup, xs):
            cr.place(m, x)
            cr.set_pose(m, "Idle", 0)
        show(lineup)
        look = Vector((0, 0, 0.9 if adult else 0.66))
        dist = GAME_DISTANCE * (1.0 + 0.09 * max(0, n - 9))
        rows = []
        lights.set(False)
        front = shot(cr.orbit(look, dist, 0, GAME_PITCH + 8), look, phone_lens, *PHONE,
                     f"{body}: gameplay camera, front, review light", 0.03)
        for m in lineup:
            cr.turn(m, 180)
        back = shot(cr.orbit(look, dist, 0, GAME_PITCH + 8), look, phone_lens, *PHONE, "from behind, review light", 0.03)
        rows.append(cr.row([front, back]))
        lights.set(True)
        back_n = shot(cr.orbit(look, dist, 0, GAME_PITCH + 8), look, phone_lens, *PHONE, "from behind, night light", 0.03)
        for m in lineup:
            cr.turn(m, 0)
        front_n = shot(cr.orbit(look, dist, 0, GAME_PITCH + 8), look, phone_lens, *PHONE, "front, night light", 0.03)
        rows.append(cr.row([back_n, front_n]))
        lods = [cr.walker(folder, w, mats[body], lod1=True) for w in ids]
        loaded.extend(lods)
        lineup_lo = lods[:n // 2] + [pip] + lods[n // 2:]
        for m, x in zip(lineup_lo, xs):
            cr.place(m, x)
            cr.set_pose(m, "Walk", 6)
        show(lineup_lo)
        lights.set(False)
        far = shot(cr.orbit(look, 12.0, 0, GAME_PITCH + 8), look, phone_lens, *PHONE, "LOD1 at 12 m, Walk 6", 0.03)
        rows.append(cr.row([grey(back_n), far]))
        show(lineup)
        lights.set(True)
        mid = Vector((0, 0, 1.0 if adult else 0.72))
        close_f = shot(cr.orbit(mid, 2.2 * n * spacing, 0, 3), mid, 66, W, 640,
                       "close, night: " + ", ".join(m.get("id", "Pip") for m in lineup), 0.018)
        close_b = shot(cr.orbit(mid, 2.2 * n * spacing, 180, 3), mid, 66, W, 640, "close from behind, night", 0.02)
        rows += [close_f, close_b]
        info = "  ".join(f"{m['id']} {m['tris']}/{lo['tris']}" for m, lo in zip(models, lods))
        print("[crowd_v2_review] triangles LOD0/LOD1:", info)
        out = os.path.join(out_dir, f"v2_lineup_{body}.png")
        co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
        print("[crowd_v2_review] sheet ->", out)
        for m in models + lods:
            for o in m["all"]:
                o.hide_render = True

    for wid in clip_walkers:
        body = recipes[wid][0]
        m = cr.walker(folder, wid, mats[body])
        loaded.append(m)
        cr.place(m, 0)
        show([m])
        lights.set(False)
        adult = kit.kind(body) == "adult"
        tall = kit.kind(body) == "older"
        look = Vector((0, 0, 0.95 if adult else 0.72 if tall else 0.58))
        dist = 5.0 if adult else 4.0 if tall else 3.4
        rows = []
        n = cr.clip_len(m, "Walk")
        frames = [round(i * n / 8) for i in range(8)]
        for yaw, note in ((28, f"{wid}  Walk {n} frames"), (90, "profile")):
            tiles = []
            for i, f in enumerate(frames):
                cr.set_pose(m, "Walk", f)
                tiles.append(shot(cr.orbit(look, dist, yaw, 6), look, 85, 211, 330,
                                  f"{f}" + (f"  {note}" if i == 0 else ""), 0.07))
            rows.append(cr.row(tiles))
        tiles = []
        for f in frames[::2]:
            cr.set_pose(m, "Walk", f)
            tiles.append(shot(cr.orbit(look, dist, 160, 6), look, 85, 211, 330, f"back {f}", 0.07))
        rows.append(cr.row(tiles))
        one_shots = ["Wave"] + (["GiveTreat", "OpenDoorPeek"] if adult else ["HoldPail", "Cheer"])
        for clip in one_shots + ["Talk"]:
            L = cr.clip_len(m, clip)
            tiles = []
            for k in range(8):
                f = round(k * L / 7)
                cr.set_pose(m, clip, f)
                yaw = 20 if k % 2 == 0 else 70
                tiles.append(shot(cr.orbit(look, dist, yaw, 6), look, 85, 211, 330,
                                  f"{clip} {f}" + (f" ({L})" if k == 0 else ""), 0.07))
            rows.append(cr.row(tiles))
        tiles = []
        for clip in ("WalkStart", "WalkStop"):
            L = cr.clip_len(m, clip)
            for f in (0, L // 3, 2 * L // 3, L):
                cr.set_pose(m, clip, f)
                tiles.append(shot(cr.orbit(look, dist, 90, 4), look, 85, 211, 330, f"{clip} {f}", 0.07))
        rows.append(cr.row(tiles))
        tiles = []
        head = m["rig"].matrix_world @ m["rig"].pose.bones["Head"].head
        for clip, f, note in (("Idle", 0, "face"), ("Idle", 52, "blink")):
            cr.set_pose(m, clip, f)
            head = m["rig"].matrix_world @ m["rig"].pose.bones["Head"].head
            at = head + Vector((0, 0, 0.1 if adult else 0.09))
            tiles.append(shot(at + Vector((0.12, -1.0, 0.05)), at, 120, 211, 330, note, 0.07))
        for clip in one_shots:
            cr.set_pose(m, clip, cr.clip_len(m, clip))
            tiles.append(shot(cr.orbit(look, dist, 20, 6), look, 85, 211, 330, f"{clip} last", 0.07))
        cr.set_pose(m, "Idle", 0)
        tiles.append(shot(cr.orbit(look, dist, 20, 6), look, 85, 211, 330, "Idle 0", 0.07))
        rows.append(cr.row(tiles))
        out = os.path.join(out_dir, f"v2_clips_{wid}.png")
        co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
        print("[crowd_v2_review] sheet ->", out, "tris", m["tris"])
        for o in m["all"]:
            o.hide_render = True

    if "--residents" in argv:
        res = [cr.walker(folder, w, mats[r[0]]) for w, r in kit.RESIDENTS.items()]
        loaded.extend(res)
        show(res)
        lights.set(True)
        xs = [(i - (len(res) - 1) / 2) * 0.9 for i in range(len(res))]
        for m, x in zip(res, xs):
            cr.place(m, x)
            cr.set_pose(m, "Idle", 0)
        mid = Vector((0, 0, 0.9))
        rows = []
        for yaw, note in ((0, "the named residents at night: front"), (180, "from behind"), (90, "profile")):
            for m in res:
                cr.turn(m, yaw if yaw != 90 else 90)
            rows.append(shot(cr.orbit(mid, 10.5, 0, 4), mid, 50, W, 560, note + ": " + ", ".join(kit.RESIDENTS), 0.018))
        out = os.path.join(out_dir, "v2_residents.png")
        co.save_sheet(np.concatenate(rows[::-1], axis=0), out)
        print("[crowd_v2_review] sheet ->", out)


if __name__ == "__main__":
    main()
