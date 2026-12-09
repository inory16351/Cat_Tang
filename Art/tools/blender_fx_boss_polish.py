"""보스 · 몹 투박한 이펙트 1~3번 메시 (2026-12-09, 시안 Art/tools/specs/fx_boss_polish_1209_concept.jpg).

실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_boss_polish.py
결과: Game/Assets/Art/FX/Meshes/fx_*.fbx → Unity FxMeshImporter.ImportSelected(...) → Resources/FX/Meshes/fx_*.asset

- fx_melt_puddle  반지름 1 바닥 판. 가장자리가 불규칙한 꽃잎 모양. UV: U = 평면 x, V = 0.5(가운데) → 1(가장자리)
                  → CatTang/StylizedVfx의 taperV가 가장자리만 깎아 모래처럼 흩어짐 (가운데는 안 깎임)
- fx_melt_gear    반쯤 잠긴 톱니 (지름 2, 두께 0.12, 축 = 위)
- fx_melt_hand    시계바늘 (길이 1, 축 끝 = 원점, +Z 방향)
- fx_floor_planar 같은 판, 평면 UV (불씨 장판의 갈라진 틈 층)
- fx_coal_chunk   각진 석탄 덩이 (지름 약 1). 재질 0 = 돌(검정) · 재질 1 = 불씨 균열(주황 발광)
"""

import math
import random
from pathlib import Path

import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parents[2] / "Game/Assets/Art/FX/Meshes"
TAU = math.tau


def export(name, vertices, faces, uvs=None, materials=None, face_mats=None, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    if uvs is not None:
        layer = mesh.uv_layers.new(name="UVMap")
        for face in mesh.polygons:
            for loop in face.loop_indices:
                layer.data[loop].uv = uvs[mesh.loops[loop].vertex_index]
    for m in materials or ["Body"]:
        mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
        mesh.materials.append(mat)
    if face_mats:
        for face, mi in zip(mesh.polygons, face_mats):
            face.material_index = mi
    for face in mesh.polygons:
        face.use_smooth = smooth
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="OBJECT")
    # 법선 바깥으로
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    if any(not e.is_boundary for e in bm.edges) and all(e.is_manifold for e in bm.edges):
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
    bm.free()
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
    print("EXPORTED", name, len(vertices), "verts", len(faces), "faces", flush=True)


def puddle():
    """꽃잎처럼 불규칙한 웅덩이 판. 반지름 평균 ≈ 0.97 (판정 원과 거의 같게), 최대 1.0"""
    seg, rings = 120, 12
    rnd = random.Random(1209)
    ph = [rnd.uniform(0, TAU) for _ in range(4)]

    def edge(a):
        r = 1 + .075 * math.sin(3 * a + ph[0]) + .05 * math.sin(5 * a + ph[1]) + .03 * math.sin(9 * a + ph[2]) + .015 * math.sin(17 * a + ph[3])
        return r

    peak = max(edge(TAU * i / 720) for i in range(720))
    verts, uvs, faces = [(0, 0, 0)], [(0.5, 0.5)], []
    for k in range(1, rings + 1):
        t = k / rings
        for j in range(seg):
            a = TAU * j / seg
            r = t * edge(a) / peak
            x, y = r * math.cos(a), r * math.sin(a)
            # 가운데가 살짝 볼록 (녹은 금이 고인 두께) — 바닥 위 0~0.03
            verts.append((x, y, .03 * (1 - t * t)))
            uvs.append((x * .5 + .5, .5 + .5 * t))
    for j in range(seg):
        faces.append((0, 1 + j, 1 + (j + 1) % seg))
    for k in range(rings - 1):
        b0, b1 = 1 + k * seg, 1 + (k + 1) * seg
        for j in range(seg):
            j1 = (j + 1) % seg
            faces.append((b0 + j, b1 + j, b1 + j1, b0 + j1))
    export("fx_melt_puddle", verts, faces, uvs, smooth=True)
    # 같은 판, 평면 UV (U = x, V = y): 보로노이 금이 동심원 대신 고르게 갈라진 틈으로 보이게 (불씨 장판 이음매)
    flat = [(x * .5 + .5, y * .5 + .5) for x, y, _ in verts]
    export("fx_floor_planar", verts, faces, flat, smooth=True)


