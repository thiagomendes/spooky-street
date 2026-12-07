"""The neighbours' shadows behind the lit hall windows (docs/living-street-door-shadow.md): a soft walk-cycle
silhouette atlas baked from the EXPORTED crowd FBX files (the neighbours' own meshes, props and Walk clip), so each
shadow is the real neighbour of that house by outline (Mr. Fogg's bobble beanie and beard, Nana Pearl's bun and basket,
the Saltbox neighbour's puffs...).

    blender -b -t 2 --python tools/blender/env/door_shadows.py -- [out=PATH] [crowd=DIR] [scale=2]

Each neighbour of `ROWS` is posed on the Walk clip at `FRAMES` evenly spaced frames, seen from the side walking toward
+x (the game mirrors the tile for a walk toward -x), and rendered as a white coverage mask with an orthographic camera.
The mask is rendered at `scale` times the tile size, box-filtered down, blurred by `BLUR_M` metres (the frosted glass
diffuses the shadow's edge) and faded out at the tile's bottom (`FADE_M`, the hips: the window's sill cuts lower). RGB
is white and alpha the shadow, so the game tints it; a `GUTTER` of empty pixels keeps neighbouring tiles from bleeding
through mipmaps.

The layout must match Core `DoorShadows` (tile size and metres, rows, frames, the tile's floor offset): the import
test checks the PNG's size, and `DoorShadowTests` the layout.
"""
import math
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
REPO = os.path.dirname(os.path.dirname(TOOLS))
for sub in ("style", "pip", "chars", "export", "crowd"):
    p = os.path.join(TOOLS, sub)
    if p not in sys.path:
        sys.path.insert(0, p)

import crowd_kit as kit  # noqa: E402
import crowd_review as cr  # noqa: E402

MODELS = os.path.join(REPO, "Assets", "SpookyStreet", "Content", "Resources", "Models")
CROWD = os.path.join(MODELS, "Characters", "Crowd")
OUT = os.path.join(MODELS, "Environment", "DoorShadows_Mask.png")

# Core DoorShadows.Rows (one neighbour per row, top row first) and the frames of one Walk cycle per row.
ROWS = ["Neighbour_Fogg", "Neighbour_Pearl", "Neighbour_AbbottA", "Neighbour_AbbottB",
        "Neighbour_HalloranA", "Neighbour_HalloranB", "Neighbour_Saltbox", "Neighbour_Cedar"]
FRAMES = 8
TILE_W, TILE_H = 128, 256          # pixels
TILE_M_W, TILE_M_H = 0.9, 1.6      # metres the tile covers (pixels are 1.6 m / 256 tall, 0.9 m / 128 wide)
TILE_FLOOR = 0.45                  # the tile's bottom edge stands this high over the hall floor
TILE_AHEAD = 0.06                  # the tile's centre stands this far ahead of the neighbour's root (walk direction)
PX_PER_M = TILE_H / TILE_M_H       # the square-pixel working resolution (rendered, blurred, then squeezed to TILE_W)
WORK_W = int(round(TILE_M_W * PX_PER_M))
BLUR_M = 0.016                     # Gaussian sigma of the frosted glass's diffusion
FADE_M = 0.12                      # the bottom fade (the hips; the sill always cuts above it)
GUTTER = 2                         # empty pixels round each tile
SILL_M = 0.65 - TILE_FLOOR         # the lowest hall window's sill over the tile's bottom (Nana Pearl's, 0.65 m)


def args():
    rest = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return dict(a.split("=", 1) for a in rest if "=" in a)


def white_material():
    mat = bpy.data.materials.new("ShadowMask")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    nodes.clear()
    emit = nodes.new("ShaderNodeEmission")
    emit.inputs["Color"].default_value = (1, 1, 1, 1)
    out = nodes.new("ShaderNodeOutputMaterial")
    links.new(emit.outputs[0], out.inputs[0])
    return mat


def gaussian(img, sigma):
    """Separable Gaussian blur of a 2-D array (edges padded with zero: the tile is empty there)."""
    r = max(1, int(math.ceil(sigma * 3)))
    x = np.arange(-r, r + 1, dtype=np.float32)
    k = np.exp(-0.5 * (x / sigma) ** 2)
    k /= k.sum()
    p = np.pad(img, r)
    rows = np.zeros((p.shape[0], img.shape[1]), np.float32)
    for i in range(2 * r + 1):
        rows += k[i] * p[:, i:i + img.shape[1]]
    out = np.zeros(img.shape, np.float32)
    for i in range(2 * r + 1):
        out += k[i] * rows[i:i + img.shape[0], :]
    return out


