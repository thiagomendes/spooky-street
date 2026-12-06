"""Case 01 "The Lantern on Pip's Porch" poses (WP6, docs/case01-lantern.md §9 and §10): new clips for Pip, June and
Aunt Kit, as pose maths on the shipped solvers (pip_anims.py, junekit_anims.py, gesture_fit.py). Nothing shipped is
changed: case01_takes.py keys these on the rebuilt skeletons and copies only the new takes into the committed FBX.

Pip (on her own rig; her pail hangs from the right hand's `Pail` bone)
  Measure         she sets her LEFT boot down beside a print, leans over it with a hand on her knee, looks from one to
                  the other (two tilts of the head, nothing more: she compares, she never concludes), and steps back.
  FoldLantern     at the lantern table: she sets her pail on the table, folds a bat lantern with both hands (a fold,
                  a crease, a corner, the wings pinched open), lifts it up beside her to look at it, lays it down,
                  picks her pail up again. The pail is moved by the `Pail` bone's own location while it stands.
June (seated clips on the stool of KneeTap, JUNE_SEAT)
  ShyHello        standing: she holds her cape closed at her collar, dips her head, peeks up, a small finger wave
                  beside her chin, a scuff of her right toe; no prop, no direction (it may play before the deductions).
  StarPaper       SEATED LOOP: the blue star paper held on her knees in her left hand, her right hand traces a star on
                  it, then she lifts it to look at it. Its own frame 0 is the rest of StarPaperLookUp.
  StarPaperLookUp seated: from StarPaper frame 0 she looks up from the paper at whoever came, shy, and back down.
  HangLantern     standing: the bat lantern comes out from her cape in both hands, she reaches up on her toes and
                  hangs it on a hook in front of her, lets go, clasps her hands under her chin, a happy bounce.
Aunt Kit
  PinBadge        theatrical: a breath and a flourish of the crystal-ball lantern, down on one knee and then both,
                  the badge shown high in her left hand, pinned on the back of Pip's cape (Pip stands in front of
                  her, facing away), two pats, open arms, and up again. The long skirt is one rigid bone: kneeling,
                  it is squashed and widened by the `Skirt` bone's scale so it pools round her knees (SCALES).

Every one-shot starts and ends on its rest loop's frame 0 (Idle; StarPaper for StarPaperLookUp). Points are in the
character's own axes (X her left, -Y forward, Z up, metres from the root on the ground).
"""
import math

import numpy as np
from mathutils import Vector

import gesture_fit as gf
import junekit_anims as jk
import pip_anims as pa
from pip_anims import TAU, cape, keyed_still, smooth

FPS = 30
PIP_RIG = None


def bind_pip(rig):
    global PIP_RIG
    PIP_RIG = rig
    pa.RIG = rig


def ramp(f, a, b):
    return smooth((f - a) / (b - a))


def bell(f, c, w):
    return math.exp(-((f - c) / w) ** 2)


def mix(p, q, keys, k):
    """Blend the named keys of pose q into p by k (in place)."""
    for key in keys:
        p[key] += (q[key] - p[key]) * k
    return p


def solve_point(p, keys, at, target, steps=30, limits=None):
    """Damped least squares: adjust pose angles `keys` until at(p) is on `target` (in place)."""
    target = Vector(target)
    limits = limits or {}
    for _ in range(steps):
        now = at(p)
        err = target - now
        if err.length < 1.5e-4:
            break
        J = np.zeros((3, len(keys)))
        for j, k in enumerate(keys):
            q = dict(p)
            q[k] += 0.5
            J[:, j] = list((at(q) - now) / 0.5)
        step = J.T @ np.linalg.solve(J @ J.T + 1e-5 * np.eye(3), np.array(list(err)))
        step = np.clip(step, -12.0, 12.0)
        for j, k in enumerate(keys):
            p[k] += float(step[j])
            if k in limits:
                p[k] = min(limits[k][1], max(limits[k][0], p[k]))
    return p


ARM = ("arm{S}_fwd", "arm{S}_out", "arm{S}_twist", "elbow{S}")


# Joint ranges for every hand fit: without them the solver can reach a knuckle target through a folded-back elbow or
# an arm wound round past itself (the same hand, an impossible arm, and a cape that follows it).
ARM_LIMITS = {"arm{S}_fwd": (-55.0, 175.0), "arm{S}_out": (-35.0, 110.0), "arm{S}_twist": (-80.0, 80.0),
              "elbow{S}": (0.0, 150.0), "hand{S}_pitch": (-80.0, 80.0), "hand{S}_side": (-50.0, 50.0),
              "hand{S}_twist": (-110.0, 110.0)}


def arm_limits(S):
    return {k.format(S=S): v for k, v in ARM_LIMITS.items()}


def seed_arm(q, S):
    """Start a hand fit from a bent, forward arm (as KneeTap's) when the arm hangs, so the solve begins in range."""
    if q[f"elbow{S}"] < 20.0:
        q.update({f"arm{S}_fwd": max(q[f"arm{S}_fwd"], 30.0), f"elbow{S}": 50.0})
    for k, (lo, hi) in arm_limits(S).items():
        if k in q:  # Pip's wrist has no twist
            q[k] = min(hi, max(lo, q[k]))
    return q


def arm_keys(S, wrist=True, twist=True):
    keys = [k.format(S=S) for k in ARM]
    if wrist:
        keys += [f"hand{S}_pitch", f"hand{S}_side"] + ([f"hand{S}_twist"] if twist else [])
    return keys


# Warm starts: key_clips evaluates a clip frame by frame, in order. A hand fit seeded from the previous frame's answer
# stays on the same arm (no flip to another solution between two frames when a seed or a target changes).
CTX = {"clip": None, "f": None}
WARM = {}


def at_frame(clip, f):
    """The clip and frame the next hand fits belong to (None: fit cold)."""
    CTX.update(clip=clip, f=f)


def warm_seed(q, tag, keys):
    w = WARM.get((CTX["clip"], tag))
    if CTX["clip"] is not None and w is not None and 0.0 < CTX["f"] - w[0] <= 1.01:
        q.update({k: w[1][k] for k in keys if k in w[1]})
    return q


def warm_store(q, tag, keys):
    if CTX["clip"] is not None:
        WARM[(CTX["clip"], tag)] = (CTX["f"], {k: q[k] for k in keys if k in q})


def blend_dir(dirs, f):
    """A direction that turns smoothly through [(frame, Vector)] (each turn eases over the frames between)."""
    v = Vector(dirs[0][1])
    for (f0, _a), (f1, b) in zip(dirs, dirs[1:]):
        v = v.lerp(Vector(b), ramp(f, f0, f1))
    return v.normalized()


# --- Pip ---------------------------------------------------------------------------------------------------

def pfk(p, rig=None):
    """Pip's forward kinematics in gesture_fit's shape: (None, None, absolute rotations, joint positions)."""
    A, pos = pa.fk(p, rig or PIP_RIG)
    return None, None, A, pos


def ppoint(p, bone, local=None):
    return pa.bone_point(p, bone, local, PIP_RIG)


def pip_rest():
    """Idle frame 0 with its ground drop made explicit (ground 0, the same hips), so key poses can move the hips
    and the legs can be solved onto the floor."""
    p = pa.idle(0.0)
    _D, off = pa.solve(p, PIP_RIG)
    p.update(ground=0.0, hx=off.x, hy=off.y, hz=off.z)
    return p


