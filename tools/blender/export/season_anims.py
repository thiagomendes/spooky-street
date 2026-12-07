"""The season's new Pip pose (docs/progression-plan.md P3, §3.4): pose maths on the shipped solvers (pip_anims.py,
case01_anims.py, gesture_fit.py), keyed on the rebuilt skeleton and copied into the committed Pip.fbx by
season_takes.py. Nothing shipped is changed.

LookCloser   "look closer" (LOOK_FRAMES): her LEFT hand comes up holding June's magnifier (`PipMagnifier`, season.py,
             riding `Hand_L`), she bends from the hips and peers through the glass at a spot on the ground ahead of her
             (LOOK_SPOT), tilts her head one way, leans a little closer and tilts it the other way, then straightens
             and the hand comes down. Her right hand keeps the pail. It only looks: no nod, no point, no "aha" (D26:
             the child decides what the find means). The magnifier is shown from LOOK_SHOW to LOOK_HIDE (her left
             fingers are closed round it in between). Starts and ends on Idle frame 0; plays once.

Points are in Pip's own axes (X her left, -Y forward, Z up, metres from her root on the ground).
"""
import math
import os
import sys

from mathutils import Matrix, Vector

import case01_anims as c01
import gesture_fit as gf
import pip_anims as pa
from case01_anims import bell, pip_hand, pip_leg, pip_rest, ppoint, ramp
from pip_anims import cape, keyed_still

_ENV = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "env")
if _ENV not in sys.path:
    sys.path.append(_ENV)

FPS = 30
LOOK_FRAMES = 84
LOOK_SHOW, LOOK_HIDE = 6, 78  # the magnifier is in her closed left hand between these frames
LOOK_PEER_FROM, LOOK_PEER_TO = 30, 62  # bent over, the glass between her eyes and the spot
LOOK_SPOT = Vector((0.04, -0.62, 0.0))  # the spot she peers at, on the ground ahead of her
LOOK_LENS = 0.27  # the lens centre's distance from her eyes, along her look at the spot
EYES = Vector((0.0, -0.121, 1.051))  # midway between her eyes at rest (carried by the Head bone)


def magnifier_lens_rest():
    """The lens centre of the held magnifier in Pip's rest (bind) space, as season.py builds it."""
    import season as se
    return se.GRIP + (se.hand_frame().to_3x3() @ se.lens_centre_local())


_LENS = {}


def lens_rest():
    if "p" not in _LENS:
        _LENS["p"] = magnifier_lens_rest()
    return _LENS["p"]


def lens_point(p):
    """Where the held magnifier's lens centre is in pose p."""
    return ppoint(p, "Hand_L", lens_rest())


def eyes_point(p):
    return ppoint(p, "Head", EYES)


def _look_keys():
    rest = pip_rest()
    lift = dict(rest)  # the hand comes up; a first glance down
    lift.update(hy=rest["hy"] - 0.015, hz=rest["hz"] - 0.01, hip_pitch=4, spine_pitch=4, chest_pitch=2, head_pitch=18,
                head_yaw=2, head_roll=0, armR_out=10, elbowR=12, fingersL=64, thumbL=20, hair_back=-2, pail_x=-2)
    cape(lift, [6, 6, 7], flare=[2, 3, 4])
    bend = dict(rest)  # bent from the hips over the spot
    bend.update(hx=rest["hx"] + 0.004, hy=rest["hy"] - 0.09, hz=rest["hz"] - 0.075, hip_pitch=24, spine_pitch=13,
                chest_pitch=8, neck_pitch=10, head_pitch=30, head_yaw=2, head_roll=0, shoulderL=4, shoulderR=2,
                armR_out=16, armR_fwd=4, elbowR=14, fingersL=66, thumbL=22, hair_back=-8, hair_side=0, pail_x=-6,
                pail_y=0)
    cape(bend, [26, 24, 21], flare=[3, 5, 7])
    peer1 = dict(bend)  # one tilt of the head
    peer1.update(head_roll=10, head_yaw=6, chest_yaw=3, hair_side=5, hair_back=-7)
    closer = dict(bend)  # a little closer, the other tilt
    closer.update(hy=bend["hy"] - 0.015, hz=bend["hz"] - 0.012, chest_pitch=11, head_pitch=33, head_roll=-9,
                  head_yaw=-2, chest_yaw=-1, hair_side=-4, hair_back=-9)
    cape(closer, [28, 26, 23], flare=[3, 5, 7], sway=-2)
    hold = dict(closer)
    hold.update(head_roll=-7, hair_side=-3)
    up = dict(rest)  # straightens; the hand on its way down
    up.update(hy=rest["hy"] - 0.05, hz=rest["hz"] - 0.02, hip_pitch=6, spine_pitch=4, head_pitch=10, head_yaw=3,
              armR_out=10, elbowR=12, fingersL=50, thumbL=14, pail_x=5, hair_back=3)
    cape(up, [10, 10, 11], flare=[2, 3, 4], sway=1)
    F = LOOK_FRAMES
    return [(0.0, rest), (12 / F, lift), (26 / F, bend), (40 / F, peer1), (52 / F, closer), (60 / F, hold),
            (72 / F, up), (1.0, rest)]


