"""Adds the case 01 "Lantern" poses (case01_anims.py) to the committed Pip.fbx, June.fbx and Kit.fbx without touching
their meshes, skin, skeleton or shipped clips (graphics standards §1; the route of the S003a gestures and HandTreat,
docs/S003a-gestures.md).

    blender -b -t 2 --python tools/blender/export/case01_takes.py -- <Pip|June|Kit> --fresh DIR [--into DIR]
                                    [--cache FILE.blend] [--takes Measure,…] [--base DIR] [--old-only]

1. Rebuilds the character's skeleton exactly as its shipped exporter does and keys EVERY shipped clip plus the new
   ones on it; writes <fresh>/<Name>.fbx. For Pip only the skeleton is built (as pip_takes.py); June and Aunt Kit go
   through witness_export.main with low-resolution bakes into the scratch folder (their skeleton needs the built
   character; the bake itself is thrown away). `--cache` keeps that scene so animation edits re-key in seconds.
   pip_fbx_diff.py of the committed file against <fresh> must show every shipped clip's curves identical: that is
   the proof the new clips were keyed on the same skeleton.
2. With --into, copies only the new takes (default: every case 01 clip of that character the committed file lacks)
   into the committed FBX (fbx_add_takes.py) and writes <into>/<Name>.fbx. Copy that over the committed file.
`--old-only` keys only the shipped clips (step 1 alone, to prove the rebuild before any new clip exists).
Never point --fresh or --into at Assets/: the committed file is only ever replaced by hand after the diff.
"""
import json
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
REPO = os.path.dirname(os.path.dirname(TOOLS))
for sub in ("style", "pip", "chars", "export"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import case01_anims as c01  # noqa: E402
import char_export as ce  # noqa: E402

CHARACTERS = os.path.join(REPO, "Assets", "SpookyStreet", "Content", "Resources", "Models", "Characters")


def log(*a):
    print("[case01_takes]", *a, flush=True)


def committed_takes(path):
    from io_scene_fbx import parse_fbx
    import fbx_add_takes as fat
    root, _version = parse_fbx.parse(path)
    objects = fat.top(root, b"Objects").elems
    return {fat.take_name(o) for o in objects if o.id == b"AnimationStack"}


def fresh_pip(fresh, new):
    import craft as craft_lib
    import pip_anims as anims
    import pip_export as pe
    import pip_vampire as pv
    bpy.ops.wm.read_factory_settings(use_empty=True)
    P = pv.build_pip(craft_lib.Craft(1.2))
    bpy.context.view_layer.update()
    info = {"handL": bpy.data.objects["Pip_HandLPivot"].matrix_world.copy(),
            "handR": bpy.data.objects["Pip_HandRPivot"].matrix_world.copy()}
    rim = bpy.data.objects["Pip_PailRim"]
    centre = sum((v.co for v in rim.data.vertices), Vector()) / len(rim.data.vertices)
    info["grip"] = centre + Vector((0, 0, 0.103))  # as pip_export.build_game_parts
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    table = pe.bone_table(P, info)
    rig = ce.build_armature(table, pe.RIG_NAME)
    srig = pe.solver_rig(table)
    anims.RIG = srig
    c01.bind_pip(srig)

    report = ce.key_clips(rig, anims.CLIPS + new, lambda p: c01.pip_pose_at(p, srig), anims.FPS)
    path = os.path.join(fresh, "Pip.fbx")
    ce.export_fbx(rig, [], path, anims.FPS)
    return path, report


def key_scales(rig, clips):
    """Scale keys for the bones a clip squashes (case01_anims.SCALES: Aunt Kit's skirt while she kneels), added to the
    actions key_clips made; every other bone keeps its rest scale."""
    names = {c[0]: c for c in clips}
    for clip, fn in c01.SCALES.items():
        if clip not in names:
            continue
        frames, loop = names[clip][2], names[clip][3]
        act = bpy.data.actions[clip]
        values = [fn((f % frames) / frames if loop else f / frames) for f in range(frames + 1)]
        for bone in values[0]:
            for i in range(3):
                fc = act.fcurves.new(f'pose.bones["{bone}"].scale', index=i, action_group=bone)
                fc.keyframe_points.add(len(values))
                fc.keyframe_points.foreach_set("co", [x for f, v in enumerate(values) for x in (float(f), v[bone][i])])
                for kp in fc.keyframe_points:
                    kp.interpolation = "LINEAR"
                fc.update()
        log("scale keys", clip, sorted(values[0]))


def fresh_witness(name, fresh, new, cache):
    import junekit_export as jk
    import witness_export as we
    base = jk.CAST[name]
    W = type(name, (base,), {"clips": list(base.clips) + new})
    report_path = os.path.join(fresh, name + "_report.json")
    saved = sys.argv
    sys.argv = ["witness_export", "--", name, "--out", fresh, "--tex", "256", "--face-tex", "128", "--samples", "1",
                "--ao-samples", "1", "--report", report_path] + (["--cache", cache] if cache else [])
    shipped_key_clips = ce.key_clips

    def key_clips(rig, clips, pose_at, fps):
        report = shipped_key_clips(rig, clips, pose_at, fps)
        key_scales(rig, clips)
        return report
    ce.key_clips = key_clips
    try:
        we.main({name: W})
    finally:
        sys.argv = saved
        ce.key_clips = shipped_key_clips
    with open(report_path) as fh:
        report = json.load(fh)
    return os.path.join(fresh, name + ".fbx"), report["clips"]


def joint_ranges(new):
    """The extremes of every arm and leg angle in the new clips, against case01_anims.ARM_LIMITS (printed, and in the
    log for the evidence): an arm outside them is reaching its hand through an impossible joint."""
    keys = ("arm{S}_fwd", "arm{S}_out", "arm{S}_twist", "elbow{S}", "knee{S}")
    out = {}
    for clip in new:
        name, fn, frames = clip[0], clip[1], clip[2]
        lo, hi = {}, {}
        for f in range(frames + 1):
            p = fn(f / frames)
            for S in "LR":
                for k in keys:
                    k = k.format(S=S)
                    if k in p:
                        lo[k] = min(lo.get(k, 1e9), p[k])
                        hi[k] = max(hi.get(k, -1e9), p[k])
        out[name] = {k: (round(lo[k], 1), round(hi[k], 1)) for k in sorted(lo)}
        bad = [k for k in out[name] if any(k == lim.format(S=S) and not (v[0] - 0.5 <= out[name][k][0] and out[name][k][1] <= v[1] + 0.5)
                                           for lim, v in c01.ARM_LIMITS.items() for S in "LR")]
        log("RANGES", name, json.dumps(out[name]), "OUT OF RANGE: " + ", ".join(bad) if bad else "all in range")
    return out


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    name = argv[0]

    def opt(key, default=None):
        return argv[argv.index(key) + 1] if key in argv else default
    fresh, into = opt("--fresh"), opt("--into")
    for d in (fresh, into):
        if d and os.path.abspath(d).startswith(os.path.join(REPO, "Assets")):
            raise SystemExit("--fresh / --into must be a scratch folder, not Assets/")
    os.makedirs(fresh, exist_ok=True)
    new = [] if "--old-only" in argv else c01.clips_of(name)
    if name == "Pip":
        path, report = fresh_pip(fresh, new)
    else:
        path, report = fresh_witness(name, fresh, new, opt("--cache"))
    log("exported", path)
    if new:
        joint_ranges(new)
    committed = os.path.join(opt("--base", os.path.join(CHARACTERS, name)), name + ".fbx")
    have = committed_takes(committed)
    takes = [t for t in opt("--takes", "").split(",") if t] or [c[0] for c in new if c[0] not in have]
    log("new takes", takes)
    if into and takes:
        import fbx_add_takes
        os.makedirs(into, exist_ok=True)
        saved = sys.argv
        sys.argv = ["fbx_add_takes", "--", committed, path, os.path.join(into, name + ".fbx")] + takes
        try:
            fbx_add_takes.main()
        finally:
            sys.argv = saved
    log(json.dumps([c for c in report if c["name"] in takes], indent=1))


if __name__ == "__main__":
    main()
