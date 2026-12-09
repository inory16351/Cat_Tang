"""추가 이펙트 점검 → '전부 진행' (2026-12-09, 시안 Art/tools/specs/fx_polish2_1209_concept.jpg)

실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_kit_polish2.py
결과 (재질 = 회색 역할 이름 → Unity 빌더가 장 팔레트 색을 입힘):
- Art/Characters/Ch3/Kit_Ch3_FloorClock.fbx      시안 1: 금 세공 테 + 장미금 상감 + 산호 법랑 + 상아 눈금 띠 + 청록 유약 + 거울 판 + 12시 루비 (반지름 1, 바닥 = z 0)
- Art/Characters/Ch3/Kit_Ch3_FloorClockHand.fbx  시안 1: 초승달 꼬리 금 바늘 (축 = 원점, 바늘 끝 = +Y 0.86)
- Art/Characters/Ch3/Kit_Ch3_MemoryOrb.fbx       시안 6: 장미금 새장 속 분홍 유리 구슬 (바닥 = z 0, 높이 ≈ 1.0)
- Art/Characters/Ch2/Kit_Ch2_SignalLantern.fbx   시안 2: 녹슨 철 몸통 + 놋쇠 창살 · 손잡이 + 큰 렌즈 (렌즈 = 따로 'Lens' 물체, 코드가 노랑 → 빨강 칠함)
- Game/Assets/Art/FX/Meshes/fx_ornate_hand.fbx   시안 3: 정지 구역 바닥 바늘 (축 = 원점, 끝 = +Y 1)
- Game/Assets/Art/FX/Meshes/fx_dial_ring.fbx     시안 3 · 5: 눈금 고리 + 네 방향 다이아 (반지름 1, 평면 UV)
12시 · 앞 = 블렌더 +Y
"""

import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
CH2 = ROOT / "Game/Assets/Art/Characters/Ch2"
CH3 = ROOT / "Game/Assets/Art/Characters/Ch3"
FX = ROOT / "Game/Assets/Art/FX/Meshes"
TAU = math.tau
MATS = {}
PARTS = []


def clear():
    PARTS.clear()
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)


def mat(role):
    if role not in MATS:
        m = bpy.data.materials.new(role)
        m.diffuse_color = (.5, .5, .5, 1)
        MATS[role] = m
    return MATS[role]


