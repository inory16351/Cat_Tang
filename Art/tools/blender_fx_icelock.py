# 1~5단계 가둠 얼음 우리 3D (2026-11-30 사용자: "얼음에 가두는 효과도 이미지 없이 블렌더 효과로만" · "이미지랑 같이 붙이니까 이상함"
#   · "둥글게 몬스터를 둘러싸는 형태로, 몬스터가 중앙에 위치하게")
#   전엔 각진 얼음 상자(fx_ice_block) + Codex 그림판(cx_ice_lock) + 머리 위 푸른 시계 고리 판을 겹쳤음 → 그림 없이 블렌더 수정만
# 실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_icelock.py
# 결과: Game/Assets/Resources/FX/IceLock/fx_icelock_{0,1,2}.fbx — 반지름 0.5 · 높이 1 기준 (Unity가 가로는 몸 폭, 세로는 몸 높이로 키움)
#   2026-11-30 사용자: "얼음 한 덩어리에 속박당하는 느낌으로, 이펙트가 너무 큼" → 둥근 수정 우리(make_cage, 안 씀) 대신
#   몸에 꼭 맞는 각진 얼음 덩어리 하나(c_0000_00, 반지름 0.42) + 표면에서 비죽 나온 작은 결정 몇 개 + 발밑 작은 서리판
#   조각 이름 c_<지연ms>_<번호> = 밑동에서부터 차례로 자람 (IceBloom과 같은 규칙), frost = 바닥 서리판
#   재질 칸 3개: Ice = 수정 옆면, IceTip = 끝 · 윗면(밝게), Frost = 바닥 서리판
import bpy, bmesh, math, random
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Game/Assets/Resources/FX/IceLock"
PREVIEW = ROOT / "Art/tools/specs/blender_fx_icelock_preview.png"
TAU = math.tau
R = 0.5            # 우리 반지름 (몸 폭의 절반 = 1)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, rgb):
    m = bpy.data.materials.new(name); m.diffuse_color = (*rgb, 1); return m


def blade(bm, base, up, length, r, flat, rng, side_mat, tip_mat, out):
    """육각 수정: base에서 up 방향으로 length, 가운데쯤 가장 굵고 끝이 뾰족. out = 납작한 쪽 기준(바깥)"""
    up = up.normalized()
    side = up.cross(out).normalized() if abs(up.dot(out)) < 0.95 else Vector((1, 0, 0))
    fwd = up.cross(side).normalized()
    twist = rng.uniform(0, TAU)

    def ring(h, rr):
        pts = []
        for k in range(6):
            a = TAU * k / 6 + twist
            pts.append(bm.verts.new(base + up * h + side * math.cos(a) * rr * rng.uniform(0.88, 1.08) + fwd * math.sin(a) * rr * flat * rng.uniform(0.88, 1.08)))
        return pts
    rings = [ring(-0.05, r * 0.75), ring(length * 0.4, r), ring(length * 0.76, r * 0.7)]
    tip = bm.verts.new(base + up * length)
    f = bm.faces.new(list(reversed(rings[0]))); f.material_index = side_mat
    for A, B in zip(rings, rings[1:]):
        for k in range(6):
            l = (k + 1) % 6
            f = bm.faces.new((A[k], A[l], B[l], B[k])); f.material_index = side_mat
    for k in range(6):
        f = bm.faces.new((rings[-1][k], rings[-1][(k + 1) % 6], tip)); f.material_index = tip_mat


def frost(bm, rng, mat_i):
    """바닥 둥근 서리판 (가장자리만 살짝 들쭉날쭉) — 우리보다 조금 넓게"""
    c = bm.verts.new((0, 0, 0.012))
    ring = []
    n = 40
    for i in range(n):
        a = i / n * TAU
        r = R * (1.28 + 0.1 * math.sin(a * 7 + rng.uniform(0, 1)) + rng.uniform(-0.04, 0.04))
        ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, 0.012)))
    for i in range(n):
        f = bm.faces.new((c, ring[i], ring[(i + 1) % n])); f.material_index = mat_i


def piece(root, name, mats, build, at):
    me = bpy.data.meshes.new(name)
    for m in mats: me.materials.append(m)
    bm = bmesh.new()
    build(bm)
    bmesh.ops.translate(bm, verts=bm.verts, vec=-at)
    bm.normal_update(); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = at
    ob.parent = root
    return ob


