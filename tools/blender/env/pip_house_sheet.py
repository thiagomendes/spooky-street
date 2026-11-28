"""Compose the review tiles of Pip's house (pip_house_review.py) into labelled review sheets (plain Python with Pillow,
no Blender).

    python3 tools/blender/env/pip_house_sheet.py <tiles_dir> <out_dir>

Writes pip_house_review.jpg (the porch and the house from the street, turned round on the porch and from the lawn, the
greyscale, the door and a moving-boxes window close, the porch roof meeting the eave, the back) and
pip_house_opening.jpg (the opening's shots and the play camera behind Pip: the house stays out of them; LOD0 beside
LOD1 at 22 m).
"""
import os
import sys

from PIL import Image, ImageOps

import lane_sheet as ls


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    p = lambda n: os.path.join(src, n)  # noqa: E731
    ImageOps.grayscale(Image.open(p("street.png"))).convert("RGB").save(p("street_grey.png"))
    t = ls.tile
    rows = [ls.row([t(p("street.png"), 900, "the porch from the street (the plaza, gameplay height): the house behind it, lit"),
                    t(p("turned.png"), 900, "the play camera turned round behind Pip on her porch: porch roof, door, the boxes")]),
            ls.row([t(p("east.png"), 900, "from the lawn east of the path: the porch runs to the door, the beds close the hedge gap"),
                    t(p("street_grey.png"), 900, "greyscale: trim, door, valance and lit windows separate; no attic window")]),
            ls.row([t(p("far.png"), 600, "from the owl house's gate, across the plaza"),
                    t(p("door.png"), 400, "the front door: lit panes, a paper jack-o'-lantern, the lantern"),
                    t(p("window.png"), 400, "a window: the moving boxes, the lampshade in one, a bare bulb"),
                    t(p("porchside.png"), 400, "the porch roof tucked under the eave")])]
    ls.stack(rows).save(os.path.join(out, "pip_house_review.jpg"), quality=88)
    rows = [ls.row([t(p("play.png"), 900, "play starts: the camera behind Pip (PorchPlayView); the house is behind it, unseen"),
                    t(p("town.png"), 900, "the opening's crane shot over the lane: it passes over the roof, which stays out of it")]),
            ls.row([t(p("boxes.png"), 900, "the opening's 'new kid' shot from the house's deck, under the porch roof"),
                    t(p("back.png"), 450, "from behind: the back slope, the chimney"),
                    t(p("lod0.png"), 300, "LOD0 at 22 m"), t(p("lod1.png"), 300, "LOD1 at 22 m")])]
    ls.stack(rows).save(os.path.join(out, "pip_house_opening.jpg"), quality=88)
    print("sheets ->", out)


if __name__ == "__main__":
    main()
