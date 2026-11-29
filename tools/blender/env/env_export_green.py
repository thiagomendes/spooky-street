"""Game export of the Green (`green.py`; docs/living-street.md §2.2, §4.4, §4.6, §8; docs/living-street-green.md). Sibling of
`env_export_backyards.py`, built on `env_export.py` and `env_export_lane.py` (the same GameBuilder, hidden-face culling, UV
packing, Cycles bake and FBX settings), so no other export's files are touched: this script writes only the Green's models,
their shared atlas `Green_BaseColor.png` (2048), `_Normal.png` (1024), `_Emission.png` (512), the photo board's own
`PhotoBoard_BaseColor.png` (2048), `_Normal.png` (1024) and `_Emission.png` (1024: its whole painted face is lit paint) and
its own manifest, `green_manifest.json`.

Every model is an empty-free mesh root named after itself, with its lit parts as `*_Glow` children (`PhotoPaint_Glow`,
`Lamp_Glow`, `PaperLantern_Glow`), the apple tub's `Apple_0`..`Apple_5` pivoted at each apple's centre, and the gate's
`GateLeafNorth` and `GateLeafSouth` pivoted on their hinges.

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_green.py -- [out_dir] [count]
                                                                         [samples=4] [size=2048] [only=A,B]
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import env_export as ex  # noqa: E402
import env_export_lane as exl  # noqa: E402
import green as gr  # noqa: E402
import lane_houses as lh  # noqa: E402
from env_export import Model, log  # noqa: E402

MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "green_manifest.json")
BOARD_SIZES = {"Normal": 1024, "Emission": 1024}


def green_models(craft):
    return gr.models(Model)


def shrink(out_dir, atlas, sizes):
    for kind, target in sizes.items():
        path = os.path.join(out_dir, f"{atlas}_{kind}.png")
        img = bpy.data.images.load(path)
        if kind == "Normal":
            img.colorspace_settings.name = "Non-Color"
        if img.size[0] != target:
            img.scale(target, target)
            img.filepath_raw = path
            img.file_format = "PNG"
            img.save()
        bpy.data.images.remove(img)


def main():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = dict(a.split("=", 1) for a in rest if "=" in a)
    flags = [a for a in rest if "=" not in a]
    out_dir = next((a for a in flags if a != "count"), ex.OUT_DIR)
    samples = int(opts.get("samples", 4))
    size = int(opts.get("size", exl.SIZE))
    only = set(opts["only"].split(",")) if "only" in opts else None
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ex.install_hooks()
    lh.Builder = ex.GameBuilder
    ex.model_list = green_models
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    for atlas in (gr.ATLAS, gr.BOARD_ATLAS):
        if not any(m.atlas == atlas for m in models):
            continue
        exl.unwrap_and_pack(models, size, atlas)
        ex.bake_atlas(models, atlas, size, samples, out_dir)
        if atlas == gr.BOARD_ATLAS:
            shrink(out_dir, atlas, BOARD_SIZES)
        else:
            exl.shrink(out_dir, atlas, size)
    materials = {name: ex.plain_material(name) for name in (gr.ATLAS, gr.BOARD_ATLAS, "Glow")}
    manifest = {}
    if os.path.exists(opts.get("manifest", MANIFEST)) and only:
        with open(opts.get("manifest", MANIFEST)) as fh:
            manifest = json.load(fh)
    for m in models:
        manifest[m.name] = ex.export_model(m, materials, out_dir)
        manifest[m.name]["px_per_m"] = round(getattr(m, "density", 0.0))
        log(f"exported {m.name}.fbx: {manifest[m.name]['triangles']} tris, children {list(manifest[m.name]['children'])}")
    with open(opts.get("manifest", MANIFEST), "w") as fh:
        json.dump(manifest, fh, indent=1)
    log(f"done in {time.time() - t0:.0f}s -> {out_dir}")


if __name__ == "__main__":
    main()
