"""Review sheets of the neighbours' shadows behind the frosted hall windows (docs/living-street-door-shadow.md), from
the files the game loads: the exported lane house FBX with its committed atlas in lane_review's night light, and the
committed `DoorShadows_Mask.png` drawn on the window the way `LivingStreetSet` draws it (Core `DoorShadows.Figure`,
ported below; the SkyPaper look: unlit, the warm frosted pane over the room card, the tinted atlas alpha over it).

    blender -b -t 2 --python tools/blender/env/door_shadows_review.py -- <out_dir> [houses=Fogg,Pearl,Abbotts]
                                                                         [samples=24] [atlas=PATH] [scale=1.0]

Writes one sheet per house, `door_shadow_<House>.png`:
  row 1  the gameplay camera of capture 111 (5.6 m out, 2.4 m to the left, 2 m up) mid-crossing, and its greyscale
  row 2  close on the window at eight moments of the crossing (progress 0.06 .. 0.94)
  row 3  close, the lit window before the shadow comes (frost only), the middle of the crossing without the frost,
         and the same with it; reduced motion (the still frame)
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
for sub in ("style", "pip", "chars", "export", "crowd", "env"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import door_shadows as ds  # noqa: E402
import env_export as ex  # noqa: E402
import lane_houses as lh  # noqa: E402
import lane_review as lr  # noqa: E402
from env_lib import H, lin  # noqa: E402
from pip_review import label  # noqa: E402

# --- Core mirrors (DoorStoops.HallWindow, LivingStreetLayout, DoorShadows, LivingStreetSet) -------------------------
SILL = 0.4
WINDOW = {  # centre, bottom, top, width, wall
    "Fogg": (-2.15, SILL + 0.7, SILL + 0.7 + 1.35, 0.85, -2.75),
    "Pearl": (2.55, SILL + 0.65, SILL + 0.65 + 1.3, 1.0, -1.9),
    "Abbotts": (-2.98, SILL + 0.75, SILL + 0.75 + 1.1, 0.56, -3.0),
}
DOOR = {"Fogg": (0.5, -3.0), "Pearl": (0.0, -1.9), "Abbotts": (-1.85, -3.0)}  # DoorLocalX, WallLocalZ
WHO = {"Fogg": ["Neighbour_Fogg"], "Pearl": ["Neighbour_Pearl"], "Abbotts": ["Neighbour_AbbottA", "Neighbour_AbbottB"]}
SILHOUETTE_SECONDS = 1.9
WALK_CYCLE = 41 / 30
REACH, FOLLOW_LAG, STILL = 0.3, 0.38, 0
SHADOW_DEPTH, FROST_DEPTH = -0.027, -0.0245
FROST_OPACITY = 0.6
INK = (H(0x3A2850), 0.95)      # LivingStreetSet.ShadowTint (sRGB, alpha)
FROST = H(0xF4DDB0)            # LivingStreetSet.FrostTint
GAME_W, GAME_H = 1278, 590


def figure(house, progress, index, count, reduced=False):
    """DoorShadows.Figure: (left, right, bottom, top, u_left, u_right, v_bottom, v_top) in house x / height, or None."""
    ids = WHO[house]
    if progress < 0 or index >= len(ids) or index >= count:
        return None
    row = ds.ROWS.index(ids[index])
    q = progress * (1 + (count - 1) * FOLLOW_LAG) - index * FOLLOW_LAG
    if q <= 0 or q >= 1:
        return None
    centre, wb, wt, width, _ = WINDOW[house]
    toward = 1.0 if DOOR[house][0] > centre else -1.0
    span = width + 2 * REACH
    root = centre - toward * (width / 2 + REACH) + toward * span * q
    mid = root + toward * ds.TILE_AHEAD
    tl = mid - ds.TILE_M_W / 2
    tb = SILL + ds.TILE_FLOOR
    tt = tb + ds.TILE_M_H
    left, right = max(tl, centre - width / 2), min(tl + ds.TILE_M_W, centre + width / 2)
    bottom, top = max(tb, wb), min(tt, wt)
    if right <= left or top <= bottom:
        return None
    a, b = (left - tl) / ds.TILE_M_W, (right - tl) / ds.TILE_M_W
    if toward < 0:
        a, b = 1 - a, 1 - b
    if reduced:
        frame = STILL
    else:
        t = min(max(progress, 0.0), 1.0) * SILHOUETTE_SECONDS
        frame = (int(math.floor(t / WALK_CYCLE * ds.FRAMES)) + index * (ds.FRAMES // 2)) % ds.FRAMES
    rows = len(ds.ROWS)
    u0, du = frame / ds.FRAMES, 1 / ds.FRAMES
    v0, dv = 1 - (row + 1) / rows, 1 / rows
    return (left, right, bottom, top, u0 + du * a, u0 + du * b,
            v0 + dv * (bottom - tb) / ds.TILE_M_H, v0 + dv * (top - tb) / ds.TILE_M_H)


# --- overlay meshes ---------------------------------------------------------------------------------------------------
def unlit_blend(name, rgb, alpha, image=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.blend_method = "BLEND"
    mat.shadow_method = "NONE"
    mat.use_backface_culling = False
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    mix = nodes.new("ShaderNodeMixShader")
    tr = nodes.new("ShaderNodeBsdfTransparent")
    em = nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = lin(rgb)
    mul = nodes.new("ShaderNodeMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = alpha
    if image is not None:
        tex = nodes.new("ShaderNodeTexImage")
        tex.image = image
        tex.interpolation = "Linear"
        tex.extension = "CLIP"
        links.new(tex.outputs["Alpha"], mul.inputs[0])
    else:
        mul.inputs[0].default_value = 1.0
    links.new(mul.outputs[0], mix.inputs[0])
    links.new(tr.outputs[0], mix.inputs[1])
    links.new(em.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], out.inputs[0])
    return mat


def quad(name, house, left, right, bottom, top, depth, mat, uv=(0, 1, 0, 1), order=0.0):
    """`order`: Eevee sorts blended objects by their origin's distance (Unity by render queue): the origins stand at the
    window's centre, `order` metres toward the street, so the frost (-0.2) always draws before the shadow (+0.2)."""
    c, wb, wt, _, wall = WINDOW[house]
    pts = [lr.to_world(house, (x, wall + depth, y)) for x, y in ((left, bottom), (right, bottom), (right, top), (left, top))]
    origin = lr.to_world(house, (c, wall - order, (wb + wt) / 2))
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p - origin) for p in pts], [], [(0, 1, 2, 3)])
    uvl = me.uv_layers.new()
    ul, ur, vb, vt = uv
    for i, (u, v) in enumerate(((ul, vb), (ur, vb), (ur, vt), (ul, vt))):
        uvl.data[i].uv = (u, v)
    me.materials.append(mat)
    o = bpy.data.objects.new(name, me)
    o.location = origin
    bpy.context.scene.collection.objects.link(o)
    return o


