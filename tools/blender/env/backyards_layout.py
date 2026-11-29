"""A review-only mirror of `BackyardsLayout` (Core): where the game puts the alley's and the backyards' models, their
fence panels, the lawn and the route, so `backyards_review.py` renders the yards as the game lays them out. The C# file
is the truth; keep the numbers here in step with it (the review sheet would show any drift)."""
import math

ALLEY_X = -31.2
WEST_X, EAST_X = -34.0, 39.5
LANE_N, HEART_N, CORNER = -15.0, -19.0, 23.0
BACKS = [(WEST_X, -30.0, -24.5), (-30.0, -22.5, -28.0), (-22.5, -12.0, -33.5), (-12.0, 12.0, -37.0), (12.0, 22.5, -33.5),
         (22.5, 30.0, -28.0), (30.0, 34.0, -24.5), (34.0, EAST_X, -18.0)]
GATE_MIN, GATE_MAX = 36.6, 39.4
GATE_X = (GATE_MIN + GATE_MAX) / 2
INSET, CAP_W, PANEL, GATE_W = 0.15, 0.3, 2.0, 1.5
FENCE_TOP, BACK_TOP = 1.2, 2.0
ALLEY_FENCE_W, ALLEY_FENCE_E, ALLEY_FENCE_N, ALLEY_MOUTH = -32.6, -29.8, -13.9, -17.9
SHED_ROOF_X0, SHED_ROOF_X1 = -11.15, -8.15
PIP_HALF = 5.2
PIP_BACK = -25.3
GATES = [("Divider_West", -26.2), ("Divider_PipWest", -33.0), ("Divider_PipEast", -34.2), ("Divider_East", -25.8)]

SHED = (-9.65, -20.65)
PATCH = (-16.25, -26.5)
BINS = (8.875, -27.7)
FORT = (-3.1, -29.6)
TREE = (3.4, -33.2)
STOOP = (-2.4, PIP_BACK)
CRATE = (-29.15, -18.5, 15.0)
WASHING = [("WashingLineA", -26.2, -19.95, 0.0), ("WashingLineB", -7.4, -26.7, 90.0), ("WashingLinePip", 1.3, -27.9, 0.0),
           ("WashingLineA", 11.5, -24.8, 90.0)]
BUTTS = [(-7.75, -22.55), (-33.25, -16.2)]
LANTERNS = [(-29.9, -21.2), (-25.6, -27.0), (-20.4, -27.2), (-17.2, -32.5), (-10.6, -33.3), (-3.6, -36.0), (2.0, -36.3), (8.6, -33.7),
            (14.6, -30.9), (20.0, -28.4), (25.4, -21.9), (30.0, -21.9), (34.6, -17.3)]
REUSED = [("JackOLantern", 36.6, -17.45, 150), ("Pumpkin", 38.8, -17.45, 10), ("JackOLantern", -23.3, -24.9, 120), ("Pumpkin", -6.7, -23.3, 40),
          ("Pumpkin", -12.7, -21.0, -30), ("JackOLantern", 6.9, -36.0, 210), ("Pumpkin", 17.6, -32.4, 70), ("JackOLantern", 26.6, -26.6, 180),
          ("Pumpkin", 27.4, -26.9, -20), ("Crate", 31.6, -23.4, -10), ("LeafScatterA", 1.8, -32.3, 40), ("LeafScatterB", 4.2, -34.6, -30),
          ("LeafScatterC", -18.5, -21.0, 90), ("LeafScatterA", 18.0, -22.4, 200), ("LeafScatterB", -27.0, -16.6, 10),
          ("LeafScatterC", 29.0, -17.0, -60), ("Pumpkin", 14.0, -32.8, 30), ("JackOLantern", 24.6, -27.2, 170),
          ("JackOLantern", -15.5, -32.75, 160), ("Pumpkin", -11.0, -36.3, 0), ("Pumpkin", 4.4, -36.2, 50), ("LeafScatterB", -31.0, -23.0, 70)]