def mass(bm, rng, rx, h, side_mat, tip_mat):
    """얼음 한 덩어리: 몸을 감싸는 타원체 둘레 점들의 볼록 껍질(각진 결정면) — 바닥은 평평하게"""
    pts = []
    for i in range(46):
        u = rng.uniform(0, TAU)
        v = rng.uniform(-0.15, 1.0)                        # 아래쪽은 덜 (바닥 평평)
        z = h * 0.5 + h * 0.5 * v
        s = math.sqrt(max(0.0, 1 - v * v)) * 0.75 + 0.25
        r = rx * s * rng.uniform(0.86, 1.08)
        pts.append(Vector((math.cos(u) * r, math.sin(u) * r, max(0.0, z))))
    for i in range(10):                                   # 바닥 테두리 (평평하게 앉게)
        u = i / 10 * TAU + rng.uniform(-0.1, 0.1)
        pts.append(Vector((math.cos(u) * rx * rng.uniform(0.82, 0.95), math.sin(u) * rx * rng.uniform(0.82, 0.95), 0.0)))
    pts.append(Vector((rng.uniform(-0.04, 0.04), rng.uniform(-0.04, 0.04), h * rng.uniform(1.0, 1.06))))
    vs = [bm.verts.new(p) for p in pts]
    bmesh.ops.convex_hull(bm, input=vs)
    for f in list(bm.faces):
        f.normal_update()
        f.material_index = tip_mat if f.normal.z > 0.55 else side_mat
    for v in [v for v in bm.verts if not v.link_faces]:
        bm.verts.remove(v)


def make(k):
    """얼음 한 덩어리에 갇힘 (2026-11-30 사용자: '얼음 한 덩어리에 속박당하는 느낌으로, 이펙트가 너무 큼')
    몸에 꼭 맞는 각진 얼음 덩어리 하나(반지름 0.42 · 높이 1) + 표면에서 비죽 나온 작은 결정 몇 개 + 발밑 작은 서리판"""
    rng = random.Random(9100 + k * 37)
    root = bpy.data.objects.new(f"fx_icelock_{k}", None)
    bpy.context.scene.collection.objects.link(root)
    mats = [mat(name, rgb) for name, rgb in (("Ice", (0.55, 0.78, 0.98)), ("IceTip", (0.9, 0.97, 1.0)), ("Frost", (0.6, 0.9, 1.0)))]
    piece(root, "frost", mats, lambda bm: frost_small(bm, rng, 2), Vector((0, 0, 0)))
    piece(root, "c_0000_00", mats, lambda bm: mass(bm, rng, 0.42, 1.0, 0, 1), Vector((0, 0, 0)))
    idx = [1]

    def add(delay, build, at):
        piece(root, f"c_{int(delay * 1000):04d}_{idx[0]:02d}", mats, build, at); idx[0] += 1
    # 덩어리 표면에서 비죽 나온 작은 결정 (짧게, 바깥으로 30~60°) — 덩어리가 다 언 뒤 톡톡 (0.08 ~ 0.16초)
    for i in range(rng.randint(5, 7)):
        a = rng.uniform(0, TAU); zf = rng.uniform(0.15, 0.85)
        out = Vector((math.cos(a), math.sin(a), 0))
        base = out * 0.36 * (1 - abs(zf - 0.5) * 0.6) + Vector((0, 0, zf))
        lean = math.radians(rng.uniform(30, 60))
        up = Vector((0, 0, math.cos(lean))) + out * math.sin(lean)
        L = rng.uniform(0.12, 0.2); rr = rng.uniform(0.035, 0.05)
        add(0.08 + i * 0.015, lambda bm, base=base, up=up, L=L, rr=rr, out=out: blade(bm, base, up, L, rr, 0.8, rng, 0, 1, out), base)
    return root


def frost_small(bm, rng, mat_i):
    """발밑 작은 서리판 (덩어리보다 조금만 넓게)"""
    c = bm.verts.new((0, 0, 0.012))
    ring = []
    n = 28
    for i in range(n):
        a = i / n * TAU
        r = 0.42 * (1.25 + 0.12 * math.sin(a * 5 + rng.uniform(0, 1)) + rng.uniform(-0.05, 0.05))
        ring.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, 0.012)))
    for i in range(n):
        f = bm.faces.new((c, ring[i], ring[(i + 1) % n])); f.material_index = mat_i