def mesh(label, verts, faces, role):
    data = bpy.data.meshes.new(label)
    data.from_pydata(verts, [], faces)
    data.update()
    obj = bpy.data.objects.new(label, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(mat(role))
    PARTS.append(obj)
    return obj


def place(obj, loc=(0, 0, 0), rot=(0, 0, 0)):
    obj.data.transform(Matrix.Translation(Vector(loc)) @ Euler(rot).to_matrix().to_4x4())
    return obj


def box(label, loc, size, role, rot=(0, 0, 0)):
    x, y, z = (v / 2 for v in size)
    v = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return place(mesh(label, v, f, role), loc, rot)


def cylinder(label, loc, radius, depth, role, n=20, rot=(0, 0, 0)):
    v = [(radius * math.cos(TAU * j / n), radius * math.sin(TAU * j / n), z) for z in (-depth / 2, depth / 2) for j in range(n)]
    f = [tuple(reversed(range(n))), tuple(range(n, 2 * n))] + [(j, (j + 1) % n, (j + 1) % n + n, j + n) for j in range(n)]
    return place(mesh(label, v, f, role), loc, rot)


def lathe(label, profile, role, n=32, loc=(0, 0, 0), rot=(0, 0, 0)):
    """닫힌 단면(r, z) 회전체"""
    m = len(profile)
    v = [(r * math.cos(TAU * j / n), r * math.sin(TAU * j / n), z) for r, z in profile for j in range(n)]
    f = [(k * n + j, k * n + (j + 1) % n, ((k + 1) % m) * n + (j + 1) % n, ((k + 1) % m) * n + j) for k in range(m) for j in range(n)]
    return place(mesh(label, v, f, role), loc, rot)


def ring(label, r_in, r_out, z0, z1, role, n=48, loc=(0, 0, 0), rot=(0, 0, 0)):
    return lathe(label, [(r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1)], role, n, loc, rot)


def solid_lathe(label, profile, role, n=32, loc=(0, 0, 0), rot=(0, 0, 0)):
    """축 위에서 시작 · 끝나는 열린 단면(r, z) → 위아래 꼭지를 한 점으로 닫음"""
    v, f = [], []
    rows = []
    for r, z in profile:
        if r < 1e-6:
            rows.append([len(v)]); v.append((0, 0, z))
        else:
            rows.append(list(range(len(v), len(v) + n)))
            v += [(r * math.cos(TAU * j / n), r * math.sin(TAU * j / n), z) for j in range(n)]
    for a, b in zip(rows, rows[1:]):
        for j in range(n):
            if len(a) == 1:
                f.append((a[0], b[(j + 1) % n], b[j]))
            elif len(b) == 1:
                f.append((a[j], a[(j + 1) % n], b[0]))
            else:
                f.append((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
    return place(mesh(label, v, f, role), loc, rot)


def prism(label, outline, z0, z1, role, loc=(0, 0, 0), rot=(0, 0, 0)):
    """평면 다각형(xy, 반시계) → z0~z1 두께"""
    n = len(outline)
    v = [(x, y, z0) for x, y in outline] + [(x, y, z1) for x, y in outline]
    f = [tuple(reversed(range(n))), tuple(range(n, 2 * n))] + [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)]
    obj = mesh(label, v, f, role)
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data); bm.free()
    return place(obj, loc, rot)


def diamond(label, at, size, z0, z1, role, angle=0.0, stretch=1.0):
    s = size / 2
    pts = [(0, s * stretch), (-s, 0), (0, -s * stretch), (s, 0)]
    ca, sa = math.cos(angle), math.sin(angle)
    pts = [(x * ca - y * sa + at[0], x * sa + y * ca + at[1]) for x, y in pts]
    return prism(label, pts, z0, z1, role)


def join(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name; obj.data.name = name + "_Mesh"
    bm = bmesh.new(); bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data); bm.free()
    for p in obj.data.polygons:
        p.use_smooth = False
    return obj


def export(path, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True, object_types={"MESH"},
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    lo = [min(v.co[i] for o in objs for v in o.data.vertices) for i in range(3)]
    hi = [max(v.co[i] for o in objs for v in o.data.vertices) for i in range(3)]
    tris = 0
    for o in objs:
        o.data.calc_loop_triangles(); tris += len(o.data.loop_triangles)
    print("EXPORTED", path.name, tris, "tris  min", [round(x, 3) for x in lo], "max", [round(x, 3) for x in hi],
          "mats", sorted({m.name for o in objs for m in o.data.materials}), flush=True)


# ---------------------------------------------------------------- 3장 바닥 시계
def floor_clock():
    clear()
    ring("Mirror face", 0.0, 0.62, 0.0, 0.03, "mirror", 64)
    ring("Teal glaze band", 0.62, 0.72, 0.0, 0.042, "glaze_teal", 64)
    ring("Ivory numeral band", 0.72, 0.9, 0.0, 0.048, "ivory", 64)
    ring("Gold inner lip", 0.7, 0.735, 0.042, 0.062, "gold", 64)
    for i in range(12):
        a = TAU * i / 12
        x, y = math.sin(a) * 0.81, math.cos(a) * 0.81
        if i == 0:
            diamond("Ruby twelve", (x, y), 0.15, 0.048, 0.085, "gem_rose", stretch=1.25)
            diamond("Ruby gold setting", (x, y), 0.2, 0.046, 0.06, "gold", stretch=1.25)
        else:
            big = i % 3 == 0
            w, h = (0.05, 0.13) if big else (0.03, 0.09)
            box("Tick", (x, y, 0.056), (w, h, 0.016), "boss_slate", rot=(0, 0, -a))
    ring("Coral enamel band", 0.9, 1.0, 0.0, 0.055, "coral", 64)
    ring("Gold outer rim", 0.9, 0.945, 0.0, 0.075, "gold", 64)
    ring("Rose gold inlay", 0.955, 0.985, 0.055, 0.068, "rose_gold", 64)
    ring("Gold outer lip", 0.985, 1.03, 0.0, 0.07, "gold", 64)
    # 바깥 세공: 꽃잎 모양 금 덩굴 16 + 네 방향 큰 다이아(루비) + 대각 작은 다이아(호박)
    for i in range(16):
        a = TAU * (i + 0.5) / 16
        cylinder("Filigree scallop", (math.sin(a) * 1.03, math.cos(a) * 1.03, 0.03), 0.075, 0.06, "gold", n=12)
        cylinder("Scallop pearl", (math.sin(a) * 1.07, math.cos(a) * 1.07, 0.065), 0.025, 0.02, "ivory", n=8)
    for i in range(4):
        a = TAU * i / 4
        c = (math.sin(a) * 1.1, math.cos(a) * 1.1)
        diamond("Cardinal gold point", c, 0.3, 0.0, 0.06, "gold", angle=-a, stretch=1.5)
        diamond("Cardinal ruby", c, 0.14, 0.06, 0.09, "gem_rose", angle=-a, stretch=1.4)
        b = a + TAU / 8
        c2 = (math.sin(b) * 1.08, math.cos(b) * 1.08)
        diamond("Diagonal gold point", c2, 0.18, 0.0, 0.055, "gold", angle=-b, stretch=1.4)
        diamond("Diagonal amber", c2, 0.08, 0.055, 0.075, "gem_amber", angle=-b, stretch=1.3)
    obj = join("FloorClock", list(PARTS))
    export(CH3 / "Kit_Ch3_FloorClock.fbx", [obj])


def hand_outline(length=0.86, tail=0.26, width=0.075):
    """창끝 바늘 + 가운데 다이아 구멍 대신 굵은 마디 (반시계 다각형, +Y = 끝)"""
    w = width
    return [(0, length), (-w * 0.55, length - 0.16), (-w * 0.25, length - 0.2), (-w * 0.32, 0.62), (-w * 1.15, 0.5),
            (-w * 0.32, 0.38), (-w * 0.45, 0.06), (-w * 0.45, -tail * 0.4), (w * 0.45, -tail * 0.4), (w * 0.45, 0.06),
            (w * 0.32, 0.38), (w * 1.15, 0.5), (w * 0.32, 0.62), (w * 0.25, length - 0.2), (w * 0.55, length - 0.16)]


def crescent(r=0.13, thick=0.045, cy=-0.3, n=16):
    """아래(−Y)로 열린 초승달 꼬리, 240° 호 (반시계)"""
    angs = [-math.pi / 6 + (4 * math.pi / 3) * k / n for k in range(n + 1)]
    outer = [(math.cos(a) * r, cy + math.sin(a) * r) for a in angs]
    inner = [(math.cos(a) * (r - thick), cy + 0.015 + math.sin(a) * (r - thick)) for a in angs]
    return outer + list(reversed(inner))


def floor_clock_hand():
    clear()
    prism("Gold hand blade", hand_outline(), 0.0, 0.03, "gold")
    prism("Rose gold blade spine", [(x * 0.45, y) for x, y in hand_outline(0.8, 0.1)], 0.03, 0.04, "rose_gold")
    diamond("Ruby knot", (0, 0.5), 0.1, 0.03, 0.055, "gem_rose", stretch=1.4)
    prism("Gold crescent tail", crescent(), 0.0, 0.03, "gold_dark")
    cylinder("Gold hub", (0, 0, 0.025), 0.085, 0.05, "gold", n=20)
    cylinder("Amber hub cap", (0, 0, 0.06), 0.045, 0.03, "gem_amber", n=16)
    obj = join("FloorClockHand", list(PARTS))
    export(CH3 / "Kit_Ch3_FloorClockHand.fbx", [obj])


# ---------------------------------------------------------------- 3장 기억 구슬
def memory_orb():
    clear()
    cz = 0.52
    prof = [(0, cz - 0.3)] + [(math.sin(t) * 0.3, cz - math.cos(t) * 0.3) for t in [math.pi * k / 12 for k in range(1, 12)]] + [(0, cz + 0.3)]
    solid_lathe("Pink memory glass", prof, "crystal_rose", n=28)
    for k in range(4):   # 세로 새장 살 4개 (고리를 세워 돌림)
        ring("Rose gold cage rib", 0.315, 0.345, -0.02, 0.02, "rose_gold", n=36, loc=(0, 0, cz), rot=(math.pi / 2, 0, TAU * k / 8))
    ring("Gold equator band", 0.3, 0.34, cz - 0.03, cz + 0.03, "gold", n=36)
    solid_lathe("Gold crown", [(0, cz + 0.27), (0.15, cz + 0.28), (0.11, cz + 0.36), (0.05, cz + 0.42), (0, cz + 0.47)], "gold", n=16)
    diamond("Crown ruby front", (0, -0.12), 0.09, cz + 0.32, cz + 0.36, "gem_rose", stretch=1.3)
    solid_lathe("Ruby finial", [(0, cz + 0.45), (0.05, cz + 0.5), (0, cz + 0.58)], "gem_rose", n=8)
    solid_lathe("Gold base cup", [(0, cz - 0.38), (0.13, cz - 0.33), (0.16, cz - 0.27), (0, cz - 0.27)], "gold", n=16)
    solid_lathe("Ruby drop", [(0, 0.0), (0.06, 0.08), (0.04, 0.12), (0, cz - 0.37)], "gem_rose", n=8)
    obj = join("MemoryOrb", list(PARTS))
    export(CH3 / "Kit_Ch3_MemoryOrb.fbx", [obj])


# ---------------------------------------------------------------- 2장 신호등
def signal_lantern():
    clear()
    solid_lathe("Soot base", [(0, 0.0), (0.21, 0.0), (0.23, 0.04), (0.2, 0.06), (0, 0.06)], "soot", n=24)
    lathe("Iron body", [(0.17, 0.06), (0.2, 0.06), (0.2, 0.44), (0.17, 0.44)], "iron", n=24)
    ring("Brass lower band", 0.195, 0.225, 0.06, 0.1, "brass", n=24)
    ring("Brass upper band", 0.195, 0.225, 0.4, 0.44, "brass", n=24)
    for j in range(8):
        a = TAU * (j + 0.5) / 8
        if math.sin(a) > 0.85:
            continue   # 앞(+Y) 렌즈 자리는 비움
        box("Brass cage bar", (math.cos(a) * 0.215, math.sin(a) * 0.215, 0.25), (0.035, 0.035, 0.34), "brass", rot=(0, 0, a))
    solid_lathe("Iron hood", [(0, 0.44), (0.22, 0.44), (0.16, 0.52), (0.07, 0.56), (0, 0.57)], "iron_dark", n=24)
    solid_lathe("Chimney", [(0, 0.55), (0.05, 0.55), (0.05, 0.6), (0.07, 0.62), (0, 0.63)], "rust", n=12)
    ring("Brass handle", 0.13, 0.16, -0.017, 0.017, "brass", n=24, loc=(0, 0, 0.6), rot=(0, math.pi / 2, 0))
    for j in range(6):
        a = TAU * j / 6
        cylinder("Rivet", (math.cos(a) * 0.226, math.sin(a) * 0.226, 0.08), 0.016, 0.02, "brass", n=6, rot=(0, math.pi / 2, a))
    # 앞 렌즈 테 · 십자 살 (몸통 쪽)
    ring("Brass lens bezel", 0.12, 0.155, -0.03, 0.03, "brass", n=28, loc=(0, 0.2, 0.25), rot=(math.pi / 2, 0, 0))
    box("Lens cross bar", (0, 0.24, 0.25), (0.24, 0.018, 0.022), "iron_dark")
    box("Lens cross bar", (0, 0.24, 0.25), (0.022, 0.018, 0.24), "iron_dark")
    body = join("Body", list(PARTS))
    PARTS.clear()
    solid_lathe("Glass lens", [(0, -0.03), (0.125, -0.02), (0.125, 0.0), (0.09, 0.03), (0, 0.04)], "signal_amber", n=24,
                loc=(0, 0.2, 0.25), rot=(-math.pi / 2, 0, 0))
    lens = join("Lens", list(PARTS))
    export(CH2 / "Kit_Ch2_SignalLantern.fbx", [body, lens])


# ---------------------------------------------------------------- 정지 구역 · 낙하 눈금 (FX 메시)
def fx_export(name, obj, planar=True):
    if planar:
        me = obj.data
        uv = me.uv_layers.new(name="UVMap")
        for p in me.polygons:
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                uv.data[li].uv = (co.x * 0.5 + 0.5, co.y * 0.5 + 0.5)
    export(FX / (name + ".fbx"), [obj])


def fx_ornate_hand():
    clear()
    prism("Hand", [(x / 0.86, y / 0.86) for x, y in hand_outline()], 0.0, 0.03, "Body")
    prism("Tail", [(x / 0.86, y / 0.86) for x, y in crescent()], 0.0, 0.03, "Body")
    cylinder("Hub", (0, 0, 0.02), 0.1, 0.04, "Body", n=16)
    fx_export("fx_ornate_hand", join("fx_ornate_hand", list(PARTS)))


def fx_dial_ring():
    clear()
    ring("Rim", 0.93, 1.0, 0.0, 0.01, "Body", 72)
    for i in range(12):
        a = TAU * i / 12
        big = i % 3 == 0
        w, h = (0.045, 0.16) if big else (0.025, 0.1)
        box("Tick", (math.sin(a) * (0.84 if big else 0.86), math.cos(a) * (0.84 if big else 0.86), 0.005), (w, h, 0.01), "Body", rot=(0, 0, -a))
    for i in range(4):
        a = TAU * i / 4
        diamond("Point", (math.sin(a) * 1.04, math.cos(a) * 1.04), 0.16, 0.0, 0.01, "Body", angle=-a, stretch=1.7)
    fx_export("fx_dial_ring", join("fx_dial_ring", list(PARTS)))


floor_clock()
floor_clock_hand()
memory_orb()
signal_lantern()
fx_ornate_hand()
fx_dial_ring()
print("DONE", flush=True)
