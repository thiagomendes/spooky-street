"""Adds the season's Pip pose (season_anims.py: LookCloser) to the committed Pip.fbx without touching its mesh, skin,
skeleton or shipped clips: case01_takes.py's route (graphics standards §1, docs/S003a-gestures.md).

    blender -b -t 2 --python tools/blender/export/season_takes.py -- --fresh DIR [--into DIR] [--report FILE.json]

1. Rebuilds Pip's skeleton as pip_export does and keys EVERY shipped clip (pip_anims.CLIPS, case01's Measure and
   FoldLantern) plus LookCloser on it; writes <fresh>/Pip.fbx. pip_fbx_diff.py of the committed file against it must
   show every shipped clip's curves identical.
2. With --into, copies only LookCloser into the committed Pip.fbx (fbx_add_takes.py) and writes <into>/Pip.fbx. Copy
   that over the committed file by hand after the diff.
Never point --fresh or --into at Assets/.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
for sub in ("style", "pip", "chars", "export"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import case01_anims as c01  # noqa: E402
import case01_takes as ct  # noqa: E402
import season_anims as sa  # noqa: E402


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

    def opt(key, default=None):
        return argv[argv.index(key) + 1] if key in argv else default
    fresh, into = opt("--fresh"), opt("--into")
    for d in (fresh, into):
        if d and os.path.abspath(d).startswith(os.path.join(ct.REPO, "Assets")):
            raise SystemExit("--fresh / --into must be a scratch folder, not Assets/")
    os.makedirs(fresh, exist_ok=True)
    path, report = ct.fresh_pip(fresh, c01.PIP_CLIPS + sa.PIP_CLIPS)
    ct.log("exported", path)
    ranges = ct.joint_ranges(sa.PIP_CLIPS)
    c01.at_frame(None, None)
    lens = sa.lens_report()
    worst = max(lens, key=lambda r: r[1] if sa.LOOK_PEER_FROM <= r[0] <= sa.LOOK_PEER_TO else 0.0)
    ct.log("LENS worst miss while peering", worst)
    committed = os.path.join(ct.CHARACTERS, "Pip", "Pip.fbx")
    have = ct.committed_takes(committed)
    takes = [c[0] for c in sa.PIP_CLIPS if c[0] not in have]
    ct.log("new takes", takes)
    if into and takes:
        import fbx_add_takes
        os.makedirs(into, exist_ok=True)
        saved = sys.argv
        sys.argv = ["fbx_add_takes", "--", committed, path, os.path.join(into, "Pip.fbx")] + takes
        try:
            fbx_add_takes.main()
        finally:
            sys.argv = saved
    if opt("--report"):
        with open(opt("--report"), "w") as fh:
            json.dump({"clips": [c for c in report if c["name"] in takes], "ranges": ranges, "lens": lens}, fh, indent=1)
    ct.log(json.dumps([c for c in report if c["name"] in takes], indent=1))


if __name__ == "__main__":
    main()
