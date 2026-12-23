"""python film.py <folder of things> <folder out> thing:move[:turned] ...      a sheet of moments of each move, seen from the game camera or closer, without Blender's slow light.
Used with the Python that has Blender (see Tools/characters/factory). WIDE=metres across one picture, EVERY=pictures between two moments, DOWN=camera."""
import math, os, sys
from pathlib import Path
HERE = Path(__file__).resolve().parent; sys.path[:0] = [str(HERE), str(HERE.parents[1] / "characters")]
import bpy, numpy as np
from PIL import Image, ImageDraw
from factory import scene
from world import kit
import motion, library

if __name__ == "__main__":
    folder, out, *want = sys.argv[1:]; wide, every, down, size = float(os.environ.get("WIDE", 2.6)), int(os.environ.get("EVERY", 3)), float(os.environ.get("DOWN", 56)), int(os.environ.get("SIZE", 150)); os.makedirs(out, exist_ok=True); rows = []
    for w in want:
        name, move, *a = w.split(":"); a = float(a[0]) if a else 60.; Z = kit.load(f"{folder}/{name}.npz"); B = motion.Body(Z); M = library.moves(name, B, Z)[move]; P = B.points(Z, *M); c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); P = P @ np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]]); at = list(range(0, len(P), every)); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
        for i, k in enumerate(at): o = kit.show(Z, P[k]); o.location = ((i - (len(at) - 1) / 2) * wide, 0, 0)
        bpy.ops.mesh.primitive_plane_add(size=300); g = bpy.data.materials.new("g"); g.diffuse_color = (.13, .15, .13, 1); bpy.context.object.data.materials.append(g); bpy.context.object.data.color_attributes.new("Col", "FLOAT_COLOR", "CORNER").data.foreach_set("color", [.13, .15, .13, 1] * 4)
        sc.render.engine = "BLENDER_WORKBENCH"; h = sc.display.shading; h.color_type = "VERTEX"; h.show_cavity = True; h.show_shadows = True; h.shadow_intensity = .4; sc.view_settings.view_transform = "Standard"; sc.view_settings.exposure = .9; c = scene.camera((0, 0, float(os.environ.get("Z", .5))), 0, down, 60); c.data.type = "ORTHO"; c.data.sensor_fit = "HORIZONTAL"; c.data.ortho_scale = wide * len(at); c.data.clip_end = 300; sc.render.resolution_x, sc.render.resolution_y = size * len(at), size; f = f"{out}/{name}-{move}.png"; sc.render.filepath = f; bpy.ops.render.render(write_still=True); im = Image.open(f).convert("RGB"); d = ImageDraw.Draw(im)
        for i, k in enumerate(at): d.text((i * size + 4, 3), f"{k / motion.SUB:g}", fill=(255, 255, 255))
        d.text((4, size - 14), w, fill=(255, 230, 150)); per = 12; [rows.append(im.crop((j * size, 0, min(j + per, len(at)) * size, size))) for j in range(0, len(at), per)]
    W = max(r.width for r in rows); sheet = Image.new("RGB", (W, sum(r.height + 2 for r in rows))); y = 0
    for r in rows: sheet.paste(r, (0, y)); y += r.height + 2
    sheet.save(f"{out}/sheet.jpg", quality=88); print("SHEET", len(rows))