class Overlay:
    def __init__(self, house, atlas):
        self.house, self.objs = house, []
        self.shadow = unlit_blend("Shadow", INK[0], INK[1], atlas)
        self.frost_mat = {}

    def clear(self):
        for o in self.objs:
            bpy.data.objects.remove(o, do_unlink=True)
        self.objs = []

    def show(self, progress, frost=1.0, reduced=False):
        self.clear()
        count = len(WHO[self.house])
        for i in range(count):
            f = figure(self.house, progress, i, count, reduced)
            if f:
                self.objs.append(quad(f"Fig{i}", self.house, *f[:4], SHADOW_DEPTH, self.shadow, f[4:], 0.2))
        if frost > 0:
            a = round(FROST_OPACITY * frost, 3)
            if a not in self.frost_mat:
                self.frost_mat[a] = unlit_blend(f"Frost{a}", FROST, a)
            c, wb, wt, w, _ = WINDOW[self.house]
            self.objs.append(quad("Frost", self.house, c - w / 2, c + w / 2, wb, wt, FROST_DEPTH, self.frost_mat[a], order=-0.2))


def grab(path, w, h):
    img = bpy.data.images.load(path)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    os.remove(path)
    return px


def shot(cam, eye, target, w, h, path, text="", size=0.04, lens=None):
    lab = None
    if text:
        cam.location = Vector(eye)
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = w, h
        if lens:
            cam.data.sensor_fit, cam.data.lens = "AUTO", lens
        else:
            cam.data.sensor_fit, cam.data.angle_y = "VERTICAL", math.radians(lr.FOV)
        lab = label(cam, text, size)
    lr.render(cam, eye, target, w, h, path, lens)
    if lab:
        bpy.data.objects.remove(lab, do_unlink=True)
    return grab(path, w, h)


