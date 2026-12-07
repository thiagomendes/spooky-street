"""Game export of the season's street art kit (`season.py`, `lens_finds.py`; docs/progression-plan.md P3). Sibling of
`env_export_case01.py`, built on `env_export.py`: the same `GameBuilder`, UV packing, Cycles bake, pivots, `*_Glow`
naming and FBX settings. Nothing those scripts write is touched.

Models (`Resources/Models/Season/`), two 1024 atlases:
  SeasonProps  PipMagnifier, MagnifierLens, StarParcel, ParcelRailRibbon, LanternSegment, JuneWindowWave
               (load with `ModelKit.FallbackAtlas = "SeasonProps"`)
  LensFinds    LensFindAnts, LensFindSnail, LensFindLeafCup, LensFindOwlCrest, LensFindLadybird, LensFindBee,
               LensFindMushrooms, LensFindFrog  (`FallbackAtlas = "LensFinds"`)
Children, pivots and glow parts: see the two modules and `Assets/SpookyStreet/Core/World/SeasonArt.cs`,
`LensSpotsArt.cs`.

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_season.py -- [out_dir] [options]
  count  samples=4  size=1024  only=A,B  atlas=SeasonProps|LensFinds  manifest=file.json
`only=` bakes an atlas holding just those models: use it with a scratch out_dir, never over the committed atlases.
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy

import case01 as c1
import env_export as ex
import lens_finds as lf
import season as se
from env_export import Model, log

SIZE = 1024
OUT_DIR = os.path.join(os.path.dirname(ex.OUT_DIR), "Season")
MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "season_manifest.json")


def main():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = dict(a.split("=", 1) for a in rest if "=" in a)
    flags = [a for a in rest if "=" not in a]
    out_dir = next((a for a in flags if a != "count"), OUT_DIR)
    samples = int(opts.get("samples", 4))
    size = int(opts.get("size", SIZE))
    only = set(opts["only"].split(",")) if "only" in opts else None
    atlases = [opts["atlas"]] if "atlas" in opts else [se.PROPS, lf.ATLAS]
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ex.install_hooks()
    se.Builder = ex.GameBuilder
    lf.Builder = ex.GameBuilder
    c1.Builder = ex.GameBuilder
    ex.model_list = lambda craft: [m for m in se.models(Model) + lf.models(Model) if m.atlas in atlases]
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    materials = {"Glow": ex.plain_material("Glow")}
    for atlas in atlases:
        if not any(m.atlas == atlas for m in models):
            continue
        ex.unwrap_and_pack(models, atlas, size, shape_method="CONCAVE")
        ex.bake_atlas(models, atlas, size, samples, out_dir)
        materials[atlas] = ex.plain_material(atlas)
    manifest = {}
    if os.path.exists(opts.get("manifest", MANIFEST)):
        with open(opts.get("manifest", MANIFEST)) as fh:
            manifest = json.load(fh)
    for m in models:
        manifest[m.name] = ex.export_model(m, materials, out_dir)
        manifest[m.name]["atlas"] = m.atlas
        manifest[m.name]["px_per_m"] = round(getattr(m, "density", 0.0))
        log(f"exported {m.name}.fbx: {manifest[m.name]['triangles']} tris, children {list(manifest[m.name]['children'])}")
    with open(opts.get("manifest", MANIFEST), "w") as fh:
        json.dump(manifest, fh, indent=1, sort_keys=True)
    log(f"done in {time.time() - t0:.0f}s -> {out_dir}")


if __name__ == "__main__":
    main()
