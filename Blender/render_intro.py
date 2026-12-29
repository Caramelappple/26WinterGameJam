# 사용: blender -b Intro_Anim.blend -P render_intro.py -- <출력폴더> <샘플> <가로> [프레임,프레임...]
import sys
import time

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
out, samples, width = args[0], int(args[1]), int(args[2])
sc = bpy.context.scene

prefs = bpy.context.preferences.addons["cycles"].preferences
prefs.compute_device_type = "OPTIX"
prefs.get_devices()
for device in prefs.devices:
    device.use = device.type == "OPTIX"
sc.cycles.device = "GPU"
sc.cycles.samples = samples
sc.cycles.use_denoising = True
sc.render.use_persistent_data = True
sc.render.resolution_x, sc.render.resolution_y = width, width * 9 // 16
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = "PNG"

frames = [int(f) for f in args[3].split(",")] if len(args) > 3 else range(sc.frame_start, sc.frame_end + 1)
for f in frames:
    start = time.time()
    sc.frame_set(f)
    sc.render.filepath = f"{out}/f{f:04d}.png"
    bpy.ops.render.render(write_still=True)
    print(f"FRAME {f} {time.time() - start:.1f}s", flush=True)