def setup(scale):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.eevee.taa_render_samples = 16
    scene.render.film_transparent = True
    scene.render.resolution_x, scene.render.resolution_y = WORK_W * scale, TILE_H * scale
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("Black")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.0
    scene.world = world
    cam_data = bpy.data.cameras.new("Ortho")
    cam_data.type = "ORTHO"
    cam_data.sensor_fit = "VERTICAL"
    cam_data.ortho_scale = TILE_M_H  # the tile's height
    cam = bpy.data.objects.new("Ortho", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    # From the front of the walk's side (-y), looking +y; the neighbour walks toward +x (image right).
    cam.location = (TILE_AHEAD, -6.0, TILE_FLOOR + TILE_M_H / 2)
    cam.rotation_euler = (math.radians(90), 0, 0)
    return scene, cam


def render_mask(scene, path, scale):
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    w, h = WORK_W * scale, TILE_H * scale
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    os.remove(path)
    a = px[:, :, 3]
    # box filter down to square working pixels (rows stay bottom-up, as Blender gives them)
    return a.reshape(TILE_H, scale, WORK_W, scale).mean(axis=(1, 3))


def squeeze(img):
    """Resample the square working pixels' columns to the tile's TILE_W (linear, by pixel centres)."""
    src = (np.arange(TILE_W, dtype=np.float32) + 0.5) * img.shape[1] / TILE_W - 0.5
    i0 = np.clip(np.floor(src).astype(int), 0, img.shape[1] - 1)
    i1 = np.clip(i0 + 1, 0, img.shape[1] - 1)
    t = np.clip(src - i0, 0.0, 1.0)
    return img[:, i0] * (1 - t) + img[:, i1] * t


def bake_tile(mask):
    soft = squeeze(gaussian(mask, BLUR_M * PX_PER_M))
    fade_px = FADE_M * PX_PER_M
    y = np.arange(TILE_H, dtype=np.float32)[:, None]  # bottom-up
    ramp = np.clip((y - GUTTER) / fade_px, 0.0, 1.0)
    soft *= ramp * ramp * (3 - 2 * ramp)
    soft[:GUTTER, :] = 0
    soft[-GUTTER:, :] = 0
    soft[:, :GUTTER] = 0
    soft[:, -GUTTER:] = 0
    return np.clip(soft, 0.0, 1.0)


def main():
    a = args()
    out = a.get("out", OUT)
    folder = a.get("crowd", CROWD)
    scale = int(a.get("scale", "2"))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene, _ = setup(scale)
    cr.RECIPES.update(kit.NEIGHBOURS)
    mat = white_material()
    tmp = os.path.join(os.path.dirname(out), "_door_shadow_tile.png")
    atlas = np.zeros((len(ROWS) * TILE_H, FRAMES * TILE_W), np.float32)  # top-down rows
    report = []
    for r, wid in enumerate(ROWS):
        m = cr.walker(folder, wid, mat)
        cr.place(m, 0.0, yaw=90.0)  # the walkers face -y at yaw 0: +90 faces +x
        n = cr.clip_len(m, "Walk")
        widths = []
        for f in range(FRAMES):
            frame = round(f * n / FRAMES)
            cr.set_pose(m, "Walk", frame)
            tile = bake_tile(render_mask(scene, tmp, scale))
            cols = np.where(tile.max(axis=0) > 0.05)[0]
            widths.append((cols.min(), cols.max()) if len(cols) else (0, 0))
            seen = tile[int(SILL_M * PX_PER_M):, :]  # what a window can show (above its lowest sill)
            edge = max(seen[:, GUTTER].max(), seen[:, -GUTTER - 1].max(), seen[-GUTTER - 1, :].max())
            if edge > 0.02:
                print(f"[door_shadows] WARNING {wid} frame {frame}: the shadow touches the tile's edge ({edge:.2f})")
            y0 = r * TILE_H
            x0 = f * TILE_W
            atlas[y0:y0 + TILE_H, x0:x0 + TILE_W] = tile[::-1, :]  # to top-down
        report.append(f"{wid}: Walk {n} frames, columns {min(w[0] for w in widths)}..{max(w[1] for w in widths)} of {TILE_W}")
        for o in m["all"]:
            o.hide_render = True
        m["mover"].location = (50.0 * (r + 1), 0, 0)
    rgba = np.ones((atlas.shape[0], atlas.shape[1], 4), np.float32)
    rgba[:, :, 3] = atlas
    img = bpy.data.images.new("DoorShadows", atlas.shape[1], atlas.shape[0], alpha=True, float_buffer=False)
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(rgba[::-1].ravel())  # Blender pixels are bottom-up
    img.filepath_raw = out
    img.file_format = "PNG"
    img.save()
    for line in report:
        print("[door_shadows]", line)
    print("[door_shadows] atlas ->", out, atlas.shape[1], "x", atlas.shape[0])


if __name__ == "__main__":
    main()
