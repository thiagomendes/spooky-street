"""Quick shape preview of crowd kit v2 recipes, BEFORE the bake (docs/living-street-crowd-art.md "Kit v2").

    blender -b -t 2 --python tools/blender/crowd/crowd_v2_preview.py -- <out.png> --body CrowdOlder [--only A,B]

Builds the body's parts (crowd_build.py, the craft materials as they are before baking), stands each recipe of that
body in a row in the review stage, and renders it from the front, from behind and in profile. It is for catching
shape mistakes in seconds; the review sheets of record are rendered from the exported FBX (crowd_v2_review.py).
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
import craft as craft_lib  # noqa: E402
import crowd_export as ex  # noqa: E402
import crowd_kit as kit  # noqa: E402


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out = argv[0]

    def opt(name, default):
        return argv[argv.index(name) + 1] if name in argv else default
    body = opt("--body", kit.OLDER_BODY)
    recipes = {w: r for w, r in {**kit.V2_WALKERS, **kit.RESIDENTS}.items() if r[0] == body}
    only = [w for w in opt("--only", ",".join(recipes)).split(",") if w]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    craft = craft_lib.Craft(1.0)
    _builders, parts = ex.build_all(craft, (body,))
    by_name = {p.name: p for p in parts}
    cam = co.stage(lineup=True)
    scene = bpy.context.scene
    scene.eevee.taa_render_samples = 16
    adult = kit.kind(body) == "adult"
    spacing = 0.95 if adult else 0.72
    n = len(only)
    groups = []
    for i, wid in enumerate(only):
        x = (i - (n - 1) / 2) * spacing
        objs = []
        for name in recipes[wid][1]:
            for src, _rule in by_name[name].pieces:
                o = src.copy()
                o.data = src.data
                scene.collection.objects.link(o)
                objs.append(o)
        pivot = bpy.data.objects.new("P_" + wid, None)
        scene.collection.objects.link(pivot)
        for o in objs:
            o.parent = pivot
        pivot.location = (x, 0, 0)
        groups.append(pivot)
    for part in parts:
        for src, _rule in part.pieces:
            src.hide_render = True
    look = Vector((0, 0, 0.9 if adult else 0.62))
    dist = spacing * n * 1.25 + 1.0
    tiles = []
    tmp = out + "_tile"
    for k, yaw in enumerate((0, 180, 90)):
        for g in groups:
            g.rotation_euler = (0, 0, math.radians(yaw))
        loc = look + Vector((0, -dist, 0.25 * dist * 0.2))
        tiles.append(co.render_view(cam, loc, look, 50, 1600, 520, f"{tmp}_{k}.png"))
    co.save_sheet(np.concatenate(tiles[::-1], axis=0), out)
    print("[crowd_v2_preview]", out, only)


if __name__ == "__main__":
    main()