def prism(outline, depth, name, materials=None, face_mats_fn=None):
    """평면 윤곽(xy, 반시계)을 두께만큼 세운 닫힌 기둥. 축 = 위(z)"""
    n = len(outline)
    verts = [(x, y, -depth / 2) for x, y in outline] + [(x, y, depth / 2) for x, y in outline]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces += [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
    uvs = [(x * .5 + .5, y * .5 + .5) for x, y, _ in verts]
    export(name, verts, faces, uvs, materials)


def gear():
    teeth, root, tip, hole = 10, .78, 1.0, .34
    half = math.pi / teeth * .5
    outer = []
    for j in range(teeth):
        a = TAU * j / teeth
        for r, d in ((root, -half * 1.15), (tip, -half * .7), (tip, half * .7), (root, half * 1.15)):
            outer.append((r * math.cos(a + d), r * math.sin(a + d)))
    # 가운데 구멍 대신 바퀴살 3개 사이 창 — 닫힌 메시로 두려고 구멍 없는 판 + 가운데 허브 돌기
    n = len(outer)
    depth = .12
    verts = [(x, y, -depth / 2) for x, y in outer] + [(x, y, depth / 2) for x, y in outer]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces += [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
    # 허브 돌기 (위로 0.08)
    hub = 16
    base = len(verts)
    for z in (depth / 2, depth / 2 + .08):
        for j in range(hub):
            a = TAU * j / hub
            verts.append((hole * math.cos(a), hole * math.sin(a), z))
    faces.append(tuple(range(base + hub, base + 2 * hub)))
    faces += [(base + j, base + (j + 1) % hub, base + hub + (j + 1) % hub, base + hub + j) for j in range(hub)]
    uvs = [(x * .5 + .5, y * .5 + .5) for x, y, _ in verts]
    export("fx_melt_gear", verts, faces, uvs)


def hand():
    # 시계바늘: 축 고리 → 가는 대 → 스페이드 끝. +Y = 바늘 끝 (Unity에선 +Z로 감)
    pts = [(.0, -.12), (.08, -.1), (.1, -.02), (.035, .08), (.035, .62), (.11, .72), (.06, .86), (0, 1.0),
           (-.06, .86), (-.11, .72), (-.035, .62), (-.035, .08), (-.1, -.02), (-.08, -.1)]
    outline = pts                      # 반시계 (오른쪽 위로 → 끝 → 왼쪽 아래로)
    n = len(outline)
    depth = .05
    verts = [(x, y, -depth / 2) for x, y in outline] + [(x, y, depth / 2) for x, y in outline]
    # 오목한 윤곽이라 뚜껑을 가운데 점 부채로
    c0, c1 = len(verts), len(verts) + 1
    verts += [(0, .4, -depth / 2), (0, .4, depth / 2)]
    faces = [(c0, (j + 1) % n, j) for j in range(n)] + [(c1, n + j, n + (j + 1) % n) for j in range(n)]
    faces += [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
    uvs = [(x + .5, y) for x, y, _ in verts]
    export("fx_melt_hand", verts, faces, uvs)


def coal():
    """각진 석탄: 정이십면체를 두 번 나눠 꼭짓점을 흔든 덩이. 두 평면 근처 면 = 불씨 균열(재질 1)"""
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=.5)
    ob = bpy.context.object
    me = ob.data
    rnd = random.Random(77)
    for v in me.vertices:
        d = v.co.normalized()
        s = .78 + .3 * rnd.random() + .12 * (abs(d.x) > .6)
        v.co = Vector((d.x * s * .5 * 1.12, d.y * s * .5 * .95, d.z * s * .5 * .88))
    verts = [tuple(v.co) for v in me.vertices]
    faces = [tuple(p.vertices) for p in me.polygons]
    planes = [Vector((.3, .2, 1)).normalized(), Vector((1, -.4, .25)).normalized(), Vector((-.2, 1, -.5)).normalized()]
    fm = []
    for p in me.polygons:
        c = p.center
        ember = any(abs(c.dot(n)) < .045 for n in planes)
        fm.append(1 if ember else 0)
    bpy.data.objects.remove(ob)
    uvs = [(x + .5, y + .5) for x, y, _ in verts]
    export("fx_coal_chunk", verts, faces, uvs, materials=["Rock", "Ember"], face_mats=fm)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT.mkdir(parents=True, exist_ok=True)
    puddle()
    gear()
    hand()
    coal()
    print("DONE", flush=True)


main()
