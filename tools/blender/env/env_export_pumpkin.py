"""Game export of Nana Pearl's pumpkin carving art (`pumpkin_carving.py`; living-street §4.5). Sibling of
`env_export_lanterns.py`, built on `env_export.py`: the same `GameBuilder`, UV packing, Cycles bake, pivots,
`*_Glow` naming and FBX settings. Nothing those scripts write is touched.

Models (next to the other environment models, `Resources/Models/Environment/`):
  CarvingPumpkin   root = shell and hollow; children `Lid` (pivot at its seat), `Pulp`, and per face and cut-out
                   `Ink<Face><k>` (the marker line) and `Face<Face><k>_Glow` (the hole)
  CarvingTable     Nana's garden table; child `BowlPulp` (the scooped pulp in the plum bowl)
  CarvingKnife / CarvingSpoon (child `SpoonPulp`) / CarvingPen   hand tools, origin at the grip, working end along +Z
Textures: PumpkinCarving_BaseColor/_Normal/_Emission.png, one shared 1024 atlas (load with `ModelKit.FallbackAtlas =
"PumpkinCarving"`).

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_pumpkin.py -- [out_dir] [options]
  count  samples=4  size=1024  only=A,B  manifest=file.json
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy

import env_export as ex
import pumpkin_carving as pc
from env_export import Model, log

ATLAS = "PumpkinCarving"
SIZE = 1024
MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pumpkin_carving_manifest.json")


def carving_models(craft):
    return [
        Model(pc.PUMPKIN, ATLAS, pc.build_pumpkin, 3.0, pivots={pc.LID: pc.lid_pivot()}, ground=False, glow="FaceCarving"),
        Model(pc.TABLE, ATLAS, pc.build_table, 1.0, glow="FaceCarving"),
        Model(pc.KNIFE, ATLAS, pc.build_knife, 2.0, ground=False),
        Model(pc.SPOON, ATLAS, pc.build_spoon, 2.0, ground=False),
        Model(pc.PEN, ATLAS, pc.build_pen, 2.0, ground=False),
    ]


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
    ex.install_hooks()
    pc.Builder = ex.GameBuilder
    ex.model_list = carving_models
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    ex.unwrap_and_pack(models, ATLAS, size, shape_method="CONCAVE")
    ex.bake_atlas(models, ATLAS, size, samples, out_dir)
    materials = {name: ex.plain_material(name) for name in (ATLAS, "Glow")}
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
