"""Game export of the side alley and the backyards (`backyards.py`; living-street §2.2, §2.3, §8). Sibling of
`env_export_west.py`, built on `env_export.py` and `env_export_lane.py` (the same GameBuilder, hidden-face culling, UV
packing, Cycles bake and FBX settings), so no other export's files are touched: this script writes only the backyards'
models, their shared atlas `Backyards_BaseColor.png` (2048), `_Normal.png` (1024), `_Emission.png` (512) and its own
manifest, `backyards_manifest.json`.

Every model is an empty-free mesh root named after itself, with its lit parts as `*_Glow` children
(`PaperLantern_Glow`, `Lamp_Glow`, `Face_Glow`, `RoomCard_Glow`) and, for `SwingTree`, the `Swing` child pivoted where
the rope meets the limb (Unity turns it).

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_backyards.py -- [out_dir] [count]
                                                                         [samples=4] [size=2048] [only=A,B]
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import backyards as by  # noqa: E402
import env_export as ex  # noqa: E402
import env_export_lane as exl  # noqa: E402
import lane_houses as lh  # noqa: E402
from env_export import Model, log  # noqa: E402

MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "backyards_manifest.json")


def backyard_models(craft):
    return by.models(Model)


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
    ex.model_list = backyard_models
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    exl.unwrap_and_pack(models, size, by.ATLAS)
    ex.bake_atlas(models, by.ATLAS, size, samples, out_dir)
    exl.shrink(out_dir, by.ATLAS, size)
    materials = {name: ex.plain_material(name) for name in (by.ATLAS, "Glow")}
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