def row(tiles, width):
    r = np.concatenate(tiles, axis=1)
    if r.shape[1] < width:
        r = np.pad(r, ((0, 0), (0, width - r.shape[1]), (0, 0)), constant_values=0.07)
        r[:, :, 3] = 1
    return r[:, :width]


def main():
    out, opts = lr.args()
    os.makedirs(out, exist_ok=True)
    houses = opts.get("houses", "Fogg,Pearl,Abbotts").split(",")
    atlas_path = opts.get("atlas", ds.OUT)
    k = float(opts.get("scale", 1.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    cam = lr.setup(int(opts.get("samples", 24)))
    lr.ground()
    lib = lr.Lib(opts.get("models", ex.OUT_DIR))
    atlas = bpy.data.images.load(atlas_path)
    atlas.colorspace_settings.name = "Non-Color"
    atlas.alpha_mode = "STRAIGHT"
    for h in lr.lh.HOUSES:
        lib.load(lh.MODEL[h], lr.house_frame(h), lh.MODEL[h])
    tmp = os.path.join(out, "_t.png")
    gw, gh = int(GAME_W * k), int(GAME_H * k)
    for house in houses:
        dx, dz = DOOR[house]
        c, wb, wt, w, wall = WINDOW[house]
        # the hall light in front of the door (LivingStreetSet.BuildHallSigns), candy-corn yellow
        hall = bpy.data.lights.new("Hall", "POINT")
        hall.energy, hall.color, hall.shadow_soft_size = 30.0, lin(H(0xF6D365))[:3], 0.3
        ho = bpy.data.objects.new("Hall", hall)
        ho.location = lr.to_world(house, ((dx + c) / 2, SILL + 1.9, dz - 0.7))
        bpy.context.scene.collection.objects.link(ho)
        ov = Overlay(house, atlas)
        mid = ((c + dx) / 2, 1.6)
        game_eye = lr.to_world(house, (dx + 2.4 * (1 if c > dx else -1), dz - 5.6, 2.0))  # on the window's side, as the capture
        game_at = lr.to_world(house, (mid[0], wall, mid[1]))
        win = lr.to_world(house, (c, wall, (wb + wt) / 2))
        toward = 1.0 if dx > c else -1.0
        close_eye = lr.to_world(house, (c + 0.35 * toward, wall - 2.3, (wb + wt) / 2 + 0.1))
        rows = []
        ov.show(0.55)
        game = shot(cam, game_eye, game_at, gw, gh, tmp, f"{house}: gameplay camera (frame 111's), crossing 0.55", 0.035)
        g = game.copy()
        y = 0.299 * g[:, :, 0] + 0.587 * g[:, :, 1] + 0.114 * g[:, :, 2]
        g[:, :, 0] = g[:, :, 1] = g[:, :, 2] = y
        sheet_w = gw * 2
        rows.append(row([game, g], sheet_w))
        tiles = []
        tw = sheet_w // 8
        th = int(tw * 1.5)
        for i, p in enumerate([0.06 + j * 0.125 for j in range(8)]):
            ov.show(p)
            tiles.append(shot(cam, close_eye, win, tw, th, tmp, f"{p:.2f}", 0.1, lens=60))
        rows.append(row(tiles, sheet_w))
        tiles = []
        tw4 = sheet_w // 4
        th4 = int(tw4 * 1.1)
        for p, frost, reduced, note in ((-1, 1.0, False, "lit, frosted, nobody yet"), (0.5, 0.0, False, "0.50 without the frost"),
                                         (0.5, 1.0, False, "0.50 frosted"), (0.5, 1.0, True, "reduced motion: still pose")):
            ov.show(p, frost, reduced)
            tiles.append(shot(cam, close_eye, win, tw4, th4, tmp, note, 0.05, lens=50))
        rows.append(row(tiles, sheet_w))
        ov.clear()
        bpy.data.objects.remove(ho, do_unlink=True)
        sheet = np.concatenate(rows[::-1], axis=0)
        img = bpy.data.images.new("Sheet", sheet.shape[1], sheet.shape[0], alpha=True)
        img.pixels.foreach_set(sheet.ravel())
        img.filepath_raw = os.path.join(out, f"door_shadow_{house}.png")
        img.file_format = "PNG"
        img.save()
        print("[door_shadows_review] sheet ->", img.filepath_raw, flush=True)


if __name__ == "__main__":
    main()
