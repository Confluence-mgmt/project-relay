"""What every script here needs from Blender. Works in both ways of starting:
  python build.py jinwoo out.pkl                                  Python 3.13 with the bpy package
  blender --background --python build.py -- jinwoo out.pkl        a normal Blender, which also needs pillow in its own Python"""
import os, sys
import bpy


def args(): return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]

def cycles():
    """Turns on Cycles, on a graphics card if Blender finds one, else on two processor threads. RELAY_CPU=1 keeps it on the processor."""
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.device = "CPU"
    if "RELAY_CPU" not in os.environ and "cycles" in bpy.context.preferences.addons:
        p = bpy.context.preferences.addons["cycles"].preferences
        for kind in ("OPTIX", "CUDA", "HIP", "METAL", "ONEAPI"):
            try: p.compute_device_type = kind
            except TypeError: continue                                                       # this Blender does not know the kind
            p.get_devices(); cards = [d for d in p.devices if d.type == kind]
            if cards:
                for d in p.devices: d.use = d in cards
                s.cycles.device = "GPU"; print("cycles: on", cards[0].name, flush=True); return s
    s.render.threads_mode = "FIXED"; s.render.threads = 2; return s