def pip_leg(p, S, ankle):
    return solve_point(p, [f"leg{S}_fwd", f"leg{S}_out", f"knee{S}"], lambda q: ppoint(q, "Foot_" + S), ankle,
                       steps=60, limits={f"knee{S}": (0.0, 150.0)})


def pip_hand(p, S, target, along=None, back=None, elbow=None, k=1.0):
    """Fit Pip's hand S (knuckles on target, optional orientation) and blend it in by k."""
    if k <= 0:
        return p
    q = warm_seed(seed_arm(dict(p), S), S, arm_keys(S, twist=False))
    gf.fit_hand(pfk, PIP_RIG, q, S, target, along, back, keys=arm_keys(S, twist=False), elbow=elbow, limits=arm_limits(S))
    warm_store(q, S, arm_keys(S, twist=False))
    return mix(p, q, arm_keys(S, twist=False), k)


MEASURE_FRAMES = 96
MEASURE_DOWN, MEASURE_UP = 26, 72  # her left boot is down from frame 26; still to frame 68, then the heel eases up into the step at 72
MEASURE_ANKLE = Vector((0.085, -0.28, 0.0))  # her left ankle while planted (z: her rest ankle height)


def _measure_keys():
    rest = pip_rest()
    shift = dict(rest)  # weight onto the right foot before the step
    shift.update(hx=rest["hx"] - 0.028, hip_roll=-3.5, spine_roll=2.0, chest_roll=1.0, head_pitch=8, head_yaw=4,
                 head_roll=2, armL_out=8, elbowL=16, armR_out=12, elbowR=12, hair_side=-2)
    cape(shift, [4, 5, 6], flare=[2, 3, 4], sway=-2)
    step = dict(rest)  # the boot goes forward; she watches it land
    step.update(hx=rest["hx"] - 0.006, hy=rest["hy"] - 0.075, hz=rest["hz"] - 0.022, hip_pitch=7, spine_pitch=6,
                chest_pitch=4, neck_pitch=4, head_pitch=22, head_yaw=8, head_roll=0, armL_out=14, armL_fwd=6,
                elbowL=22, armR_out=10, elbowR=12, hair_back=-3, pail_x=-4)
    cape(step, [8, 9, 10], flare=[2, 3, 4])
    lean = dict(rest)  # bent over the two prints: hand on her knee
    lean.update(hx=rest["hx"] + 0.004, hy=rest["hy"] - 0.10, hz=rest["hz"] - 0.07, hip_pitch=24, spine_pitch=13,
                chest_pitch=8, neck_pitch=8, head_pitch=24, head_yaw=10, head_roll=-2, spine_yaw=4, chest_yaw=4,
                shoulderL=4, shoulderR=2, armR_out=16, armR_fwd=4, elbowR=14, handL_pitch=-30, fingersL=12,
                hair_back=-8, hair_side=1, pail_x=-6, pail_y=0)
    cape(lean, [26, 24, 21], flare=[3, 5, 7])
    look1 = dict(lean)  # this one…
    look1.update(head_roll=10, head_yaw=16, chest_yaw=7, hair_side=5, hair_back=-7)
    look2 = dict(lean)  # …and that one, a little closer
    look2.update(head_roll=-9, head_yaw=4, chest_yaw=1, chest_pitch=11, head_pitch=27, hy=lean["hy"] - 0.01,
                 hair_side=-4, hair_back=-9)
    cape(look2, [27, 25, 22], flare=[3, 5, 7], sway=-2)
    up = dict(rest)  # straightens, still standing over it
    up.update(hy=rest["hy"] - 0.07, hz=rest["hz"] - 0.025, hip_pitch=6, spine_pitch=4, head_pitch=12, head_yaw=5,
              armL_out=10, elbowL=18, armR_out=10, elbowR=12, pail_x=5, hair_back=3)
    cape(up, [10, 10, 11], flare=[2, 3, 4], sway=1)
    back = dict(shift)
    back.update(head_pitch=4, head_yaw=2, hair_side=-1)
    F = MEASURE_FRAMES
    return [(0.0, rest), (8 / F, shift), (22 / F, step), (34 / F, lean), (46 / F, look1), (57 / F, look2),
            (66 / F, lean), (76 / F, up), (86 / F, back), (1.0, rest)]


_CACHE = {}


def _keys(name, build, rig):
    k = (name, id(rig))
    if k not in _CACHE:
        _CACHE[k] = build()
    return _CACHE[k]


def pip_measure(u):
    """Measure (MEASURE_FRAMES): her left boot set down beside a print (planted MEASURE_DOWN..MEASURE_UP at
    MEASURE_ANKLE), a lean with her left hand on her knee, two looks from boot to print, and back to Idle frame 0."""
    if u <= 0.0 or u >= 1.0:
        return pa.idle(0.0)
    f = u * MEASURE_FRAMES
    at_frame(None, None)
    p = keyed_still(_keys("measure", _measure_keys, PIP_RIG), u)
    rest = pip_rest()
    ank_l, ank_r = ppoint(rest, "Foot_L"), ppoint(rest, "Foot_R")
    goal = Vector((MEASURE_ANKLE.x, MEASURE_ANKLE.y, ank_l.z))
    out, home = ramp(f, 10, MEASURE_DOWN), ramp(f, MEASURE_UP, 88)
    t = out * (1 - home)
    ankle = ank_l.lerp(goal, t)
    swing = math.sin(math.pi * out) if f < MEASURE_DOWN else (math.sin(math.pi * home) if f > MEASURE_UP else 0.0)
    ankle.z += 0.05 * swing
    peel = 14 * (bell(f, 10, 2.5) + bell(f, 72, 2.5))  # the heel peels off before each step
    p["footL"] = -10 * swing + peel
    p["toeL"] = 0.9 * peel * (1 - swing)  # the toes stay flat on the floor while the heel peels
    if peel > 0.5 and swing < 0.3:  # on the ball of the foot: the ankle rises about it
        toe = ppoint(rest, "Toe_L") + (ankle - ank_l)
        ball = Vector((toe.x, toe.y, 0.0))
        ankle = ball + pa.rx(peel) @ (ankle - ball)
    pip_leg(p, "R", ank_r)
    pip_leg(p, "L", ankle)
    # the side panels of the cape swing back out of the hands' way while the arms move (the hands pass in front)
    wl = ramp(f, 23, 29) * (1 - ramp(f, 34, 40)) + ramp(f, 61, 66) * (1 - ramp(f, 73, 79))
    wr = ramp(f, 14, 19) * (1 - ramp(f, 26, 31))
    for S, w in (("L", wl), ("R", wr)):
        for i, d in ((1, 4.0), (2, 12.0), (3, 16.0)):
            p[f"cape{S}{i}_back"] += d * w
    # her left hand on her left thigh, just above the knee, while she leans
    k = ramp(f, 27, 36) * (1 - ramp(f, 63, 73))
    if k > 0:
        knee = ppoint(p, "LowerLeg_L")
        A = pfk(p)[2]
        thigh = A["UpperLeg_L"] @ Vector((0, 0, 1))
        pip_hand(p, "L", knee + thigh * 0.075 + Vector((0.042, -0.116, 0.0)), along=Vector((0.05, -0.45, -0.89)),
                 back=Vector((0.2, -0.9, 0.35)), k=k)
    return p


