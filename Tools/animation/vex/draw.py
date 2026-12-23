"""Draws heroes from ready points (as T-101 does for Braum). Blender only does the light.   python draw.py job.json
job: actors [{folder, points.npz with one array p<part> of (frames, points, 3) in the world}], cams, size, engine clay or cycles, out, frames.
crop: draws only the piece round the actors and writes where it goes, x y, into a .json beside it."""
import json, math, os, sys
from pathlib import Path
import bpy, numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "characters"))
from factory import blender, scene, show
job = json.load(open(sys.argv[-1])); out = Path(job["out"]); out.mkdir(parents=True, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; actors = []
for a in job["actors"]:
    if "shape" in a:                      # a thing with colours on its points instead of a hero with textures: npz with colour, glow, faces and corners (points of each face)
        Z = np.load(a["shape"]); me = bpy.data.meshes.new("thing"); cut = np.cumsum(Z["corners"])[:-1]; me.from_pydata(np.zeros((len(Z["colour"]), 3)).tolist(), [], [f.tolist() for f in np.split(Z["faces"], cut)]); me.attributes.new("Col", "FLOAT_COLOR", "POINT").data.foreach_set("color", np.column_stack([Z["colour"], Z["glow"]]).astype("f4").ravel()); m = bpy.data.materials.new("thing"); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]; c = nt.nodes.new("ShaderNodeAttribute"); c.attribute_name = "Col"; nt.links.new(c.outputs["Color"], b.inputs["Base Color"]); nt.links.new(c.outputs["Color"], b.inputs["Emission Color"]); k = nt.nodes.new("ShaderNodeMath"); k.operation = "MULTIPLY_ADD"; k.inputs[1].default_value = 1.6; k.inputs[2].default_value = .10; nt.links.new(c.outputs["Alpha"], k.inputs[0]); nt.links.new(k.outputs[0], b.inputs["Emission Strength"]); b.inputs["Roughness"].default_value = .95; me.materials.append(m); o = bpy.data.objects.new("thing", me); s.collection.objects.link(o); actors.append([(o, np.load(a["points"])["p0"])]); continue
    old = set(s.collection.objects); show.game_hero(a["folder"], None); new = [o for o in s.collection.objects if o not in old]; Z = np.load(a["points"]); actors.append([(o, Z[f"p{i}"]) for i, o in enumerate(new)])
W, H = job["size"]; s.render.resolution_x, s.render.resolution_y = W, H; clay = job["engine"] == "clay"; cams = []
for c in job["cams"]:
    d = bpy.data.cameras.new(c["name"]); d.type = "ORTHO"; d.ortho_scale = c["width"]*max(1, 1); d.sensor_fit = "HORIZONTAL"; d.clip_end = 200; o = bpy.data.objects.new(c["name"], d); s.collection.objects.link(o); cams.append(o)
if clay:
    s.render.engine = "BLENDER_WORKBENCH"; sh = s.display.shading; sh.color_type = "TEXTURE"; sh.light = "STUDIO"; sh.show_cavity = True; sh.show_shadows = True; sh.shadow_intensity = .35; s.view_settings.exposure = 1.1; s.view_settings.view_transform = "Standard"; s.world = bpy.data.worlds.new("w"); sh.background_type = "VIEWPORT"; sh.background_color = (.16, .18, .16)
    for m in bpy.data.materials:
        if m.use_nodes: m.node_tree.nodes.active = next((n for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and "colour" in n.image.name), next((n for n in m.node_tree.nodes if n.type == "TEX_IMAGE"), None))
    bpy.ops.mesh.primitive_plane_add(size=60); g = bpy.data.materials.new("floor"); bpy.context.object.data.materials.append(g); g.use_nodes = True; im = bpy.data.images.new("tiles", 512, 512); px = np.ones((512, 512, 4), "f4")*[.30, .32, .29, 1]; px[::128] = px[:, ::128] = [.16, .18, .16, 1]; px[1::128] = px[:, 1::128] = [.16, .18, .16, 1]; im.pixels.foreach_set(px.astype("f4").ravel()); t = g.node_tree.nodes.new("ShaderNodeTexImage"); t.image = im; g.node_tree.nodes.active = t
    for l in bpy.context.object.data.uv_layers[0].data: l.uv *= 15
else:
    f = 2.2
    scene.lamp("sun", (-2.6*f, -3.6*f, 5.2*f), 520*f*f*1.25, 1.5*f, (1, .90, .74), (0, 0, .9)); scene.lamp("back", (2.6*f, 3.2*f, 3.6*f), 330*f*f, 1.*f, (.42, .72, 1), (0, 0, 1.2)); scene.lamp("fill", (3.6*f, -3*f, 1.6*f), 70*f*f, 3*f, (.55, .75, 1), (0, 0, 1)); w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; b = w.node_tree.nodes["Background"]; b.inputs[0].default_value = (.10, .22, .27, 1); b.inputs[1].default_value = .55        # the film light of Tools/animation/blender/arena.py
    blender.cycles(); c = s.cycles; c.samples = job.get("samples", 8); c.use_denoising = True; c.max_bounces = 4; c.transparent_max_bounces = 16; c.sample_clamp_indirect = 4; c.use_auto_tile = False; c.seed = 3; s.render.use_persistent_data = True; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.exposure = .35; bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.is_shadow_catcher = True; s.render.film_transparent = True; s.render.image_settings.color_mode = "RGBA"
s.render.image_settings.file_format = "PNG"; s.render.image_settings.compression = 15
for k in job["frames"]:
    for parts in actors:
        for o, p in parts: o.data.vertices.foreach_set("co", p[k if len(p) > 1 else 0].astype("f4").ravel()); o.data.update()
    for c, o in zip(job["cams"], cams):
        look = np.array(c["look"][k] if np.ndim(c["look"]) == 2 else c["look"], float); a, e = math.radians(c["turn"]), math.radians(c["down"]); at = look + 40*np.array([math.sin(a)*math.cos(e), -math.cos(a)*math.cos(e), math.sin(e)]); o.location = at.tolist(); o.rotation_euler = (math.pi/2 - e, 0, a); s.camera = o
        if job.get("crop"):
            q = np.concatenate([p[k if len(p) > 1 else 0] for parts in actors for _, p in parts]) - look; f = W/c["width"]; px = np.column_stack([W/2 + (q @ [math.cos(a), math.sin(a), 0])*f, H/2 - (q @ [-math.sin(a)*math.sin(e), math.cos(a)*math.sin(e), math.cos(e)])*f]); lo, hi = np.maximum(px.min(0) - 14, 0).astype(int), np.minimum(px.max(0) + [70, 14], [W, H]).astype(int)      # his shadow falls to the right
            r = s.render; r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x = (lo[0]+.25)/W, (hi[0]+.25)/W; r.border_min_y, r.border_max_y = (H-hi[1]+.25)/H, (H-lo[1]+.25)/H; (out / f"{c['name']}_{k:04d}.json").write_text(json.dumps(lo.tolist()))
        s.render.filepath = str(out / f"{c['name']}_{k:04d}.png"); bpy.ops.render.render(write_still=True)
print("DRAWN", len(job["frames"]))
