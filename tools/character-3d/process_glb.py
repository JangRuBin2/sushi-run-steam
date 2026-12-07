# 이미지→3D(TRELLIS.2 등)로 받은 GLB를 게임용으로 정리해요. 사용법: docs/ASSET-PIPELINE.md 3절
#   blender -b --python tools/character-3d/process_glb.py -- <입력.glb> <출력 폴더> <이름> <키(m)> <삼각형 수> [밝기 배율]
# 하는 일: 복셀 리메시(닫힌 표면) → 면 수 줄이기 → UV 새로 펴기 → 원본에서 색 굽기 → 발바닥 원점·키 맞추기
#          → <이름>_mesh.fbx + <이름>_tex.jpg + 확인 렌더 4장(front/three/side/back)
# 원본을 바로 면 줄이기 하면 UV 조각마다 꼭짓점이 떨어져 있어 면이 찢어져요. 그래서 리메시 후 다시 구워요.
import bpy, bmesh, sys, math, mathutils
argv = sys.argv[sys.argv.index("--")+1:]
src, outdir, name, height, tris = argv[0], argv[1], argv[2], float(argv[3]), int(argv[4])
gain = float(argv[5]) if len(argv) > 5 else 1.0
TEX = 2048
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in bpy.context.scene.objects: o.select_set(o.type == 'MESH')
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1: bpy.ops.object.join()
hi = bpy.context.view_layer.objects.active
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.context.scene.objects):
    if o != hi: bpy.data.objects.remove(o)
me = hi.data
vs = [v.co for v in me.vertices]
mn = mathutils.Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
mx = mathutils.Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
s = height / (mx.z - mn.z)
off = mathutils.Vector(((mn.x+mx.x)/2, (mn.y+mx.y)/2, mn.z))
for v in me.vertices: v.co = (v.co - off) * s
me.update()
size = (mx - mn) * s
# 원본 재질: 불투명으로
for mat in me.materials:
    try: mat.blend_method = 'OPAQUE'
    except Exception: pass
    for nd in mat.node_tree.nodes:
        if nd.type == 'BSDF_PRINCIPLED':
            for l in list(nd.inputs['Alpha'].links): mat.node_tree.links.remove(l)
            nd.inputs['Alpha'].default_value = 1.0
# 저폴리 사본
lo = hi.copy(); lo.data = hi.data.copy(); bpy.context.scene.collection.objects.link(lo)
lo.name = name; lo.data.name = name
bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.context.view_layer.objects.active = lo
try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
except Exception as e: print("NOCLEAR", e)
for uv in list(lo.data.uv_layers): lo.data.uv_layers.remove(uv)
lo.data.materials.clear()
# 복셀로 다시 짜서 닫힌 깨끗한 표면으로 만든 뒤 면 수를 줄여요
m = lo.modifiers.new("rm", 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = height / 110.0; m.use_smooth_shade = True
bpy.ops.object.modifier_apply(modifier="rm")
lo.data.calc_loop_triangles(); n = len(lo.data.loop_triangles)
sm = lo.modifiers.new("sm", 'SMOOTH'); sm.factor = 0.5; sm.iterations = 6
bpy.ops.object.modifier_apply(modifier="sm")
print("REMESHED verts", len(lo.data.vertices), "tris", n)
if n > tris:
    m = lo.modifiers.new("dec", 'DECIMATE'); m.ratio = tris / n
    bpy.ops.object.modifier_apply(modifier="dec")
for p in lo.data.polygons: p.use_smooth = True
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
lo.data.calc_loop_triangles()
print("RESULT tris", len(lo.data.loop_triangles), "size(x,y,z)", tuple(round(v, 3) for v in size))
# 굽기용 재질
img = bpy.data.images.new(name + "_tex", TEX, TEX, alpha=False)
mat = bpy.data.materials.new(name); mat.use_nodes = True
nt = mat.node_tree; bsdf = [nd for nd in nt.nodes if nd.type == 'BSDF_PRINCIPLED'][0]
tex = nt.nodes.new('ShaderNodeTexImage'); tex.image = img
nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.35
nt.nodes.active = tex
lo.data.materials.clear(); lo.data.materials.append(mat)
sc = bpy.context.scene
try: sc.view_settings.view_transform = 'Standard'  # 기본(AgX)은 밝은 색을 눌러서 흰 밥이 회색으로 저장돼요
except Exception: pass
sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 16
sc.render.bake.use_selected_to_active = True
sc.render.bake.cage_extrusion = 0.012 * height; sc.render.bake.max_ray_distance = 0.04 * height
sc.render.bake.margin = 8
sc.render.bake.use_pass_direct = False; sc.render.bake.use_pass_indirect = False; sc.render.bake.use_pass_color = True
bpy.ops.object.select_all(action='DESELECT'); hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active = lo
bpy.ops.object.bake(type='DIFFUSE')
if gain != 1.0:
    # TRELLIS 기본색은 흰색이 회색(약 0.74)으로 나와요. 배율로 밝혀요 (검은 눈은 그대로 어두움)
    import numpy as np
    px = np.empty(TEX * TEX * 4, dtype=np.float32); img.pixels.foreach_get(px)
    px = px.reshape(-1, 4); px[:, :3] = np.clip(px[:, :3] * gain, 0.0, 1.0)
    img.pixels.foreach_set(px.ravel()); img.update()
sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.image_settings.color_mode = 'RGB'
img.save_render(outdir + "/" + name + "_tex.jpg", scene=sc)
print("BAKED")
bpy.data.objects.remove(hi)
bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.context.view_layer.objects.active = lo
bpy.ops.export_scene.fbx(filepath=outdir + "/" + name + "_mesh.fbx", use_selection=True, axis_forward='-Z', axis_up='Y',
    apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE',
    path_mode='STRIP', embed_textures=False)
# 확인 렌더
ids = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in ids else 'BLENDER_EEVEE_NEXT'
sc.render.image_settings.file_format = 'PNG'
sc.render.resolution_x = 700; sc.render.resolution_y = 700
try: sc.view_settings.view_transform = 'Standard'
except Exception: pass
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (0.30, 0.42, 0.55, 1); bg.inputs[1].default_value = 0.9
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); sun.data.energy = 2.0
sun.rotation_euler = (math.radians(50), 0, math.radians(-25)); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 60
ctr = mathutils.Vector((0, 0, height/2)); r = size.length / 2
for nm, ang, el in [("front",0,8),("three",35,15),("side",90,8),("back",180,8)]:
    a = math.radians(ang); e = math.radians(el); d = r*4.0
    pos = ctr + mathutils.Vector((math.sin(a)*math.cos(e)*d, -math.cos(a)*math.cos(e)*d, math.sin(e)*d))
    cam.location = pos; cam.rotation_euler = (ctr-pos).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath = outdir + "/" + name + "_" + nm + ".png"
    bpy.ops.render.render(write_still=True)
print("PROCESS_DONE")