def hand_turn(along, back):
    """The rotation taking Pip's left hand from its rest orientation to (along, back)."""
    a0, b0 = gf.hand_frame(c01.PIP_RIG, "L")
    m0 = Matrix((a0, b0, a0.cross(b0))).transposed()
    b = (back - along * back.dot(along)).normalized()
    m1 = Matrix((along, b, along.cross(b))).transposed()
    return m1 @ m0.transposed()


def look_target(p):
    """(lens centre, its facing) for pose p: on her line of sight from the eyes to LOOK_SPOT, LOOK_LENS from her
    eyes; the glass faces along that line."""
    eye = eyes_point(p)
    gaze = (LOOK_SPOT - eye).normalized()
    return eye + gaze * LOOK_LENS, gaze


def hold_lens(p, k):
    """Fit her left hand so the lens centre sits on look_target (the glass square to her look), blended in by k."""
    if k <= 0:
        return p
    lens, gaze = look_target(p)
    back = Vector((1.0, 0.0, 0.0))
    turn = hand_turn(gaze, back)
    knuckle_rest = pa.knuckles("L", c01.PIP_RIG)
    target = lens - turn @ (lens_rest() - knuckle_rest)
    q = dict(p)
    for _ in range(3):  # the fit is a little off the asked orientation: correct the knuckle target by the lens miss
        pip_hand(q, "L", target, along=gaze, back=back, k=1.0)  # a correction starts from the last answer
        miss = lens - lens_point(q)
        if miss.length < 0.004:
            break
        target = target + miss
    return c01.mix(p, q, c01.arm_keys("L", twist=False), k)


def pip_look_closer(u):
    """LookCloser (LOOK_FRAMES): see the module docstring."""
    if u <= 0.0 or u >= 1.0:
        return pa.idle(0.0)
    f = u * LOOK_FRAMES
    c01.at_frame("LookCloser", f)
    p = keyed_still(c01._keys("look_closer", _look_keys, c01.PIP_RIG), u)
    rest = pip_rest()
    # her fingers close round the handle quickly before it shows, and open after it has gone
    grip = ramp(f, 1, LOOK_SHOW) * (1 - ramp(f, LOOK_HIDE, 83))
    p["fingersL"] = rest["fingersL"] + (66 - rest["fingersL"]) * grip
    p["thumbL"] = 22 * grip
    pip_leg(p, "R", ppoint(rest, "Foot_R"))
    pip_leg(p, "L", ppoint(rest, "Foot_L"))
    # the left side of the cape swings back out of the arm's way while the hand is up
    w = ramp(f, 6, 16) * (1 - ramp(f, 66, 78))
    for i, d in ((1, 6.0), (2, 14.0), (3, 18.0)):
        p[f"capeL{i}_back"] += d * w
    k = ramp(f, 4, 24) * (1 - ramp(f, 64, 80))
    hold_lens(p, k)
    return p


def pose_at(p, rig):
    return c01.pip_pose_at(p, rig)


PIP_CLIPS = [
    ("LookCloser", pip_look_closer, LOOK_FRAMES, False, 0.0,
     f"bend and peer through the magnifier (shown frames {LOOK_SHOW}-{LOOK_HIDE}, peering {LOOK_PEER_FROM}-"
     f"{LOOK_PEER_TO}); starts and ends on Idle frame 0"),
]


def lens_report(frames=LOOK_FRAMES):
    """Per frame: the lens centre's miss from its target and its height, for the log and the evidence."""
    out = []
    for f in range(frames + 1):
        u = f / frames
        p = pip_look_closer(u)
        if 0 < u < 1:
            lens, _g = look_target(p)
            out.append((f, round((lens - lens_point(p)).length, 4), [round(c, 3) for c in lens_point(p)],
                        [round(c, 3) for c in eyes_point(p)]))
    return out