# The lantern table (LanternArt): top 0.62 m; she stands with its front edge FOLD_EDGE ahead of her.
FOLD_FRAMES = 132
FOLD_EDGE = 0.30
TABLE_TOP = 0.62
PAIL_GRIP_DROP = 0.207  # from the Pail bone (the grip) down to the pail's base (Pip.fbx)
FOLD_PAIL = Vector((-0.27, -0.42, TABLE_TOP + PAIL_GRIP_DROP + 0.004))  # the grip while the pail stands on the table
FOLD_PAIL_DOWN, FOLD_PAIL_UP = 18, 112  # the pail stands on the table from frame 18 to frame 112
FOLD_PAPER = Vector((0.02, -0.47, TABLE_TOP))  # the middle of the paper on the table
FOLD_SHOW, FOLD_SET_DOWN = 88, 104  # the bat lantern hangs from her left hand from SHOW until it is laid down at SET_DOWN
FOLD_HELD = Vector((0.42, -0.13, 1.05))  # her left knuckles holding the lantern up out to her left (face clear)
FOLD_CLEAR = 0.05  # the knuckles' least height over the table top while the hands work on it
FOLD_LAY = Vector((0.33, -0.46, TABLE_TOP + 0.05))  # where her left hand lays it down (the lantern's ring)


def _fold_keys():
    rest = pip_rest()
    base = dict(rest)
    base.update(hy=rest["hy"] - 0.02, hip_pitch=5, spine_pitch=5, chest_pitch=4, neck_pitch=4, head_pitch=24,
                shoulderL=3, shoulderR=3, fingersL=10, fingersR=10, hair_back=-3)
    cape(base, [7, 8, 9], flare=[2, 3, 4])
    pail = dict(base)  # lifting the pail onto the table
    pail.update(hy=rest["hy"] - 0.04, chest_yaw=-8, spine_yaw=-4, armL_out=7, head_yaw=-14, head_pitch=18, hip_pitch=7)
    cape(pail, [13, 15, 17], flare=[3, 6, 8])  # the cape hangs plumb while she leans, clear of her left hand
    work1 = dict(base)
    work1.update(head_yaw=6, head_roll=-4, chest_yaw=3)
    work2 = dict(base)
    work2.update(head_yaw=-2, head_roll=6, chest_yaw=-2, head_pitch=27, hair_side=3)
    pinch = dict(base)
    pinch.update(head_pitch=26, head_roll=0, hy=rest["hy"] - 0.03, spine_pitch=7)
    show = dict(rest)  # up and out to her left: look!
    show.update(hy=rest["hy"] - 0.01, chest_yaw=14, spine_yaw=6, head_yaw=34, head_pitch=-10, head_roll=10,
                spine_pitch=-1, chest_pitch=-3, shoulderL=8, shoulderR=4, hair_side=6, hair_back=4, fingersR=40)
    cape(show, [4, 6, 8], flare=[2, 3, 4], sway=3)
    bounce = dict(show)
    bounce.update(hz=rest["hz"] - 0.035, head_roll=-6, head_pitch=-6, hair_back=8, hair_side=-3)
    cape(bounce, [7, 10, 13], flare=[3, 4, 6], sway=-2)
    lay = dict(base)
    lay.update(chest_yaw=12, head_yaw=20, head_pitch=22, hip_pitch=8)
    cape(lay, [13, 15, 17], flare=[3, 6, 8])  # plumb, as at the grab: her right hand comes up past it
    grab = dict(base)
    grab.update(chest_yaw=-8, spine_yaw=-4, armL_out=7, head_yaw=-12, head_pitch=18, hip_pitch=7)
    cape(grab, [13, 15, 17], flare=[3, 6, 8])
    settle = dict(base)
    cape(settle, [14, 16, 18], flare=[4, 8, 10])  # her left hand brings the pail home past the cape
    F = FOLD_FRAMES
    return [(0.0, rest), (10 / F, pail), (FOLD_PAIL_DOWN / F, pail), (28 / F, work1), (44 / F, work2),
            (60 / F, work1), (74 / F, pinch), (82 / F, pinch), (FOLD_SHOW / F, show), (94 / F, bounce),
            (99 / F, show), (FOLD_SET_DOWN / F, lay), (FOLD_PAIL_UP / F, grab), (122 / F, settle), (1.0, rest)]


def _path(f, pts):
    """Piecewise-smooth path through [(frame, point)]."""
    if f <= pts[0][0]:
        return Vector(pts[0][1])
    for (f0, a), (f1, b) in zip(pts, pts[1:]):
        if f <= f1:
            return Vector(a).lerp(Vector(b), smooth((f - f0) / (f1 - f0)))
    return Vector(pts[-1][1])


def pail_reach(p, f, grip, k):
    """Her right arm carries the pail's grip (the `Pail` bone) to `grip`, blended in by k: a limited hand fit on the
    knuckles, offset by the grip. Carrying it to the table (to FOLD_PAIL_DOWN) each frame is warm-started from the
    frame before, so the arm never flips between two frames; the arm that set it down is kept, and fetching it back
    every frame starts from that arm (warm-starting the fetch from the hanging arm walked it out to its limits,
    sideways, and missed the grip)."""
    if k <= 0:
        return p
    keys = arm_keys("R", twist=False)
    at_frame("FoldLantern", f)
    q = seed_arm(dict(p), "R")
    table = WARM.get(("FoldLantern", "R:pail@table"))
    if f > FOLD_PAIL_DOWN + 1 and table is not None:
        q.update(table[1])
    else:
        q = warm_seed(q, "R:pail", keys)
    for _ in range(3):
        off = ppoint(q, "Fingers_R") - ppoint(q, "Pail")
        gf.fit_hand(pfk, PIP_RIG, q, "R", Vector(grip) + off, keys=keys, limits=arm_limits("R"))
    warm_store(q, "R:pail", keys)
    if abs(f - FOLD_PAIL_DOWN) < 1e-3:
        warm_store(q, "R:pail@table", keys)
    at_frame(None, None)
    return mix(p, q, keys, k)


