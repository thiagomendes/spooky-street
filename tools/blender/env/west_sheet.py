"""Compose the west lane's review tiles (west_review.py) into labelled sheets (plain Python with Pillow, no Blender).

    python3 tools/blender/env/west_sheet.py <tiles_dir> <out_dir>

Writes west_lane_review.jpg (the gap from the heart and its greyscale, the lane from the bend looking back, the bend and
the cider table, each door shut and answering at the gameplay camera, the doorways close) and west_lane_lod.jpg (each
house's LOD0 beside its LOD1 at 22 m; the leaves show shut in the door tiles).
"""
import os
import sys

from PIL import Image, ImageOps

import lane_sheet as ls

HOUSES = ("Hallorans", "Saltbox", "Cedar")


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    p = lambda n: os.path.join(src, n)  # noqa: E731
    grey = ImageOps.grayscale(Image.open(p("gap.png"))).convert("RGB")
    grey.save(p("gap_grey.png"))
    rows = [ls.row([ls.tile(p("gap.png"), 900, "the gameplay camera at the heart's west gap: the Hallorans right, the saltbox and cedar house left"),
                    ls.tile(p("lane_back.png"), 900, "from the bend's foot looking back east toward the heart")]),
            ls.row([ls.tile(p("gap_grey.png"), 900, "greyscale: trim, doors and lit windows separate; no lit attic, dormer or round window"),
                    ls.tile(p("bend.png"), 900, "the bend: the ramp, the steps, the cider table, Bramble Row's roofs and washing")]),
            ls.row([ls.tile(p("bend_near.png"), 900, "the landing: the cider table and the two Bramble Row grown-ups chatting")])]
    for h in HOUSES:
        rows.append(ls.row([ls.tile(p(f"door_{h}_closed.png"), 600, f"{h}: the gameplay camera at the bell, door shut"),
                            ls.tile(p(f"door_{h}_open.png"), 600, f"{h}: the gag at its peak, the neighbours answering"),
                            ls.tile(p(f"door_{h}_near.png"), 400, f"{h}: the doorway")]))
    ls.stack(rows).save(os.path.join(out, "west_lane_review.jpg"), quality=88)
    rows = [ls.row([ls.tile(p(f"lod_{h}_0.png"), 400, f"{h} LOD0 at 22 m"), ls.tile(p(f"lod_{h}_1.png"), 400, f"{h} LOD1 at 22 m")])
            for h in HOUSES]
    ls.stack(rows).save(os.path.join(out, "west_lane_lod.jpg"), quality=88)
    print("sheets ->", out)


if __name__ == "__main__":
    main()
