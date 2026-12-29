# Intro.blend(정지 구도)에 컷씬 애니메이션을 입혀 Intro_Anim.blend로 저장한다
# 컷: 검은 화면 2초, 흐림에서 초점 4초, 병으로 접근 4초, 파도와 수면 시점 6초, 흐려지며 암전 2초
import math
import os
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

FPS = 24
END = 18 * FPS
random.seed(2)
here = os.path.dirname(bpy.data.filepath)
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, END
sc.render.fps = FPS
cam = sc.camera
sea = bpy.data.objects["Sea"]
ocean = sea.modifiers["Ocean"]


def smooth(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


def keys(frame, table):
    """(frame, value) 목록 사이를 부드럽게 잇는다"""
    if frame <= table[0][0]:
        return table[0][1]
    for (f0, v0), (f1, v1) in zip(table, table[1:]):
        if frame <= f1:
            return lerp(v0, v1, smooth((frame - f0) / (f1 - f0)))
    return table[-1][1]


# ---- 바다가 움직인다
for f in (1, END):
    ocean.time = 1 + (f - 1) / FPS
    ocean.keyframe_insert("time", frame=f)

# ---- 병과 그 안의 것들은 함께 흔들린다
pivot = Vector((1.2, 0.0, -0.1))
floater = bpy.data.objects.new("Float", None)
sc.collection.objects.link(floater)
floater.location = pivot
bpy.context.view_layer.update()
names = ("Bottle - Low poly", "Liquid", "Island", "Bottle Spot")
riders = [o for o in bpy.data.objects
          if o.parent is None and (o.name in names or o.name.startswith("Foam"))]
for o in riders:
    world = o.matrix_world.copy()
    o.parent = floater
    o.matrix_parent_inverse = Matrix.Translation(-pivot)
    o.matrix_basis = world

# 병 자리의 파도 높이를 몇 프레임마다 재서 병이 물을 타게 한다
samples = {}
for f in list(range(1, END, 6)) + [END]:
    sc.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = sea.evaluated_get(dg)
    inv = ev.matrix_world.inverted()
    heights = []
    for x in (0.4, 1.2, 2.0):
        origin = inv @ Vector((x, 0.0, 5.0))
        hit, loc, _, _ = ev.ray_cast(origin, Vector((0, 0, -1)))
        if hit:
            heights.append((ev.matrix_world @ loc).z)
    samples[f] = sum(heights) / len(heights) if heights else -0.15
mean = sum(samples.values()) / len(samples)
for f, h in samples.items():
    t = (f - 1) / FPS
    floater.location = pivot + Vector((0, 0, (h - mean) * 0.6 + 0.012 * math.sin(t * 2.1)))
    floater.rotation_euler = (math.radians(3.0) * math.sin(t * 1.7),
                              math.radians(2.0) * math.sin(t * 1.25 + 1.0),
                              math.radians(2.5) * math.sin(t * 0.6))
    floater.keyframe_insert("location", frame=f)
    floater.keyframe_insert("rotation_euler", frame=f)

# ---- 반짝임은 떠다니며 깜빡이고 갈매기는 날아간다
for o in [o for o in bpy.data.objects if o.name.startswith("Sparkle")]:
    base, phase, size = o.location.copy(), random.random() * math.tau, o.scale.x
    for f in range(1, END + 1, 8):
        t = f / FPS
        o.location = base + Vector((0.05 * math.sin(t + phase), 0, 0.08 * math.sin(t * 0.8 + phase)))
        o.scale = (size * (0.6 + 0.4 * math.sin(t * 3 + phase)),) * 3
        o.keyframe_insert("location", frame=f)
        o.keyframe_insert("scale", frame=f)
for o in [o for o in bpy.data.objects if o.name.startswith("Gull")]:
    base, phase, size = o.location.copy(), random.random() * math.tau, o.scale.x
    for f in range(1, END + 1, 4):
        t = f / FPS
        o.location = base + Vector((0.12 * (t - 9), 0, 0.12 * math.sin(t * 1.3 + phase)))
        o.scale = (size, size, size * (0.35 + 1.1 * math.sin(t * 6 + phase)))
        o.keyframe_insert("location", frame=f)
        o.keyframe_insert("scale", frame=f)

# ---- 카메라: (목표점, 올려다보는 각, 거리, 렌즈, shift)
NEAR = (cam.location.copy(), Vector((1.25, 0, 0.55)), cam.data.lens, cam.data.shift_y)
near_offset = NEAR[0] - NEAR[1]
NEAR = (NEAR[1], math.atan2(near_offset.z, -near_offset.y), near_offset.length, NEAR[2], NEAR[3])
FAR = (Vector((1.25, 0, 0.1)), math.radians(40), 22.0, 44.0, 0.0)
WATER = (Vector((1.35, 0, 0.22)), math.radians(4), 5.4, 50.0, 0.03)
WATER_IN = (Vector((1.35, 0, 0.22)), math.radians(4), 5.0, 50.0, 0.03)
CUT = 259  # 파도가 화면을 다 가린 프레임


def mix_shot(a, b, t):
    return tuple(a[i].lerp(b[i], t) if i == 0 else lerp(a[i], b[i], t) for i in range(5))


def shot(f):
    if f < 145:
        return mix_shot(FAR, FAR, 0)
    if f < CUT:
        return mix_shot(FAR, NEAR, smooth((f - 145) / 96))
    return mix_shot(WATER, WATER_IN, smooth((f - CUT) / (END - CUT)))


exposure = sc.view_settings.exposure
for f in range(1, END + 1):
    target, el, dist, lens, shift = shot(f)
    cam.location = target + Vector((0, -math.cos(el) * dist, math.sin(el) * dist))
    cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    cam.data.shift_y = shift
    # 초점: 컷 2에서 흐림이 걷히고 컷 5에서 다시 흐려진다
    sharp = smooth((f - 85) / 60) * (1 - smooth((f - 385) / 40))
    cam.data.dof.focus_distance = lerp(1.2, dist, sharp)
    cam.data.dof.aperture_fstop = math.exp(lerp(math.log(0.06), math.log(1.2), sharp))
    cam.keyframe_insert("location", frame=f)
    cam.keyframe_insert("rotation_euler", frame=f)
    cam.data.keyframe_insert("lens", frame=f)
    cam.data.keyframe_insert("shift_y", frame=f)
    cam.data.dof.keyframe_insert("focus_distance", frame=f)
    cam.data.dof.keyframe_insert("aperture_fstop", frame=f)
    sc.view_settings.exposure = keys(f, [(1, -14.0), (48, -14.0), (84, exposure),
                                          (385, exposure), (END - 4, -14.0)])
    sc.view_settings.keyframe_insert("exposure", frame=f)

# ---- 컷 4의 파도: 카메라 바로 앞을 덮는 물 장막
DIST = 0.6
COLS = 80
mat = bpy.data.materials.new("Intro Wave Curtain")
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
emit = nt.nodes.new("ShaderNodeEmission")
coord = nt.nodes.new("ShaderNodeTexCoord")
noise = nt.nodes.new("ShaderNodeTexNoise")
noise.inputs["Scale"].default_value = 9
noise.inputs["Detail"].default_value = 5
stretch = nt.nodes.new("ShaderNodeMapping")
stretch.inputs["Scale"].default_value = (1, 3.5, 1)
ramp = nt.nodes.new("ShaderNodeValToRGB")
e = ramp.color_ramp.elements
e[0].position, e[0].color = 0.38, (0.004, 0.06, 0.14, 1)
e[1].position, e[1].color = 0.66, (0.03, 0.32, 0.44, 1)
ramp.color_ramp.elements.new(0.74).color = (0.6, 0.82, 0.86, 1)
nt.links.new(coord.outputs["Object"], stretch.inputs["Vector"])
nt.links.new(stretch.outputs[0], noise.inputs["Vector"])
nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
nt.links.new(ramp.outputs["Color"], emit.inputs["Color"])
nt.links.new(emit.outputs[0], out.inputs["Surface"])

half_w, half_h = DIST * 18 / 50, DIST * 18 / 50 * 9 / 16
crest = 0.018
verts, faces = [], []
for i in range(COLS + 1):
    x = lerp(-half_w * 1.5, half_w * 1.5, i / COLS)
    top = math.sin(x * 26) * crest + math.sin(x * 61 + 1.3) * crest * 0.4
    verts += [(x, -half_h * 4, 0), (x, top, 0)]
for i in range(COLS):
    v = i * 2
    faces.append((v, v + 2, v + 3, v + 1))
mesh = bpy.data.meshes.new("Wave Curtain")
mesh.from_pydata(verts, [], faces)
mesh.materials.append(mat)
curtain = bpy.data.objects.new("Wave Curtain", mesh)
sc.collection.objects.link(curtain)
curtain.parent = cam
for attr in ("visible_shadow", "visible_diffuse", "visible_glossy", "visible_transmission"):
    setattr(curtain, attr, False)

low, high = -half_h * 1.45, half_h * 1.9
cover = [(241, 0.0), (CUT, 1.0), (277, 0.2), (301, 0.2), (319, 0.75), (337, 0.0)]
for f in range(1, END + 1):
    amount = keys(f, cover)
    hidden = f < 241 or f > 337
    curtain.location = (0.03 * math.sin(f / FPS * 4), lerp(low, high, amount), -DIST)
    curtain.hide_render = hidden
    curtain.hide_viewport = hidden
    curtain.keyframe_insert("location", frame=f)
    curtain.keyframe_insert("hide_render", frame=f)
    curtain.keyframe_insert("hide_viewport", frame=f)

sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(here, "Intro_Anim.blend"))
print("ANIM OK", len(riders), round(mean, 3))
