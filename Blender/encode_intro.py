# 사용: blender -b --factory-startup -P encode_intro.py -- <프레임폴더> <출력.mp4> <가로>
import os
import sys

import bpy

folder, output, width = sys.argv[sys.argv.index("--") + 1:]
frames = sorted(f for f in os.listdir(folder) if f.endswith(".png"))
sc = bpy.context.scene
sc.render.fps = 24
sc.frame_start, sc.frame_end = 1, len(frames)
sc.render.resolution_x, sc.render.resolution_y = int(width), int(width) * 9 // 16
sc.render.resolution_percentage = 100
# 이미 색이 입혀진 그림이라 다시 톤 변환하지 않는다
sc.view_settings.view_transform = "Standard"

editor = sc.sequence_editor_create()
strips = editor.strips if hasattr(editor, "strips") else editor.sequences
strip = strips.new_image("intro", os.path.join(folder, frames[0]), 1, 1)
for name in frames[1:]:
    strip.elements.append(name)

# 앞 1초는 검은 화면에서 서서히 연다(끝의 암전은 렌더에 들어 있다)
strip.blend_type = "ALPHA_OVER"
for frame, alpha in ((1, 0.0), (30, 1.0)):
    strip.blend_alpha = alpha
    strip.keyframe_insert("blend_alpha", frame=frame)

settings = sc.render.image_settings
if hasattr(settings, "media_type"):
    settings.media_type = "VIDEO"
settings.file_format = "FFMPEG"
sc.render.ffmpeg.format = "MPEG4"
sc.render.ffmpeg.codec = "H264"
sc.render.ffmpeg.constant_rate_factor = "HIGH"
sc.render.filepath = output
bpy.ops.render.render(animation=True)
print("VIDEO", len(frames), output)
