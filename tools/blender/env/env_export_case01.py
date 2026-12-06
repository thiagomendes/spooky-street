"""Game export of case 01's new objects (`case01.py`; docs/case01-lantern.md, build plan WP2). Sibling of
`env_export_lanterns.py`, built on `env_export.py`: the same `GameBuilder`, UV packing, Cycles bake, pivots, `*_Glow`
naming and FBX settings. Nothing those scripts write is touched.

Models (next to the other environment models, `Resources/Models/Environment/`), two shared 1024 atlases:
  Case01Props  StarLantern, OrangeScrap, LanternTableStarScraps, LanternString, DetectiveBadge, JuneStarPaper,
               JuneOldDrawing, WindowLampCard        (load with `ModelKit.FallbackAtlas = "Case01Props"`)
  Case01Yard   SideGate, SidePassageHedge, PumpkinBed, PointyPrints, PipBootPrint   (`FallbackAtlas = "Case01Yard"`)
Children, pivots and glow parts: see `case01.py` and `Assets/SpookyStreet/Core/World/Case01Art.cs`.

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_case01.py -- [out_dir] [options]
  count  samples=4  size=1024  only=A,B  manifest=file.json
`only=` bakes an atlas holding just those models: use it with a scratch out_dir, never over the committed atlases.
"""
import json
import os
import sys
import tempfile
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy

import case01 as c1
import env_export as ex
import street as st
from env_export import Model, log

SIZE = 1024
MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "case01_manifest.json")


def main():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = dict(a.split("=", 1) for a in rest if "=" in a)
    flags = [a for a in rest if "=" not in a]
    out_dir = next((a for a in flags if a != "count"), ex.OUT_DIR)
    samples = int(opts.get("samples", 4))
    size = int(opts.get("size", SIZE))
    only = set(opts["only"].split(",")) if "only" in opts else None
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if not os.environ.get("CASE01_DRAWING"):
        os.environ["CASE01_DRAWING"] = os.path.join(tempfile.mkdtemp(prefix="case01_"), "drawing.png")
    ex.install_hooks()
    c1.Builder = ex.GameBuilder
    st.Builder = ex.GameBuilder
    ex.model_list = lambda craft: c1.models(Model)
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    materials = {"Glow": ex.plain_material("Glow")}
    for atlas in (c1.PROPS, c1.YARD):
        if not any(m.atlas == atlas for m in models):
            continue
        ex.unwrap_and_pack(models, atlas, size, shape_method="CONCAVE")
        ex.bake_atlas(models, atlas, size, samples, out_dir)
        materials[atlas] = ex.plain_material(atlas)
    manifest = {}
    for m in models:
        manifest[m.name] = ex.export_model(m, materials, out_dir)
        manifest[m.name]["px_per_m"] = round(getattr(m, "density", 0.0))
        log(f"exported {m.name}.fbx: {manifest[m.name]['triangles']} tris, children {list(manifest[m.name]['children'])}")
    with open(opts.get("manifest", MANIFEST), "w") as fh:
        json.dump(manifest, fh, indent=1)
    log(f"done in {time.time() - t0:.0f}s -> {out_dir}")


if __name__ == "__main__":
    main()
