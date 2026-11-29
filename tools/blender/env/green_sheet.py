"""Compose the Green's review tiles (green_review.py) into labelled sheets (plain Python with Pillow, no Blender).

    python3 tools/blender/env/green_sheet.py <tiles_dir> <out_dir>

Writes green_review.jpg (the Green from the lane, from above and in greyscale, the gate with Hollow Park beyond, the hill,
the low wall with Pip on it, back west to the lane, the lights overhead) and green_props.jpg (the photo board front with Pip
in a face hole, its back, its painted face close, the apple tub with Pip at its stand and close, the gate close).
"""
import os
import sys

from PIL import Image, ImageOps

import lane_sheet as ls


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    p = lambda n: os.path.join(src, n)  # noqa: E731
    ImageOps.grayscale(Image.open(p("overview.png"))).convert("RGB").save(p("overview_grey.png"))
    rows = [ls.row([ls.tile(p("from_lane.png"), 900, "from the east lane behind Pip: the Green, its lights, the shut park gate at the lane's end"),
                    ls.tile(p("look_west.png"), 900, "back west from the gate: the plaza, the board, the lane's houses")]),
            ls.row([ls.tile(p("overview.png"), 900, "from above: the path and plaza, the board (north), the tub (south), the wall, the railings"),
                    ls.tile(p("overview_grey.png"), 900, "greyscale: path, lights, lantern and board separate from the lawn; nothing above the lamps")]),
            ls.row([ls.tile(p("gate.png"), 900, "the gameplay camera at the shut gate: the lantern on its post, Hollow Park's hill and tree"),
                    ls.tile(p("hollow_park.png"), 900, "over the railings: the dark hill's curve and the old tree (no kites, no wind wheel)")]),
            ls.row([ls.tile(p("wall_sit.png"), 900, "Pip on the low wall's cap (0.55 m), the flower bed and the hedge behind"),
                    ls.tile(p("lights_up.png"), 900, "the festoons over the plaza, every bulb above the camera band")])]
    ls.stack(rows).save(os.path.join(out, "green_review.jpg"), quality=88)
    rows = [ls.row([ls.tile(p("board_front.png"), 900, "the photo board from the photo's spot: Pip's face in the cat's hole"),
                    ls.tile(p("board_back.png"), 900, "its back: plywood, battens, A-frame legs with sandbags; room to stand behind")]),
            ls.row([ls.tile(p("board_close.png"), 900, "the painted lantern parade (lit paint): a black cat, a paper-crown queen, a bumblebee"),
                    ls.tile(p("tub.png"), 900, "Pip at the apple tub's stand, on the kneeling mat")]),
            ls.row([ls.tile(p("tub_close.png"), 900, "six apples float on the water (each its own child); the crate of spare apples"),
                    ls.tile(p("gate_close.png"), 900, "the iron leaves, shut: rings, spear tips, a loose chain and a little padlock")])]
    ls.stack(rows).save(os.path.join(out, "green_props.jpg"), quality=88)
    print("sheets ->", out)


if __name__ == "__main__":
    main()