def pip_fold(u):
    """FoldLantern (FOLD_FRAMES), at the lantern table: pail on the table (FOLD_PAIL_DOWN), the fold, the crease, a
    corner, the wings pinched open, the bat lantern up beside her (FOLD_SHOW), laid on the table (FOLD_SET_DOWN), the
    pail picked up (FOLD_PAIL_UP), back to Idle frame 0. The key `_pail_on` (0/1) stands the pail on the table.
    The pail always travels above the table top (lifted first, then over, then set down) and the hands stay above
    it: knuckles at least FOLD_CLEAR over the top, fingers flat."""
    if u <= 0.0 or u >= 1.0:
        p = pa.idle(0.0)
        p["_pail_on"] = 0.0
        return p
    f = u * FOLD_FRAMES
    at_frame(None, None)
    p = keyed_still(_keys("fold", _fold_keys, PIP_RIG), u)
    rest = pip_rest()
    for S in "LR":
        pip_leg(p, S, ppoint(rest, "Foot_" + S))
    P = FOLD_PAPER
    c = FOLD_CLEAR
    flat_r, back_r = Vector((0.15, -0.92, -0.3)), Vector((0.0, -0.3, 0.95))
    p["_pail_on"] = 1.0 if FOLD_PAIL_DOWN <= f < FOLD_PAIL_UP else 0.0
    grip0 = ppoint(rest, "Pail")
    over = FOLD_PAIL + Vector((0.0, 0.03, 0.07))
    near = Vector((-0.24, -0.17, FOLD_PAIL.z + 0.07))
    carry = [(0, grip0), (9, near), (14, over), (FOLD_PAIL_DOWN, FOLD_PAIL)]
    fetch = [(99, grip0), (105, near), (108, over), (FOLD_PAIL_UP, FOLD_PAIL), (116, over),
             (120, near), (127, grip0)]
    corner = P + Vector((-0.1, 0.07, c + 0.01))
    if f <= FOLD_PAIL_DOWN or f >= 100:  # the right hand carries the pail (it hangs still from the grip meanwhile)
        if f <= FOLD_PAIL_DOWN:
            target, k = _path(f, carry), ramp(f, 0, 6)
        else:
            target, k = _path(f, fetch), ramp(f, 99, 104) * (1 - ramp(f, 125, 131))  # up close to her, then over
        pail_reach(p, f, target, k)
        hold = ramp(f, 0, 4) if f <= FOLD_PAIL_DOWN else ramp(f, 100, 104) * (1 - ramp(f, 124, 130))
        p["pail_x"] *= 1 - hold
        p["pail_y"] *= 1 - hold
    elif f < 99:  # off the handle, up and over to the paper's near corner; holds it down; lets go for the show
        lift = FOLD_PAIL + Vector((0.04, 0.06, 0.06))
        right = [(FOLD_PAIL_DOWN, FOLD_PAIL), (21, lift), (25, corner), (74, corner),
                 (80, P + Vector((-0.035, 0.0, c + 0.01))), (FOLD_SHOW, P + Vector((-0.04, 0.12, 0.2))), (95, Vector((-0.2, -0.12, 0.72)))]
        pail_reach(p, f, FOLD_PAIL, 1 - ramp(f, 19, 23))
        pip_hand(p, "R", _path(f, right), along=flat_r, back=back_r, k=ramp(f, 18, 22) * (1 - ramp(f, 91, 98)))
        p["fingersR"] = 6 if f < 76 else 6 + 30 * ramp(f, 76, 80)
    # left hand: lifts the far edge over, creases it, folds a corner, pinches the wings, then the lantern
    left = [(18, ppoint(rest, "Fingers_L")), (22, Vector((0.24, -0.2, 0.76))), (26, P + Vector((0.09, -0.11, c + 0.01))),
            (30, P + Vector((0.09, -0.12, 0.09))), (36, P + Vector((0.08, 0.0, 0.12))),
            (40, P + Vector((0.09, 0.05, c))), (50, P + Vector((-0.03, 0.05, c))), (54, P + Vector((0.11, -0.05, c + 0.02))),
            (58, P + Vector((0.12, -0.06, 0.08))), (63, P + Vector((0.03, 0.02, 0.06))), (66, P + Vector((0.03, 0.02, c))),
            (72, P + Vector((0.035, 0.0, c + 0.01))), (78, P + Vector((0.035, 0.0, c + 0.01))),
            (80, P + Vector((0.08, 0.0, c + 0.03))), (FOLD_SHOW, FOLD_HELD), (99, FOLD_HELD),
            (FOLD_SET_DOWN, FOLD_LAY), (110, FOLD_LAY + Vector((0, 0.06, 0.1))), (115, Vector((0.3, -0.16, 0.74))), (119, Vector((0.3, -0.08, 0.6))), (124, ppoint(rest, "Fingers_L"))]
    kl = ramp(f, 17, 23) * (1 - ramp(f, 116, 124))
    at = _path(f, left)
    along_l = blend_dir([(79, Vector((-0.15, -0.92, -0.3))), (85, Vector((0.25, -0.35, 0.9))),
                         (96, Vector((0.25, -0.35, 0.9))), (104, Vector((0.1, -0.85, -0.5)))], f)
    back_l = blend_dir([(79, Vector((0.0, -0.3, 0.95))), (85, Vector((0.9, 0.2, -0.1))),
                        (96, Vector((0.9, 0.2, -0.1))), (104, Vector((0.3, -0.45, 0.84)))], f)
    pip_hand(p, "L", at, along=along_l, back=back_l, k=kl)
    if f < 82:
        p["fingersL"] = 8 + 26 * bell(f, 30, 3) + 26 * bell(f, 56, 3) + 30 * ramp(f, 68, 72)
    else:
        p["fingersL"] = rest["fingersL"] + (44 - rest["fingersL"]) * (1 - ramp(f, FOLD_SET_DOWN, 108))
    if 72 < f < 82:  # the wings pinched open: both hands part a little
        w = bell(f, 77, 2.5)
        p["armL_out"] += 4 * w
        p["armR_out"] += 4 * w
    p["pail_world"] = 1.0
    return p


def pip_pose_at(p, rig):
    """(deltas, offsets) for key_clips: the solver's, plus the `Pail` bone's own location while the pail stands on
    the table in FoldLantern (it is then upright, where FOLD_PAIL says, whatever the hand does)."""
    D, offset = pa.solve(p, rig)
    offsets = {"Hips": offset}
    if "_pail_on" in p:
        delta = Vector()
        if p["_pail_on"] > 0.5:
            A, pos = pa.fk(p, rig)
            D["Pail"] = A["Hand_R"].transposed()
            delta = A["Hand_R"].transposed() @ (FOLD_PAIL - pos["Pail"])
        offsets["Pail"] = delta
    return D, offsets


# --- June ----------------------------------------------------------------------------------------------------

def jpoint(p, bone, local=None):
    return jk.point(p, bone, local)


def june_rest():
    p = jk.june_idle(0.0)
    off = jk.fk(p, jk.RIG)[1]["Hips"]
    p.update(ground=0.0, hx=off.x, hy=off.y, hz=off.z)
    return p


def jleg(p, S, ankle):
    return jk.reach(p, [f"leg{S}_fwd", f"leg{S}_out", f"knee{S}"], "Foot_" + S, ankle, steps=24)


def jhand(p, S, target, along=None, back=None, elbow=None, k=1.0, keys=None):
    if k <= 0:
        return p
    q = warm_seed(seed_arm(dict(p), S), S, keys or arm_keys(S))
    gf.fit_hand(jk.fk, jk.RIG, q, S, target, along, back, keys=keys, elbow=elbow, limits=arm_limits(S), steps=60)
    warm_store(q, S, keys or arm_keys(S))
    return mix(p, q, keys or arm_keys(S), k)


def _door(p, S, k, door=36.0):
    """The cape's side panel opens like a door so the forearm of side S comes out through the front."""
    p.update({f"cape{S}1_open": p[f"cape{S}1_open"] + door * 0.35 * k, f"cape{S}2_open": p[f"cape{S}2_open"] + door * k,
              f"cape{S}3_open": p[f"cape{S}3_open"] + door * 0.75 * k})
    for i, fl in ((1, 2.0), (2, 9.0), (3, 7.0)):
        p[f"cape{S}{i}_flare"] += fl * k
    p["cape_arm"] = 1.0 - 0.3 * k
    return p


HELLO_FRAMES = 72


