"""Compose the backyards' review tiles (backyards_review.py) into labelled sheets (plain Python with Pillow, no Blender).

    python3 tools/blender/env/backyards_sheet.py <tiles_dir> <out_dir>

Writes backyards_review.jpg (the alley from the lane, inside it and at its mouth, the yards from above and in greyscale,
the west yard, the patch and the shed, Pip on the north fence, the east yard and the gate) and backyards_pip_yard.jpg
(Pip's backyard: the yard, the tyre swing, the box fort, her back door, the fence caps close).
"""
import os
import sys

from PIL import Image, ImageOps

import lane_sheet as ls


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    p = lambda n: os.path.join(src, n)  # noqa: E731
    grey = ImageOps.grayscale(Image.open(p("overview.png"))).convert("RGB")
    grey.save(p("overview_grey.png"))
    rows = [ls.row([ls.tile(p("alley_lane.png"), 900, "the gameplay camera on the west lane: the lantern-lit alley between the saltbox and the cedar house"),
                    ls.tile(p("alley_in.png"), 900, "inside the alley: planters, festoons above the camera band, the garden arch ahead")]),
            ls.row([ls.tile(p("alley_mouth.png"), 900, "the alley's mouth: the crate up to the fence, the first washing line, the path's lanterns"),
                    ls.tile(p("west_yard.png"), 900, "the west yard from its corner: fences with walkable caps, stepping stones")]),
            ls.row([ls.tile(p("overview.png"), 900, "over Pip's house: the yards behind the south row, the patch, the shed, the swing tree"),
                    ls.tile(p("overview_grey.png"), 900, "greyscale: caps, path and lanterns separate from the lawn; no light brighter than the street's")]),
            ls.row([ls.tile(p("patch.png"), 900, "the pumpkin patch, the shed with its lantern, the water butt (a step to its roof)"),
                    ls.tile(p("fence_walk.png"), 900, "Pip on the north fence's cap behind the heart's hedge, the shed ahead")]),
            ls.row([ls.tile(p("east_yard.png"), 900, "the east yard toward the Abbotts' and the garden gate"),
                    ls.tile(p("overview_south.png"), 900, "from the south: the yards step back from the sky's edge, the south row beyond")])]
    ls.stack(rows).save(os.path.join(out, "backyards_review.jpg"), quality=88)
    rows = [ls.row([ls.tile(p("pip_yard.png"), 900, "Pip's backyard: her back door, the box fort, the moving day's washing, the tyre swing"),
                    ls.tile(p("tyre.png"), 900, "the tyre swing on the old tree's limb (its candy stripes painted by the new kid)")]),
            ls.row([ls.tile(p("fort.png"), 900, "the moving-box fort: kraft boxes, a doorway, a striped blanket, a pennant, a box step"),
                    ls.tile(p("stoop.png"), 900, "her back door: lit panes, a lamp, the stoop, flattened boxes, small purple boots")]),
            ls.row([ls.tile(p("fence_close.png"), 900, "a washing-line post (its top board is a step) and the fence caps, close"),
                    ls.tile(p("gate.png"), 900, "the east garden at the gate into the east lane, by the Green's corner")])]
    ls.stack(rows).save(os.path.join(out, "backyards_pip_yard.jpg"), quality=88)
    print("sheets ->", out)


if __name__ == "__main__":
    main()