PATH = [(ALLEY_X, -1.6), (ALLEY_X, -6.0), (ALLEY_X, -13.5), (ALLEY_X, -18.6), (-30.6, -22.0), (-27.2, -25.4), (-24.0, -26.2), (-22.35, -26.2),
        (-21.4, -26.2), (-20.4, -30.9), (-14.0, -31.6), (-8.4, -32.4), (-6.2, -33.0), (-PIP_HALF, -33.0), (-4.2, -33.0), (-2.0, -35.0),
        (3.0, -35.4), (4.2, -34.2), (PIP_HALF, -34.2), (6.2, -34.2), (9.0, -32.4), (15.5, -29.6), (20.6, -27.0), (21.4, -25.8),
        (22.35, -25.8), (23.3, -25.8), (26.0, -23.0), (30.6, -20.6), (32.6, -16.4), (GATE_X, -16.4), (GATE_X, -13.5), (GATE_X, -10.5)]


def back_at(x):
    for x0, x1, z in BACKS:
        if x0 <= x < x1:
            return z
    return BACKS[-1][2] if abs(x - EAST_X) < 1e-4 else float("inf")


def fences():
    n, h = LANE_N - INSET, HEART_N - INSET
    f = [("Alley_West", "YardFence", ALLEY_FENCE_W, ALLEY_FENCE_N, ALLEY_FENCE_W, ALLEY_MOUTH),
         ("Alley_East", "YardFence", ALLEY_FENCE_E, ALLEY_FENCE_N, ALLEY_FENCE_E, ALLEY_MOUTH),
         ("North_CedarGarden", "YardFence", ALLEY_FENCE_W - INSET, n, WEST_X + INSET, n),
         ("North_SaltboxGarden", "YardFence", ALLEY_FENCE_E + INSET, n, -CORNER - INSET, n),
         ("Corner_West", "YardFence", -CORNER - INSET, n, -CORNER - INSET, h),
         ("North_PatchWest", "YardFence", -CORNER - INSET, h, SHED_ROOF_X0 - 0.6, h),
         ("North_PatchEast", "YardFence", SHED_ROOF_X1 + 0.15, h, -PIP_HALF - 0.1, h),
         ("North_EastYard", "YardFence", PIP_HALF + 0.1, h, CORNER + INSET, h),
         ("Corner_East", "YardFence", CORNER + INSET, h, CORNER + INSET, n),
         ("North_Abbotts", "YardFence", CORNER + INSET, n, GATE_MIN - 0.1, n),
         ("Divider_West", "YardFence", -22.5 + INSET, h - INSET, -22.5 + INSET, -28 + INSET),
         ("Divider_PipWest", "YardFence", -PIP_HALF, PIP_BACK, -PIP_HALF, -37 + 2 * INSET),
         ("Divider_PipEast", "YardFence", PIP_HALF, PIP_BACK, PIP_HALF, -37 + 2 * INSET),
         ("Divider_East", "YardFence", 22.5 - INSET, h - INSET, 22.5 - INSET, -28 + INSET)]

    def step_x(i):
        x = BACKS[i][0]
        return x + INSET if BACKS[i - 1][2] > BACKS[i][2] else x - INSET
    pts = [(WEST_X + INSET, LANE_N - INSET)]
    for i, (x0, x1, z) in enumerate(BACKS):
        xa = WEST_X + INSET if i == 0 else step_x(i)
        xb = EAST_X - INSET if i == len(BACKS) - 1 else step_x(i + 1)
        pts += [(xa, z + INSET), (xb, z + INSET)]
    pts.append((EAST_X - INSET, LANE_N))
    for i in range(1, len(pts)):
        a, b = pts[i - 1], pts[i]
        if abs(a[0] - b[0]) + abs(a[1] - b[1]) > 1e-3:
            f.append(("Back%d" % i, "BackFence", a[0], a[1], b[0], b[1]))
    return f