def june_shy_hello(u):
    """Hello…: her hands come out of the cape and fold together in front of her tummy, her head dips and tilts, she
    peeks up, a small wave of her right hand at her shoulder (the elbow stays down by her side; three wiggles), her
    right toe scuffs the floor, a sway; back to Idle frame 0. No prop and no direction: it may play before the
    deductions (D26)."""
    if u <= 0.0 or u >= 1.0:
        return jk.june_idle(0.0)
    f = u * HELLO_FRAMES
    at_frame("ShyHello", f)
    rest = june_rest()
    up = ramp(f, 0, 14) * (1 - ramp(f, 56, 70))
    peek = ramp(f, 26, 33) * (1 - ramp(f, 46, 53))
    shy = dict(rest)
    shy.update(hip_yaw=-4, spine_yaw=-3, chest_yaw=-6, spine_pitch=4, chest_pitch=4, neck_pitch=4, head_pitch=8,
               head_roll=12, head_yaw=-8, shoulderL=9, shoulderR=7, hx=rest["hx"] - 0.008, hip_roll=1.5,
               braid1_y=2, braid2_y=3, hat_side=5, hat_back=-2)
    p = jk.blend(rest, shy, up)
    sway = math.sin(TAU * (f - 8) / 34.0) * up
    p.update(hip_yaw=p["hip_yaw"] + 5 * sway, chest_yaw=p["chest_yaw"] + 3 * sway, head_roll=p["head_roll"] - 4 * peek,
             head_pitch=p["head_pitch"] - 12 * peek, head_yaw=p["head_yaw"] + 6 * peek,
             braid2_y=p["braid2_y"] - 4 * sway, hat_side=p["hat_side"] - 3 * sway, cape_sway=p["cape_sway"] - 2 * sway)
    # the right toe scuffs: heel up, the toes flat on the floor, twisting
    scuff = ramp(f, 10, 18) * (1 - ramp(f, 50, 58))
    twist = math.sin(TAU * (f - 14) / 18.0) * scuff
    p["footR"] = 26 * scuff
    p["toeR"] = 0.9 * p["footR"]
    p["legR_twist"] = 12 * twist
    for S in "LR":
        ankle = jpoint(rest, "Foot_" + S)
        if S == "R" and scuff > 0:
            toe = jpoint(rest, "Toe_R")
            ball = Vector((toe.x, toe.y, 0.0))
            ankle = ball + jk.rx(p["footR"]) @ (ankle - ball)
        jleg(p, S, ankle)
    p["ground"] = 0.0
    # both hands out of the cape (forward first, clear of her thighs), folded in front of her tummy
    k = ramp(f, 0, 10) * (1 - ramp(f, 60, 70))
    door = ramp(f, 0, 10) * (1 - ramp(f, 60, 70))
    _door(p, "L", door, 28)
    _door(p, "R", door, 30)
    fold = Vector((-0.045, -0.25, 0.86))  # her hands meet to the right of her braid and in front of it
    out = Vector((0.0, -0.11, 0.07))
    rest_l, rest_r = jpoint(rest, "Fingers_L"), jpoint(rest, "Fingers_R")
    wave = Vector((-0.14, -0.23, 1.07))
    left = [(0, rest_l), (5, rest_l + out), (12, fold + Vector((0.03, 0.0, 0.0))), (58, fold + Vector((0.03, 0.0, 0.0))),
            (64, rest_l + out), (70, rest_l)]
    right = [(0, rest_r), (5, rest_r + out), (12, fold + Vector((-0.03, -0.01, 0.015))), (20, fold + Vector((-0.03, -0.01, 0.015))),
             (28, wave), (48, wave), (55, fold + Vector((-0.03, -0.01, 0.015))), (58, fold + Vector((-0.03, -0.01, 0.015))),
             (64, rest_r + out), (70, rest_r)]
    jhand(p, "L", _path(f, left), along=Vector((-0.6, -0.78, -0.15)), back=Vector((0.25, -0.35, 0.9)),
          elbow=Vector((0.2, -0.02, 0.86)), k=k)
    p["fingersL"] = rest["fingersL"] + (22 + 8 * math.sin(TAU * f / 14.0) * up - rest["fingersL"]) * k
    w = ramp(f, 19, 28) * (1 - ramp(f, 48, 57))
    along_r = Vector((0.6, -0.78, -0.15)).lerp(Vector((0.1, -0.15, 0.98)), w).normalized()
    back_r = Vector((-0.25, -0.35, 0.9)).lerp(Vector((-0.1, 0.98, 0.1)), w).normalized()
    jhand(p, "R", _path(f, right), along=along_r, back=back_r, elbow=Vector((-0.2, -0.04, 0.86)), k=k)
    wig = math.sin(TAU * (f - 28) / 9.0) * ramp(f, 27, 30) * (1 - ramp(f, 45, 48))
    p["handR_side"] += 14 * wig
    p["fingersR"] = rest["fingersR"] + (22 * (1 - w) + 6 * abs(wig) - rest["fingersR"]) * k
    return p


# June's seated work: the seat of KneeTap; the star paper (JuneStarPaper, 0.21 x 0.15) is held at its left edge by her
# left hand and rides it (parent it to Hand_L with its offset at StarPaper frame 0).
PAPER_FRAMES = 120
LOOKUP_FRAMES = 75
PAPER_CENTRE = Vector((-0.02, -0.27, 0.62))  # the paper's middle at StarPaper frame 0
PAPER_NORMAL = Vector((0.0, 0.62, 0.78)).normalized()  # tilted up toward her face
PAPER_X = Vector((1.0, 0.0, 0.0))  # its long side runs across her lap
PAPER_HALF = (0.105, 0.075)


def _paper_frame(p, hand_local):
    """(centre, x axis, y axis, normal) of the paper riding her left hand in pose p."""
    A = jk.fk(p, jk.RIG)[2]
    h = jpoint(p, "Hand_L")
    c, x, n = hand_local
    centre = h + A["Hand_L"] @ c
    xa, na = A["Hand_L"] @ x, A["Hand_L"] @ n
    return centre, xa, na.cross(xa), na


def _sit_base(a):
    p = jk._june_sit(a)
    p.update(spine_pitch=p["spine_pitch"] + 6, chest_pitch=p["chest_pitch"] + 4, neck_pitch=2, head_pitch=24,
             head_roll=-3, head_yaw=-3, shoulderL=4, shoulderR=4)
    p["cape_arm"] = 0.4  # both hands are on the paper in front of her: the side panels follow the arms less (no wings)
    return p


def _paper_hold(p, k=1.0):
    """Left hand: knuckles at the paper's left edge, the hand under it."""
    target = PAPER_CENTRE + PAPER_X * (PAPER_HALF[0] + 0.005) + PAPER_NORMAL * -0.012
    jhand(p, "L", target, along=_HOLD_ALONG, back=_HOLD_BACK, k=k)
    p["fingersL"] = 38
    p["thumbL"] = -20
    return p


_PAPER_LOCAL = {}


def paper_local():
    """The paper's placement in her left hand's frame (from StarPaper frame 0): (centre offset, x, normal)."""
    key = id(jk.RIG)
    if key not in _PAPER_LOCAL:
        p = _paper_hold(_sit_base(0.0))
        A = jk.fk(p, jk.RIG)[2]
        h = jpoint(p, "Hand_L")
        R = A["Hand_L"].transposed()
        _PAPER_LOCAL[key] = (R @ (PAPER_CENTRE - h), R @ PAPER_X, R @ PAPER_NORMAL)
    return _PAPER_LOCAL[key]


_HOLD_ALONG = Vector((-0.5, -0.55, -0.25))  # her left hand under the paper's left edge (character axes, frame 0)
_HOLD_BACK = Vector((0.3, -0.4, -0.85))


def _mirrored(v, xa, ya, na):
    """v (a direction of the left hand at StarPaper frame 0) mirrored across the paper's middle, in the paper's
    current frame: the right hand's matching direction at the paper's right edge."""
    y0 = PAPER_NORMAL.cross(PAPER_X)
    return (xa * -v.dot(PAPER_X) + ya * v.dot(y0) + na * v.dot(PAPER_NORMAL)).normalized()


