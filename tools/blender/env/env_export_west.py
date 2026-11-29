"""Game export of the west lane (`west_lane.py`, `west_bend.py`; living-street §2.2, §2.3, §4.1, §5.1, §7, §8): the
three porch houses with their leaves and lamps, and the bend's pieces. Sibling of `env_export_lane.py` and built on it
(the same LOD pair, hall blockers, roof texel weight, concave packing, Cycles bake and FBX settings), so the east lane's
files are never touched: this script writes only the west models and its own manifest, `west_manifest.json`.

Models (in `Resources/Models/Environment/`):
  LaneHouseHallorans / LaneHouseSaltbox / LaneHouseCedar
      empty root at the ground under the placement point, front toward -Z; children `<Model>_LOD0`, `<Model>_LOD1`,
      `RoomCard_Glow` and `Face_Glow` (as the east lane's houses); one atlas per house named after it.
  LaneDoor<House>, LanePorchLamp<House>     the leaf (origin on its hinge edge at the sill) and the lamp (`Lamp_Glow`)
  BendSteps, CiderTable, BrambleRowSkyline  the bend (one shared atlas, `WestBend`)

Run (one Blender at a time): blender -b -t 2 --python tools/blender/env/env_export_west.py -- [out_dir] [count]
                                                                    [samples=4] [only=A,B]
"""
import json
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import bpy  # noqa: E402

import env_export as ex  # noqa: E402
import env_export_lane as exl  # noqa: E402
import lane_houses as lh  # noqa: E402
import west_lane as wl  # noqa: E402
from env_export import Model, log  # noqa: E402

MANIFEST = os.path.join(os.path.dirname(os.path.abspath(__file__)), "west_manifest.json")
BEND_ATLAS = "WestBend"


def west_models(craft):
    wl.register()
    models = []
    for h in wl.HOUSES:
        atlas = wl.MODEL[h]
        models.append(Model(wl.MODEL[h], atlas, exl._at_lod(wl.BUILDERS[h], 0), 1.0, min_size=0.004, finish_parts={"~": exl.ROOF},
                            blockers=exl.hall_blockers(h)))
        models.append(Model(wl.MODEL[h] + exl.FAR_SUFFIX, atlas, exl._at_lod(wl.BUILDERS[h], 1), 0.16, classify=exl._no_glow,
                            blockers=exl.hall_blockers(h), **exl.FAR))
    for h in wl.HOUSES:
        models.append(Model(wl.LEAF[h], wl.MODEL[h], wl.LEAF_BUILDERS[h], 1.9, ground=False))
        models.append(Model(wl.LAMP[h], wl.MODEL[h], (lambda c, h=h: wl.build_lamp(c, h)), 2.0, ground=False, glow="Lamp"))
    try:
        import west_bend as wb
    except ImportError:
        wb = None
    if wb is not None:
        models.extend(wb.models(Model, BEND_ATLAS))
    return models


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
    ex.model_list = west_models
    craft = ex.GameCraft(1.2)
    models = ex.build_models(craft, only)
    for m in models:
        log(f"built {m.name}: {sum(m.tris.values()) if getattr(m, 'tris', None) else '?'} tris")
    if "count" in flags:
        return
    os.makedirs(out_dir, exist_ok=True)
    atlases = sorted({m.atlas for m in models})
    for atlas in atlases:
        exl.unwrap_and_pack(models, size, atlas)
        ex.bake_atlas(models, atlas, size, samples, out_dir)
        exl.shrink(out_dir, atlas, size)
    models = exl.merge_lods(models)
    materials = {name: ex.plain_material(name) for name in atlases + ["Glow"]}
    manifest = {}
    if os.path.exists(opts.get("manifest", MANIFEST)) and only:
        with open(opts.get("manifest", MANIFEST)) as fh:
            manifest = json.load(fh)
    for m in models:
        manifest[m.name] = ex.export_model(m, materials, out_dir)
        manifest[m.name]["px_per_m"] = round(getattr(m, "density", 0.0))
        if hasattr(m, "far_density"):
            manifest[m.name]["px_per_m_roof"] = round(getattr(m, "roof_density", 0.0))
            manifest[m.name]["px_per_m_lod1"] = round(m.far_density)
        log(f"exported {m.name}.fbx: {manifest[m.name]['triangles']} tris, children {list(manifest[m.name]['children'])}")
    with open(opts.get("manifest", MANIFEST), "w") as fh:
        json.dump(manifest, fh, indent=1)
    log(f"done in {time.time() - t0:.0f}s -> {out_dir}")


if __name__ == "__main__":
    main()
