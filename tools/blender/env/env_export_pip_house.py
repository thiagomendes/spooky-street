"""Game export of Pip's family house behind the arrival porch (`pip_house.py`; docs/living-street.md "Pip's house").
Sibling of `env_export_lane.py` and built on it: the same `GameBuilder`, hidden-face culling, roof texel weight, UV
packing, Cycles bake, LOD merge, `*_Glow` naming and FBX settings. Nothing the other export scripts write is touched.

Model (next to the other environment models, `Resources/Models/Environment/`):
  PipHouse   empty root at the ground under the placement point, front toward -Z (the game turns it 180 degrees to
             face the plaza); children `PipHouse_LOD0` (near) and `PipHouse_LOD1` (far: Unity builds the LOD group
             from these names), and the lit parts shared by both levels: `RoomCard_Glow` (the lit windows with the
             moving boxes, the door's panes, the transom and the door lantern) and `Face_Glow` (the jack-o'-lantern).
Textures: its own atlas, `PipHouse_BaseColor.png` (2048), `_Normal.png` (1024) and `_Emission.png` (512); the house
finds them by its own name (ModelKit's convention).

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_pip_house.py -- [out_dir] [options]
  count  samples=4  size=2048  manifest=file.json
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy

import env_export as ex
import env_export_lane as exl
import lane_houses as lh
import pip_house as ph
from env_export import Model, log

MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pip_house_manifest.json")


def _at_lod(level):
    def build(craft):
        lh.LOD[0] = level
        lh.ROOF_PART = exl.ROOF if level == 0 else None
        try:
            ph.build(craft)
        finally:
            lh.LOD[0] = 0
            lh.ROOF_PART = None
    return build


def pip_models(craft):
    return [
        Model(ph.MODEL, ph.MODEL, _at_lod(0), 1.0, min_size=0.004, finish_parts={"~": exl.ROOF}),
        Model(ph.MODEL + exl.FAR_SUFFIX, ph.MODEL, _at_lod(1), 0.16, classify=exl._no_glow, **exl.FAR),
    ]


def main():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = dict(a.split("=", 1) for a in rest if "=" in a)
    flags = [a for a in rest if "=" not in a]
    out_dir = next((a for a in flags if a != "count"), ex.OUT_DIR)
    samples = int(opts.get("samples", 4))
    size = int(opts.get("size", exl.SIZE))
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ex.install_hooks()
    lh.Builder = ex.GameBuilder
    ex.model_list = pip_models
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, None)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    exl.unwrap_and_pack(models, size, ph.MODEL)
    ex.bake_atlas(models, ph.MODEL, size, samples, out_dir)
    exl.shrink(out_dir, ph.MODEL, size)
    models = exl.merge_lods(models)
    materials = {name: ex.plain_material(name) for name in (ph.MODEL, "Glow")}
    manifest = {}
    for m in models:
        manifest[m.name] = ex.export_model(m, materials, out_dir)
        manifest[m.name]["px_per_m"] = round(getattr(m, "density", 0.0))
        manifest[m.name]["px_per_m_roof"] = round(getattr(m, "roof_density", 0.0))
        manifest[m.name]["px_per_m_lod1"] = round(getattr(m, "far_density", 0.0))
        log(f"exported {m.name}.fbx: {manifest[m.name]['triangles']} tris, children {list(manifest[m.name]['children'])}")
    with open(opts.get("manifest", MANIFEST), "w") as fh:
        json.dump(manifest, fh, indent=1)
    log(f"done in {time.time() - t0:.0f}s -> {out_dir}")


if __name__ == "__main__":
    main()