def _right_edge(p, slide=0.0):
    """Right hand: under the paper's right edge (wherever her left hand has taken the paper), `slide` metres in."""
    c, xa, ya, na = _paper_frame(p, paper_local())
    target = c - xa * (PAPER_HALF[0] + 0.005 - slide) - na * 0.012
    jhand(p, "R", target, along=_mirrored(_HOLD_ALONG, xa, ya, na), back=_mirrored(_HOLD_BACK, xa, ya, na))
    p["thumbR"] = -20
    return p


def june_star_paper(u):
    """StarPaper, a SEATED LOOP of PAPER_FRAMES: the star paper on her knees, held by both hands at its sides; her head
    tilts one way and the other as she looks it over, her right thumb smoothing its edge (frames 6-56); she lifts it
    toward her face and looks at it, head tilted (66-94), lays it back on her knees (94-108). Frame 0 is the rest of
    StarPaperLookUp."""
    f = (u % 1.0) * PAPER_FRAMES
    at_frame(None, None)  # a loop: every frame is fitted cold, so its seam closes
    a = TAU * (u % 1.0)
    p = _sit_base(a)
    lift = ramp(f, 62, 74) * (1 - ramp(f, 94, 108))
    look = ramp(f, 4, 10) * (1 - ramp(f, 56, 62))
    tilt = math.sin(TAU * (f - 4) / 26.0) * look
    p.update(head_pitch=p["head_pitch"] - 16 * lift, head_roll=p["head_roll"] + 11 * lift + 6 * tilt,
             head_yaw=p["head_yaw"] + 3 * tilt, chest_pitch=p["chest_pitch"] - 4 * lift,
             hat_side=p["hat_side"] + 4 * lift + 3 * tilt, braid2_y=p["braid2_y"] + 3 * lift)
    _paper_hold(p)
    if lift > 0:
        q = dict(p)
        up = PAPER_CENTRE + PAPER_X * (PAPER_HALF[0] + 0.005) + Vector((0.0, 0.07, 0.12))
        jhand(q, "L", up, along=Vector((-0.45, -0.3, 0.2)), back=Vector((0.3, -0.75, -0.55)))
        mix(p, q, arm_keys("L"), lift)
    _right_edge(p, slide=0.012 * (1 - math.cos(TAU * (f - 6) / 12.5)) * look)
    p["fingersR"] = 38 + 10 * math.sin(TAU * (f - 6) / 12.5) * look
    return p


def june_star_paper_look_up(u):
    """StarPaperLookUp (LOOKUP_FRAMES), seated: from StarPaper frame 0 she stops, looks up from the paper at whoever
    came (frames 10-58), shy: shoulders up, a tilt; the paper sinks a little toward her lap; then back down to it."""
    if u <= 0.0 or u >= 1.0:
        return june_star_paper(0.0)
    f = u * LOOKUP_FRAMES
    p = june_star_paper(0.0)
    look = ramp(f, 6, 18) * (1 - ramp(f, 56, 70))
    blink = bell(f, 18, 2.5)
    p.update(head_pitch=p["head_pitch"] - 30 * look + 3 * blink, head_roll=p["head_roll"] + 10 * look,
             head_yaw=p["head_yaw"] + 4 * look, neck_pitch=p["neck_pitch"] - 4 * look,
             chest_pitch=p["chest_pitch"] - 4 * look, spine_pitch=p["spine_pitch"] - 2 * look,
             shoulderL=p["shoulderL"] + 7 * look, shoulderR=p["shoulderR"] + 7 * look,
             hat_side=p["hat_side"] + 5 * look - 3 * bell(f, 22, 4), hat_back=3 * bell(f, 16, 4),
             braid2_y=p["braid2_y"] + 4 * look)
    _paper_hold(p)
    q = dict(p)
    low = PAPER_CENTRE + PAPER_X * (PAPER_HALF[0] + 0.005) + Vector((0.0, 0.02, -0.008))
    jhand(q, "L", low, along=_HOLD_ALONG, back=_HOLD_BACK)
    mix(p, q, arm_keys("L"), look)
    _right_edge(p)
    return p


# HangLantern: the bat lantern (PaperLanternBat, ring at its origin) hangs plumb from her right knuckles from
# HANG_SHOW until HANG_RELEASE, when its ring is on the hook at HANG_POINT; then it stays there.
HANG_FRAMES = 108
HANG_SHOW, HANG_RELEASE = 14, 54
HANG_POINT = Vector((-0.30, -0.25, 1.43))  # up and to her right: the lantern never hides her face
HANG_RING_DROP = 0.03  # the ring hangs this far below her right knuckles (Fingers_R) while she holds it


def june_hang_lantern(u):
    """HangLantern (HANG_FRAMES): her hands come out of the cape with the lantern (shown from HANG_SHOW), she looks at
    it, up on her toes and the ring onto the hook at HANG_POINT (let go at HANG_RELEASE), hands clasped under her chin,
    a happy bounce on her heels, back to Idle frame 0."""
    if u <= 0.0 or u >= 1.0:
        return jk.june_idle(0.0)
    f = u * HANG_FRAMES
    at_frame("HangLantern", f)
    rest = june_rest()
    hold = dict(rest)
    hold.update(spine_pitch=3, chest_pitch=3, neck_pitch=2, head_pitch=14, head_roll=6, head_yaw=0,
                hat_side=3, braid2_y=2, footL=0, footR=0, toeL=0, toeR=0)
    reach = dict(rest)
    reach.update(hy=rest["hy"] - 0.01, spine_pitch=-2, chest_pitch=-5, neck_pitch=-4, head_pitch=-16, head_roll=-3,
                 head_yaw=3, shoulderR=10, footL=16, footR=16, toeL=14, toeR=14, hat_back=6, braid2_x=3)
    glad = dict(rest)
    glad.update(spine_pitch=-1, chest_pitch=-3, head_pitch=-10, head_roll=9, head_yaw=2, shoulderL=8, shoulderR=8,
                hat_side=-4, braid2_y=-3)
    hop = dict(glad)
    hop.update(footL=14, footR=14, toeL=12, toeR=12, head_roll=-6, hat_back=7, braid2_x=6, braid1_x=3)
    F = HANG_FRAMES
    p = keyed_still([(0.0, rest), (12 / F, hold), (28 / F, hold), (44 / F, reach), (HANG_RELEASE / F, reach),
                     (64 / F, glad), (72 / F, hop), (78 / F, glad), (84 / F, hop), (90 / F, glad), (1.0, rest)], u)
    # up on her toes: the balls of the feet stay on the floor
    for S in "LR":
        ankle = jpoint(rest, "Foot_" + S)
        toe = jpoint(rest, "Toe_" + S)
        ball = Vector((toe.x, toe.y, 0.0))
        p[f"toe{S}"] = 0.9 * p[f"foot{S}"]  # the toes stay flat on the floor
        ankle = ball + jk.rx(p[f"foot{S}"]) @ (ankle - ball)
        jleg(p, S, ankle)
    k_out = ramp(f, 1, 13) * (1 - ramp(f, 92, 106))
    for S in "LR":
        _door(p, S, k_out, 44)
    p["cape_arm"] = 1.0 - 0.7 * k_out  # her arms go up to the hook: the side panels must not lift into wings
    A = jk.fk(p, jk.RIG)[2]
    chest = jpoint(p, "Chest")
    held = chest + Vector((-0.03, -0.24, 0.02))  # the ring in her right hand, in front of her chest
    under = held + Vector((0.07, -0.02, -0.2))  # her left hand under the lantern's body
    chin = jpoint(p, "Head") + A["Head"] @ Vector((0.0, -0.2, -0.1))  # forward of her braid
    ring = Vector((0.0, 0.0, HANG_RING_DROP))  # her knuckles are this far above the ring she holds
    hook_up = HANG_POINT + ring + Vector((0.0, 0.0, 0.035))
    out = Vector((0.0, -0.11, 0.07))  # the hands come forward out of the cape first, clear of her thighs
    right = [(0, jpoint(rest, "Fingers_R")), (5, jpoint(rest, "Fingers_R") + out), (13, held), (28, held), (42, hook_up), (48, hook_up),
             (HANG_RELEASE, HANG_POINT + ring), (58, HANG_POINT + ring + Vector((0.0, 0.03, -0.02))), (66, chin + Vector((-0.03, 0, 0))),
             (88, chin + Vector((-0.03, 0, 0))), (98, jpoint(rest, "Fingers_R") + out), (104, jpoint(rest, "Fingers_R"))]
    left = [(0, jpoint(rest, "Fingers_L")), (5, jpoint(rest, "Fingers_L") + out), (13, under), (28, under), (38, under + Vector((-0.02, -0.04, 0.1))),
            (48, chest + Vector((0.0, -0.25, -0.08))), (66, chin + Vector((0.03, 0, 0))), (88, chin + Vector((0.03, 0, 0))),
            (98, jpoint(rest, "Fingers_L") + out), (104, jpoint(rest, "Fingers_L"))]
    kh = ramp(f, 1, 13) * (1 - ramp(f, 90, 104))
    jhand(p, "R", _path(f, right), along=blend_dir([(56, Vector((0.1, -0.35, 0.93))), (64, Vector((0.6, -0.4, 0.7)))], f),
          back=blend_dir([(56, Vector((-0.9, -0.3, 0.1))), (64, Vector((-0.6, -0.7, 0.1)))], f), k=kh)
    jhand(p, "L", _path(f, left), along=blend_dir([(42, Vector((-0.4, -0.85, 0.3))), (50, Vector((-0.6, -0.4, 0.7)))], f),
          back=blend_dir([(42, Vector((0.0, 0.3, -0.95))), (50, Vector((0.6, -0.7, 0.1)))], f), k=kh)
    clasp = ramp(f, 60, 66) * (1 - ramp(f, 88, 96))
    fr = 30 * ramp(f, 8, 13) * (1 - ramp(f, HANG_RELEASE, 58)) + 40 * clasp
    fl = 20 * (1 - clasp) + 45 * clasp
    p["fingersR"] = rest["fingersR"] + (fr - rest["fingersR"]) * kh  # from and back to her rest hands
    p["fingersL"] = rest["fingersL"] + (fl - rest["fingersL"]) * kh
    return p


