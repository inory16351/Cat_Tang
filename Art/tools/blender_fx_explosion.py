"""공용 폭발 이펙트 메시 (2026-12-09, 시안 Art/tools/specs/fx_explosion_1209_concept.jpg).
사용자: '폭발 이펙트 새로 만들어 · 총알 발사 이펙트 복사해서 쓰지 말고' → 총구 섬광(별 · 가시) 메시는 하나도 안 씀.

실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_explosion.py
결과: Game/Assets/Art/FX/Meshes/fx_blast_*.fbx → Unity FxMeshImporter.ImportSelected(...) → Resources/FX/Meshes/fx_blast_*.asset

- fx_blast_puff_0/1  뭉게뭉게한 불덩이 (둥근 덩이 7~8개를 붙여 복셀 리메시). 밑면 가운데 = 원점, 지름 약 2 · 높이 약 1.6.
                     셰이더 CatTang/ToonBlast가 물체 좌표로 무늬를 만들기 때문에 UV는 참고용 (구면).
- fx_blast_scorch    바닥 그을음: 불규칙한 얼룩 + 바깥으로 뻗는 가는 금 8~9갈래 (반지름 1, 평면 UV)
- fx_blast_gearshard 부러진 톱니 조각 (호 110°, 이 3개, 두께 0.12, 지름 2 기준)
"""

import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parents[2] / "Game/Assets/Art/FX/Meshes"
TAU = math.tau


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()


def export_obj(obj, name):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    obj.name = name
    obj.data.name = name
    if not obj.data.materials:
        obj.data.materials.append(bpy.data.materials.get("Body") or bpy.data.materials.new("Body"))
    bpy.ops.export_scene.fbx(
        filepath=str(OUT / (name + ".fbx")),
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE",
        bake_anim=False,
    )
    print("EXPORTED", name, len(obj.data.vertices), "verts", len(obj.data.polygons), "faces", flush=True)


def from_pydata(name, verts, faces, uvs=None, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    if uvs is not None:
        layer = mesh.uv_layers.new(name="UVMap")
        for f in mesh.polygons:
            for li in f.loop_indices:
                layer.data[li].uv = uvs[mesh.loops[li].vertex_index]
    for f in mesh.polygons:
        f.use_smooth = smooth
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def puff(name, seed):
    """둥근 덩이 여러 개 → 하나의 매끈한 뭉게구름 (시안 0.05s 불덩이 실루엣)"""
    clear()
    rnd = random.Random(seed)
    balls = [((0, 0, 0.62), 0.66)]
    n = 6
    a0 = rnd.uniform(0, TAU)
    for i in range(n):
        a = a0 + TAU * i / n + rnd.uniform(-0.25, 0.25)
        d = rnd.uniform(0.48, 0.62)
        balls.append(((math.cos(a) * d, math.sin(a) * d, rnd.uniform(0.38, 0.62)), rnd.uniform(0.36, 0.48)))
    for i in range(2):
        a = a0 + rnd.uniform(0, TAU)
        balls.append(((math.cos(a) * 0.22, math.sin(a) * 0.22, rnd.uniform(1.02, 1.14)), rnd.uniform(0.36, 0.44)))
    objs = []
    for (x, y, z), r in balls:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=r, location=(x, y, z))
        objs.append(bpy.context.active_object)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.data.remesh_voxel_size = 0.045
    bpy.ops.object.voxel_remesh()
    # 덩이 사이 골을 살짝 메워 만화처럼 통통하게
    sm = obj.modifiers.new("Smooth", "SMOOTH")
    sm.factor, sm.iterations = 0.6, 6
    dec = obj.modifiers.new("Dec", "DECIMATE")
    dec.ratio = 0.35
    bpy.ops.object.modifier_apply(modifier="Smooth")
    bpy.ops.object.modifier_apply(modifier="Dec")
    # 밑면 가운데 = 원점
    me = obj.data
    zmin = min(v.co.z for v in me.vertices)
    for v in me.vertices:
        v.co.z -= zmin
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = (math.atan2(c.y, c.x) / TAU + 0.5, c.z / 1.8)
    bm.to_mesh(me)
    bm.free()
    for f in me.polygons:
        f.use_smooth = True
    export_obj(obj, name)


