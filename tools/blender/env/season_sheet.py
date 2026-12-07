"""Compose the season kit's review tiles (season_review.py, season_held_review.py) into labelled sheets (plain Python
with Pillow, no Blender).

    python3 tools/blender/env/season_sheet.py <tiles_dir> <out_dir> [sheet ...]

Sheets: finds_close.jpg (each find's close shot, framed by the magnifier), finds_play.jpg (each find at the gameplay
camera a step away, with it and without it), finds_context.jpg (a look down at each place), props.jpg (the parcel, the
rail ribbon, June at the round window, the close-shot magnifier), string_run.jpg (the string's segments), and
look_closer.jpg when its tiles exist. A missing tile is a dark gap with its name.
"""
import os
import sys

from PIL import Image, ImageDraw

import lane_sheet as ls

SPOTS = ("ants", "snail", "leaf_cup", "owl_crest", "ladybird", "bee", "mushrooms", "frog")
W = 640


def tile(src, name, label, w=W):
    path = os.path.join(src, name + ".png")
    if os.path.exists(path):
        return ls.tile(path, w, label)
    im = Image.new("RGB", (w, round(w * 590 / 1278)), (16, 12, 24))
    ImageDraw.Draw(im).text((8, 8), "missing: " + name, fill=(230, 220, 200))
    return im


def grid(tiles, cols):
    return ls.stack([ls.row(tiles[i:i + cols]) for i in range(0, len(tiles), cols)])


SHEETS = {
    "finds_close": lambda s: grid([tile(s, "close_" + p, f"{p}: the close shot through the magnifier") for p in SPOTS], 2),
    "finds_play": lambda s: grid([t for p in SPOTS for t in (tile(s, "play_" + p, f"{p}: gameplay camera, Pip a step away"),
                                                              tile(s, "play_" + p + "_off", f"{p}: the same without the find"))], 2),
    "finds_context": lambda s: grid([tile(s, "ctx_" + p, f"{p}: its place, from 4 m up") for p in SPOTS], 2),
    "props": lambda s: grid([tile(s, "parcel_play", "the parcel on Pip's doormat: gameplay camera on her path"),
                             tile(s, "parcel_close", "the parcel: kraft wrap, felt star sticker, orange ribbon"),
                             tile(s, "parcel_open", "opened: lid on the mat, the magnifier on violet tissue"),
                             tile(s, "rail_close", "the ribbon left tied to the porch rail"),
                             tile(s, "wave_close", "June at the round window, arm down"),
                             tile(s, "wave_close2", "June at the round window, arm up (WaveArm turned)"),
                             tile(s, "wave_street", "the round window from Pip's porch"),
                             tile(s, "lc_hand", "the magnifier in Pip's left fist (LookCloser frame 48)")], 2),
    "string_run": lambda s: grid([tile(s, "run_plaza", "gameplay camera in the heart's south: the run along the hedge"),
                                  tile(s, "run_hedge", "from the heart: the porch string and seven later segments"),
                                  tile(s, "run_bench", "case 01's bench shot: no later segment in it"),
                                  tile(s, "seg_close", "one segment close: crook stakes, cord, three small and one big")], 2),
    "look_closer": lambda s: grid([tile(s, n, lab) for n, lab in (
        ("lc_side_00", "LookCloser frame 0 (Idle 0)"), ("lc_side_18", "frame 18: the magnifier comes up"),
        ("lc_side_34", "frame 34: bent, peering"), ("lc_side_48", "frame 48: a little closer, head tilted"),
        ("lc_side_66", "frame 66: straightening"), ("lc_side_84", "frame 84: back on Idle 0"),
        ("lc_play", "gameplay camera behind Pip at frame 48"), ("lc_hand", "the magnifier in her left fist, frame 48"))], 2),
}


def main():
    src, out = sys.argv[1], sys.argv[2]
    names = sys.argv[3:] or list(SHEETS)
    os.makedirs(out, exist_ok=True)
    for n in names:
        im = SHEETS[n](src)
        im.save(os.path.join(out, n + ".jpg"), quality=88)
        print("sheet", n, im.size)


if __name__ == "__main__":
    main()