# --- Aunt Kit ------------------------------------------------------------------------------------------------
# She pins the badge from behind Pip: Kit stands KIT_BEHIND_PIP behind Pip's root and KIT_RIGHT_OF_PIP to Pip's right,
# facing the way Pip faces. The badge sits on Pip's cape at BADGE_HEIGHT, BADGE_BEHIND behind Pip's root (Case01Art).
PIN_FRAMES = 150
PIN_AT = 76  # the press: the badge meets the cape
PIN_PATS = (84, 92)
KIT_BEHIND_PIP = 0.62
KIT_RIGHT_OF_PIP = 0.12
BADGE_HEIGHT, BADGE_BEHIND = 0.80, 0.128
BADGE = Vector((KIT_RIGHT_OF_PIP, -(KIT_BEHIND_PIP - BADGE_BEHIND), BADGE_HEIGHT))  # in Kit's frame
PIN_GRIP = 0.045  # the badge is held this far beyond her knuckles, at her fingertips
PIN_CLEAR = 0.025  # at the press her fingertips stop this far short of the cape (the badge between them)
KNEEL_HIP_DROP = 0.405


def kit_rest():
    p = jk.kit_idle(0.0)
    off = jk.fk(p, jk.RIG)[1]["Hips"]
    p.update(ground=0.0, hx=off.x, hy=off.y, hz=off.z)
    return p


def _kit_keys():
    rest = kit_rest()
    gather = dict(rest)  # a breath: chest up, chin up, the lantern lifts
    gather.update(spine_pitch=-2, chest_pitch=-4, head_pitch=-6, head_roll=4, shoulderL=4, shoulderR=6,
                  lantern_x=4, skirt_x=-1)
    one = dict(rest)  # sweeping down onto her right knee, the lantern arm out wide
    one.update(hz=rest["hz"] - 0.3, hy=rest["hy"] + 0.04, hip_pitch=6, spine_pitch=4, chest_pitch=2, head_pitch=4,
               head_roll=-5, chest_yaw=-6, shoulderR=10, lantern_x=-4, lantern_y=-8, tail_x=6, ringL_y=6, ringR_y=-6)
    kneel = dict(rest)  # both knees down, upright
    kneel.update(hz=rest["hz"] - KNEEL_HIP_DROP, hy=rest["hy"] + 0.02, hx=rest["hx"] - 0.01, hip_pitch=-2,
                 spine_pitch=3, chest_pitch=1, head_pitch=2, head_roll=3, head_yaw=4, shoulderR=10,
                 lantern_x=2, lantern_y=4, tail_x=-2, ringL_y=-3, ringR_y=3)
    show = dict(kneel)  # the badge held up high: ta-da
    show.update(spine_pitch=-2, chest_pitch=-5, head_pitch=-8, head_roll=-6, head_yaw=10, chest_yaw=8, shoulderL=10,
                ringL_y=8, ringR_y=-6, tail_x=4)
    pin = dict(kneel)  # leaning in to the cape
    pin.update(hip_pitch=6, spine_pitch=9, chest_pitch=6, head_pitch=12, head_roll=4, head_yaw=-4, chest_yaw=-6,
               hy=rest["hy"] + 0.0, shoulderL=6, ringL_y=-4, ringR_y=4)
    pat = dict(pin)
    pat.update(head_roll=-4, head_pitch=8)
    tada = dict(kneel)  # both arms open, kneeling: there!
    tada.update(spine_pitch=-3, chest_pitch=-6, head_pitch=-8, head_roll=7, head_yaw=6, shoulderL=8, shoulderR=12,
                ringL_y=10, ringR_y=-8, tail_x=6, lantern_y=-10)
    rise = dict(one)
    rise.update(hip_pitch=10, spine_pitch=8, head_pitch=0, head_roll=4, chest_yaw=4)
    F = PIN_FRAMES
    return [(0.0, rest), (10 / F, gather), (28 / F, one), (40 / F, kneel), (52 / F, show), (60 / F, show),
            (PIN_AT / F, pin), (PIN_PATS[0] / F, pat), (PIN_PATS[1] / F, pin), (100 / F, tada), (108 / F, tada),
            (122 / F, rise), (138 / F, gather), (1.0, rest)]


def _kit_legs(p, f, rest):
    """Feet and knees: the right foot steps back and the right knee goes down (frames 14-30), then the left knee
    (30-42); up again the other way round (left foot forward 104-116, both up 116-136)."""
    ank = {S: jpoint(rest, "Foot_" + S) for S in "LR"}
    hip = {S: jpoint(p, "UpperLeg_" + S) for S in "LR"}
    down_r = ramp(f, 14, 30) * (1 - ramp(f, 116, 136))
    down_l = ramp(f, 28, 42) * (1 - ramp(f, 102, 116))
    shin = (jk.RIG["LowerLeg_L"][1] - jk.RIG["Foot_L"][1]).length
    for S, k in (("R", down_r), ("L", down_l)):
        kneeling = Vector((ank[S].x, hip[S].y + 0.03 + shin * 0.97, 0.175))  # the ankle up on the tucked toes
        target = ank[S].lerp(kneeling, k)
        target.z += 0.06 * math.sin(math.pi * k)  # the foot leaves the floor on the way back
        p[f"foot{S}"] = 78 * smooth(k)  # toes tucked under, sole up the back
        p[f"toe{S}"] = 70 * smooth(k)  # the toes bend back flat on the floor (+: toward the shin, as June's rise)
        jleg(p, S, target)
        p[f"knee{S}"] = max(p[f"knee{S}"], 0.0)
    return p