def scorch():
    """바닥 그을음 (시안 0.00s): 가운데 얼룩 + 가는 금 갈래"""
    clear()
    rnd = random.Random(912)
    verts, faces = [(0, 0, 0)], []
    seg = 48
    ph = [rnd.uniform(0, TAU) for _ in range(3)]
    for j in range(seg):
        a = TAU * j / seg
        r = 0.42 * (1 + 0.16 * math.sin(3 * a + ph[0]) + 0.1 * math.sin(7 * a + ph[1]) + 0.06 * math.sin(13 * a + ph[2]))
        verts.append((r * math.cos(a), r * math.sin(a), 0))
    for j in range(seg):
        faces.append((0, 1 + j, 1 + (j + 1) % seg))
    n = 9
    for i in range(n):
        a = TAU * i / n + rnd.uniform(-0.22, 0.22)
        L = rnd.uniform(0.72, 1.0)
        w = rnd.uniform(0.05, 0.08)
        bend = rnd.uniform(-0.25, 0.25)
        # 3마디 꺾인 금 (밑동 넓고 끝 뾰족)
        pts = []
        for k, t in enumerate((0.3, 0.55, 0.78, 1.0)):
            aa = a + bend * (t - 0.3) * (1 if k % 2 else 0.6)
            r = t * L
            pts.append((math.cos(aa) * r, math.sin(aa) * r, aa))
        b = len(verts)
        for k, (x, y, aa) in enumerate(pts[:-1]):
            ww = w * (1 - k / 3.0)
            nx, ny = -math.sin(aa) * ww, math.cos(aa) * ww
            verts.append((x + nx, y + ny, 0.001))
            verts.append((x - nx, y - ny, 0.001))
        tip = len(verts)
        verts.append((pts[-1][0], pts[-1][1], 0.001))
        for k in range(2):
            p = b + k * 2
            faces.append((p, p + 1, p + 3, p + 2))
        faces.append((b + 4, b + 5, tip))
        # 곁가지 하나
        if rnd.random() < 0.6:
            mx, my, aa = pts[1]
            sa = aa + rnd.choice((-1, 1)) * rnd.uniform(0.5, 0.8)
            sl = rnd.uniform(0.16, 0.26)
            ww = w * 0.55
            nx, ny = -math.sin(sa) * ww, math.cos(sa) * ww
            s0 = len(verts)
            verts += [(mx + nx, my + ny, 0.0015), (mx - nx, my - ny, 0.0015), (mx + math.cos(sa) * sl, my + math.sin(sa) * sl, 0.0015)]
            faces.append((s0, s0 + 1, s0 + 2))
    uvs = [(x * 0.5 + 0.5, y * 0.5 + 0.5) for x, y, _ in verts]
    obj = from_pydata("fx_blast_scorch", verts, faces, uvs)
    me = obj.data
    for f in me.polygons:
        if f.normal.z < 0:
            f.flip()
    export_obj(obj, "fx_blast_scorch")


def gear_shard():
    """부러진 톱니 조각 (시안 0.15s 날아가는 황동 톱니 파편)"""
    clear()
    rin, rout, rtooth = 0.5, 0.78, 1.0
    span = math.radians(110)
    teeth = 3
    outline = []
    steps = teeth * 4
    for i in range(steps + 1):
        t = i / steps
        a = -span / 2 + span * t
        phase = (i % 4)
        r = rtooth if phase in (1, 2) else rout
        outline.append((math.cos(a) * r, math.sin(a) * r))
    # 부러진 끝 (들쭉날쭉)
    outline.append((math.cos(span / 2) * 0.66, math.sin(span / 2) * 0.66 + 0.04))
    for i in range(6, -1, -1):
        a = -span / 2 + span * i / 6
        outline.append((math.cos(a) * rin, math.sin(a) * rin))
    outline.append((math.cos(-span / 2) * 0.64, math.sin(-span / 2) * 0.64 - 0.05))
    h = 0.06
    verts = [(x, y, h) for x, y in outline] + [(x, y, -h) for x, y in outline]
    n = len(outline)
    bm = bmesh.new()
    vs = [bm.verts.new(v) for v in verts]
    bm.faces.new(vs[:n])
    bm.faces.new(list(reversed(vs[n:])))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((vs[i], vs[n + i], vs[n + j], vs[j]))
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    # 가운데로 옮김 (회전축 = 조각 가운데)
    cx = sum(v.co.x for v in bm.verts) / len(bm.verts)
    for v in bm.verts:
        v.co.x -= cx
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops:
            l[uv].uv = (l.vert.co.x * 0.5 + 0.5, l.vert.co.y * 0.5 + 0.5)
    me = bpy.data.meshes.new("fx_blast_gearshard")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("fx_blast_gearshard", me)
    bpy.context.collection.objects.link(obj)
    export_obj(obj, "fx_blast_gearshard")


puff("fx_blast_puff_0", 1209)
puff("fx_blast_puff_1", 4417)
scorch()
gear_shard()
print("DONE", flush=True)