def make_cage(k):
    rng = random.Random(7300 + k * 61)
    root = bpy.data.objects.new(f"fx_icecage_{k}", None)      # (안 씀 — 2026-11-30 둥근 우리 → 한 덩어리로 바뀜, 참고용으로 남김)
    bpy.context.scene.collection.objects.link(root)
    mats = [mat(name, rgb) for name, rgb in (("Ice", (0.55, 0.78, 0.98)), ("IceTip", (0.9, 0.97, 1.0)), ("Frost", (0.6, 0.9, 1.0)))]
    piece(root, "frost", mats, lambda bm: frost(bm, rng, 2), Vector((0, 0, 0)))
    idx = [0]
    a0 = rng.uniform(0, TAU)

    def add(delay, build, at):
        piece(root, f"c_{int(delay * 1000):04d}_{idx[0]:02d}", mats, build, at); idx[0] += 1

    def frac(a):
        return ((a - a0) % TAU) / TAU
    # 1) 둘레 기둥: 반지름 R 원 위에 곧게(안으로 4~10°) 선 굵은 수정 11~13개가 몸을 둥글게 두름 — 빙글 돌며 (0 ~ 0.12초)
    n = rng.randint(11, 13)
    for i in range(n):
        a = a0 + i / n * TAU + rng.uniform(-0.06, 0.06)
        out = Vector((math.cos(a), math.sin(a), 0)); base = out * R * rng.uniform(0.92, 1.0)
        lean = math.radians(rng.uniform(4, 10))
        up = Vector((0, 0, math.cos(lean))) - out * math.sin(lean)
        L = rng.uniform(0.74, 0.92); rr = rng.uniform(0.085, 0.11)
        add(frac(a) * 0.12, lambda bm, base=base, up=up, L=L, rr=rr, out=out: blade(bm, base, up, L, rr, 0.8, rng, 0, 1, out), base)
    # 2) 바깥 받침: 둘레 바깥에 짧고 바깥으로 벌어진(25~40°) 수정 — 우리 밑동을 둥글게 감쌈 (0.04 ~ 0.16초)
    m = rng.randint(9, 11)
    for i in range(m):
        a = a0 + (i + 0.5) / m * TAU + rng.uniform(-0.1, 0.1)
        out = Vector((math.cos(a), math.sin(a), 0)); base = out * R * 1.05
        lean = math.radians(rng.uniform(25, 40))
        up = Vector((0, 0, math.cos(lean))) + out * math.sin(lean)
        L = rng.uniform(0.3, 0.42); rr = rng.uniform(0.06, 0.08)
        add(0.04 + frac(a) * 0.12, lambda bm, base=base, up=up, L=L, rr=rr, out=out: blade(bm, base, up, L, rr, 0.75, rng, 0, 1, out), base)
    # 3) 지붕: 기둥 위(높이 0.6~0.72)에서 안으로 크게 기운(48~62°) 수정이 가운데로 모여 둥근 돔을 닫음 (0.12 ~ 0.26초)
    t = rng.randint(7, 8)
    for i in range(t):
        a = a0 + (i + 0.25) / t * TAU + rng.uniform(-0.12, 0.12)
        out = Vector((math.cos(a), math.sin(a), 0)); base = out * R * 0.86 + Vector((0, 0, rng.uniform(0.6, 0.72)))
        lean = math.radians(rng.uniform(48, 62))
        up = Vector((0, 0, math.cos(lean))) - out * math.sin(lean)
        L = rng.uniform(0.42, 0.52); rr = rng.uniform(0.07, 0.09)
        add(0.12 + frac(a) * 0.14, lambda bm, base=base, up=up, L=L, rr=rr, out=out: blade(bm, base, up, L, rr, 0.7, rng, 0, 1, out), base)
    # 4) 꼭대기 심: 가운데 위로 짧게 솟은 수정 하나 (돔의 꼭지) — 마지막 (0.28초)
    top = Vector((0, 0, 0.9))
    add(0.28, lambda bm: blade(bm, top, Vector((0, 0, 1)), rng.uniform(0.16, 0.22), 0.07, 0.9, rng, 0, 1, Vector((1, 0, 0))), top)
    return root


def export(ob):
    OUT.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    for c in ob.children: c.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT / (ob.name + ".fbx")), use_selection=True,
        axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True,
        object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    print("EXPORTED", ob.name, len(ob.children), "pieces", flush=True)


def preview(objs):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "MATERIAL"
    sc.render.resolution_x, sc.render.resolution_y = 1500, 560
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    sc.render.filepath = str(PREVIEW)
    for i, o in enumerate(objs): o.location.x = (i - 1) * 1.3
    cam = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -4.4, 3.4); co.rotation_euler = (math.radians(55), 0, 0)
    bpy.ops.render.render(write_still=True)
    for o in objs: o.location.x = 0


reset()
objs = [make(k) for k in range(3)]
for o in objs: export(o)
preview(objs)