def kit_pin_badge(u):
    """PinBadge (PIN_FRAMES), Pip standing in front of her facing away: a breath and a flourish, down on her right
    knee then both (frames 14-42), the badge shown high in her left hand (46-60), pinned on the back of Pip's cape
    (PIN_AT; her fingertips at BADGE), two pats (PIN_PATS), arms open (100), and up again (102-136), Idle frame 0.
    The lantern is held up and out to light the moment. Skirt scale: SCALES["PinBadge"]."""
    if u <= 0.0 or u >= 1.0:
        return jk.kit_idle(0.0)
    f = u * PIN_FRAMES
    at_frame("PinBadge", f)
    rest = kit_rest()
    p = keyed_still(_keys("pin", _kit_keys, jk.RIG), u)
    _kit_legs(p, f, rest)
    k_kneel = kneel_amount(u)
    # the skirt: tilted back over the tucked shins while she kneels
    p["skirt_x"] += -10 * k_kneel
    # the lantern: up and out to her right while she is down
    kl = ramp(f, 12, 30) * (1 - ramp(f, 112, 134))
    chest = jpoint(p, "Chest")
    lamp = jpoint(p, "UpperArm_R") + Vector((-0.4, -0.12, -0.02))
    jhand(p, "R", lamp, along=Vector((-0.7, -0.3, -0.3)), back=Vector((-0.2, 0.2, 0.95)), k=kl)
    p["lantern_y"] += 6 * math.sin(TAU * (f - 24) / 40.0) * kl * 0.5
    # the badge hand: up to show it, to the cape, pats, open, home
    sh = jpoint(p, "UpperArm_L")
    shown = sh + Vector((0.16, -0.18, 0.3))
    fingers = Vector((-0.1, -0.9, 0.42)).normalized()  # along her hand at the pin: toward the cape, a little up
    knuckles = BADGE - fingers * PIN_GRIP + Vector((0.0, PIN_CLEAR, 0.0))
    pre = knuckles + Vector((0.0, 0.06, 0.03))
    pats = sum(bell(f, t, 1.6) for t in PIN_PATS)
    path = [(0, jpoint(rest, "Fingers_L")), (6, jpoint(rest, "Fingers_L") + Vector((0.1, -0.14, 0.06))),
            (12, chest + Vector((0.14, -0.3, -0.08))), (40, chest + Vector((0.12, -0.3, -0.02))),
            (50, shown), (60, shown), (70, pre), (PIN_AT, knuckles), (80, knuckles), (98, pre + Vector((0, 0.02, 0))),
            (104, sh + Vector((0.35, -0.2, 0.05))), (110, sh + Vector((0.35, -0.2, 0.05))),
            (126, chest + Vector((0.1, -0.22, -0.2))), (140, jpoint(rest, "Fingers_L"))]
    target = _path(f, path) + Vector((0.0, 0.012, 0.0)) * pats * (1 if 80 < f < 98 else 0)
    k = ramp(f, 1, 12) * (1 - ramp(f, 126, 142))
    along = blend_dir([(58, Vector((0.1, -0.3, 0.95))), (66, fingers), (96, fingers), (104, Vector((0.6, -0.3, 0.75)))], f)
    back = blend_dir([(58, Vector((0.3, 0.9, 0.1))), (66, Vector((-0.2, 0.6, 0.75))), (96, Vector((-0.2, 0.6, 0.75))),
                      (104, Vector((0.6, 0.5, -0.3)))], f)
    elbow = (sh + Vector((0.25, 0.0, -0.15))).lerp(sh + Vector((0.15, 0.0, -0.25)), ramp(f, 58, 66))
    jhand(p, "L", target, along=along, back=back, k=k, elbow=elbow)
    grip = 15 + 15 * ramp(f, 57, 63) * (1 - ramp(f, 97, 103))
    p["fingersL"] = rest["fingersL"] + (grip - rest["fingersL"]) * k  # from and back to her rest hand
    p["thumbL"] = rest.get("thumbL", 0.0) + (-10 - rest.get("thumbL", 0.0)) * k
    return p


def kneel_amount(u):
    """How far down she is (0 standing .. 1 kneeling): her hips' drop over KNEEL_HIP_DROP, so the skirt pools exactly
    as low as she is."""
    if u <= 0.0 or u >= 1.0:
        return 0.0
    rest = kit_rest()
    p = keyed_still(_keys("pin", _kit_keys, jk.RIG), u)
    return min(1.0, max(0.0, (rest["hz"] - p["hz"]) / KNEEL_HIP_DROP))


def kit_skirt_scale(u):
    """The Skirt bone's scale (across, along the bone, across): squashed and widened so the long skirt pools round
    her knees while she kneels instead of passing through them and the floor."""
    k = kneel_amount(u)
    return {"Skirt": (1.0 + 0.42 * k, 1.0 - 0.47 * k, 1.0 + 0.42 * k)}


# --- the clip lists ------------------------------------------------------------------------------------------
# name, pose function, frames at 30 fps, loops, intended ground speed (m/s), note

PIP_CLIPS = [
    ("Measure", pip_measure, MEASURE_FRAMES, False, 0.0,
     f"her left boot set down beside a print (planted frames {MEASURE_DOWN}-{MEASURE_UP}), a lean and two looks; "
     "starts and ends on Idle frame 0"),
    ("FoldLantern", pip_fold, FOLD_FRAMES, False, 0.0,
     f"at the lantern table (front edge {FOLD_EDGE} m ahead): pail on the table frames {FOLD_PAIL_DOWN}-{FOLD_PAIL_UP}, "
     f"the fold, the lantern up frames {FOLD_SHOW}-{FOLD_SET_DOWN}; starts and ends on Idle frame 0"),
]
JUNE_CLIPS = [
    ("ShyHello", june_shy_hello, HELLO_FRAMES, False, 0.0, "standing: shy hello, no prop; starts and ends on Idle frame 0"),
    ("StarPaper", june_star_paper, PAPER_FRAMES, True, 0.0,
     "SEATED loop (seat 0.30 m): the star paper in both hands on her knees, looked over and lifted to her face"),
    ("StarPaperLookUp", june_star_paper_look_up, LOOKUP_FRAMES, False, 0.0,
     "seated: looks up from the star paper; starts and ends on StarPaper frame 0"),
    ("HangLantern", june_hang_lantern, HANG_FRAMES, False, 0.0,
     f"standing: hangs the bat lantern (ring on the hook at frame {HANG_RELEASE}); starts and ends on Idle frame 0"),
]
KIT_CLIPS = [
    ("PinBadge", kit_pin_badge, PIN_FRAMES, False, 0.0,
     f"kneels behind Pip and pins the badge on her cape at frame {PIN_AT}; starts and ends on Idle frame 0"),
]
SCALES = {"PinBadge": kit_skirt_scale}


def clips_of(name):
    return {"Pip": PIP_CLIPS, "June": JUNE_CLIPS, "Kit": KIT_CLIPS}[name]