def runs():
    out = []
    for name, model, ax, az, bx, bz in fences():
        along_x = abs(bz - az) < 1e-4
        lo, hi = (min(ax, bx), max(ax, bx)) if along_x else (min(az, bz), max(az, bz))
        down = (bx < ax) if along_x else (bz < az)
        cuts = sorted((at - GATE_W / 2, at + GATE_W / 2) for fence, at in GATES if fence == name)
        start, pieces = lo, []
        for c0, c1 in cuts:
            pieces.append((start, c0))
            start = c1
        pieces.append((start, hi))
        for k, (p0, p1) in enumerate(pieces):
            a, b = (p1, p0) if down else (p0, p1)
            out.append((name if k == 0 else "%s_%d" % (name, k), model, a, az, b, bz) if along_x else
                       (name if k == 0 else "%s_%d" % (name, k), model, ax, a, bx, b))
    return out


def panels():
    """(model, x, z, yaw, length) as `BackyardsLayout.Panels`; length 0 is an end post."""
    rs = runs()
    out = []
    for name, model, ax, az, bx, bz in rs:
        along_x = abs(bz - az) < 1e-4
        length = abs(bx - ax) + abs(bz - az)
        dx = math.copysign(1, bx - ax) if along_x else 0.0
        dz = 0.0 if along_x else math.copysign(1, bz - az)
        yaw = math.degrees(math.atan2(-(bz - az), bx - ax))
        done = 0.0
        while done < length - 0.05:
            piece = min(PANEL, length - done)
            out.append((model, ax + dx * done, az + dz * done, yaw, piece))
            done += piece
        if not any(abs(g[2] - bx) < 0.05 and abs(g[3] - bz) < 0.05 for g in rs):
            out.append(("BackFencePost" if model == "BackFence" else "YardFencePost", bx, bz, yaw, 0.0))
    return out


def gates():
    by = {f[0]: f for f in fences()}
    out = []
    for fence, at in GATES:
        _, _, ax, az, bx, bz = by[fence]
        along_x = abs(bz - az) < 1e-4
        out.append(("YardGate", at if along_x else ax, az if along_x else at, 0.0 if along_x else 90.0))
    return out


def placements():
    """(model, x, z, yaw) of every backyard model (fences apart)."""
    p = [("SideAlley", ALLEY_X, 0.0, 0.0), ("GardenArch", ALLEY_X, -13.5, 0.0), ("GardenArch", GATE_X, -13.5, 0.0), ("GardenShed", *SHED, 0.0),
         ("PumpkinPatch", *PATCH, 0.0), ("CompostBins", *BINS, 0.0), ("BoxFort", *FORT, 0.0), ("SwingTree", *TREE, 0.0),
         ("PipBackStoop", *STOOP, 0.0)]
    p += [(m, x, z, yaw) for m, x, z, yaw in WASHING]
    p += [("WaterButt", x, z, 0.0) for x, z in BUTTS]
    p += [("GardenLantern", x, z, 0.0) for x, z in LANTERNS]
    p += gates()
    return p


def stones(spacing=1.25):
    out, carry, k = [], spacing / 2, 0
    for i in range(3, len(PATH) - 2):
        (ax, az), (bx, bz) = PATH[i], PATH[i + 1]
        length = math.hypot(bx - ax, bz - az)
        t = carry
        while t < length:
            f = t / length
            out.append(("GardenStones", ax + (bx - ax) * f, az + (bz - az) * f, (k * 137.0) % 360.0))
            k += 1
            carry = t + spacing - length
            t += spacing
    return out


def lawn():
    out = []
    z1 = -18.0
    while z1 > -42.0:
        x0 = -50.0
        while x0 < EAST_X + 3:
            x1 = x0 + 4
            if x1 >= WEST_X - 3:
                x, near = max(x0, WEST_X), False
                while x <= min(x1, EAST_X) and not near:
                    near = z1 > back_at(min(x, EAST_X - 1e-3)) - 3
                    x += 0.5
                if near:
                    out.append((x0 + 2, z1 - 2))
            x0 += 4
        z1 -= 4
    return out


if __name__ == "__main__":
    ps = panels()
    print(len(ps), "panels/posts:", {m: sum(1 for p in ps if p[0] == m) for m in {p[0] for p in ps}})
    print(len(stones()), "stones,", len(lawn()), "lawn tiles")
