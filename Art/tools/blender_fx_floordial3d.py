# 1장 보스 달리오스 '시각 패턴(시계 시험)' 바닥 시계판 — 입체판 (2026-12-24 사용자: "이미지 티가 너무 많이 나서 … 블렌더 모델로 깎거나 좀더 자연스럽게")
#   blender -b --factory-startup -P Art/tools/blender_fx_floordial3d.py [-- 미리보기.png]
# 납작한 판(blender_fx_floordial.py 결과 = Art/tools/src/FX_FloorDial_flat.fbx)의 이름 · 자리 · UV 규칙을 그대로 두고 모양만 입체로 다시 빚는다:
#   Slice 사기 타일(가장자리가 둥글게 내려앉음) · Divider 황동 가름대 · Ticks 둥근 눈금 · Num 모서리를 깎은 돋을새김 숫자 + 받침
#   Melt 녹아 흘러내린 금(덩어리 합치기 → 매끈하게) · MeltShine 테두리 안쪽 구슬 · Gear 두꺼운 톱니 · Hub 볼록 축 · Hand 능선이 있는 바늘
#   Shield · Wave · Veins는 그대로. 반지름 1 = Unity에서 시계판 반지름(6~10m)만큼 커짐 → 높이 0.01 = 약 10cm. 고양이가 밟는 안쪽은 낮게(0.02 아래), 테두리만 높게
#   좌표: 블렌더 Z 위. Unity 시각 θ(12시에서 시계 방향) = 블렌더 (-sin θ, -cos θ)
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."))
SRC = os.path.join(ROOT, "Art/tools/src/FX_FloorDial_flat.fbx")
OUT = os.path.join(ROOT, "Game/Assets/Resources/FX/FloorDial/FX_FloorDial.fbx")
TAU = math.tau
R_IN, R_OUT = 0.14, 0.89
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
random.seed(1159)
OLD = {o.name: o for o in bpy.context.scene.objects}
PIVOT = {n: o.matrix_world.translation.copy() for n, o in OLD.items()}   # 프리팹이 쓰는 기준점(숫자마다 제자리) → 내보내기 직전에 되돌림
for o in OLD.values():                                  # 자리 · 크기를 메시에 굳힘
    o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4)


def pt(theta, r, z=0.0):
    return Vector((-r * math.sin(theta), -r * math.cos(theta), z))


def put(name, bm, smooth=True, angle=40):
    old = OLD.get(name)
    me = bpy.data.meshes.new(name + "_new")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if any(e.is_boundary for e in bm.edges) and sum(f.normal.z * f.calc_area() for f in bm.faces) < 0:   # 한 겹 판은 위를 보게
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = smooth
    me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(angle)
    mats = list(old.data.materials); gone = old.data
    old.data = me; bpy.data.meshes.remove(gone); me.name = name
    for m in mats: me.materials.append(m)
    return old


def lathe(bm, prof, seg=128, a0=0.0, a1=TAU, closed=True):
    """prof = (반지름, 높이) 목록을 돌려 만든 면"""
    n = seg if closed else seg + 1
    g = [[bm.verts.new(pt(a0 + (a1 - a0) * i / seg, r, z)) for r, z in prof] for i in range(n)]
    for i in range(seg):
        for j in range(len(prof) - 1):
            bm.faces.new((g[i][j], g[(i + 1) % n][j], g[(i + 1) % n][j + 1], g[i][j + 1]))


def slab(bm, outline, z0, z1, bevel=0.0):
    """닫힌 윤곽을 세운 판. bevel = 윗모서리를 그만큼 안으로 깎음"""
    c = sum((Vector((x, y, 0)) for x, y in outline), Vector()) / len(outline)
    n = len(outline)
    lo = [bm.verts.new((x, y, z0)) for x, y in outline]
    if bevel <= 0:
        hi = [bm.verts.new((x, y, z1)) for x, y in outline]; rings = [lo, hi]
    else:
        inset = []
        for i in range(n):
            a, b, d = (Vector((*outline[k % n], 0)) for k in (i - 1, i, i + 1))
            e0, e1 = (b - a).normalized(), (d - b).normalized()
            m = (Vector((-e0.y, e0.x, 0)) + Vector((-e1.y, e1.x, 0)))
            m = m.normalized() if m.length > 1e-6 else (c - b).normalized()
            if m.dot(c - b) < 0 and n < 7: m = -m
            inset.append(b + m * bevel)
        mid = [bm.verts.new((x, y, z1 - bevel * 0.7)) for x, y in outline]
        hi = [bm.verts.new((p.x, p.y, z1)) for p in inset]; rings = [lo, mid, hi]
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(rings[-1])


def bar(bm, theta, r0, r1, w, z0, z1, taper=1.0):
    """방사 막대: 단면이 둥근 등 (다섯 단)"""
    d = pt(theta, 1); s = Vector((-d.y, d.x, 0))
    prof = [(-1, 0), (-0.85, 0.62), (-0.4, 0.95), (0, 1), (0.4, 0.95), (0.85, 0.62), (1, 0)]
    ends = []
    for r, k, q in ((r0, 1, 0.0), (r0 + w * 0.5, 1, 1.0), (r1 - w * 0.5, taper, 1.0), (r1, taper, 0.0)):
        ends.append([bm.verts.new(d * r + s * (x * w / 2 * k * (0.7 + 0.3 * q)) + Vector((0, 0, z0 + (z1 - z0) * h * (0.35 + 0.65 * q)))) for x, h in prof])
    for a, b in zip(ends, ends[1:]):
        for i in range(len(prof) - 1): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.faces.new(ends[0]); bm.faces.new(ends[-1])


# ---------- 밑판 ----------
bm = bmesh.new(); lathe(bm, [(0.0001, -0.001), (0.5, -0.001), (R_OUT + 0.03, -0.001)], 96); put("Base", bm, False)

# ---------- 숫자 칸: 사기 타일 ----------
for h in range(1, 13):
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new("UVMap")
    c, half = h * TAU / 12, TAU / 24
    us = [0, .012, .035, .07, .12, .2, .35, .5, .65, .8, .88, .93, .965, .988, 1]
    vs = [0, .012, .03, .06, .1, .2, .35, .5, .65, .8, .9, .94, .97, .988, 1]
    rows = []
    for v in vs:
        r = R_IN + 0.004 + (R_OUT - R_IN - 0.012) * v; row = []
        gap = 0.006 / r                                  # 가름대가 앉을 틈: 어디서나 같은 폭
        for u in us:
            edge = min(u * 2 * half * r, (1 - u) * 2 * half * r, v * (R_OUT - R_IN), (1 - v) * (R_OUT - R_IN))
            k = min(1.0, edge / 0.022); z = 0.0095 * math.sin(k * math.pi / 2) ** 0.8
            g = abs(edge - 0.04)                         # 안쪽을 도는 얕은 홈
            z -= 0.0022 * max(0.0, 1 - g / 0.007)
            z += 0.0028 * math.sin(math.pi * u) * math.sin(math.pi * v)   # 살짝 부푼 가운데
            row.append((bm.verts.new(pt(c - half + gap + (2 * half - 2 * gap) * u, r, z)), (u, v)))
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for i in range(len(us) - 1):
            q = (a[i], a[i + 1], b[i + 1], b[i])
            f = bm.faces.new([x[0] for x in q])
            for l, x in zip(f.loops, q): l[uvl].uv = x[1]
    put("Slice_%02d" % h, bm, True, 80)

# ---------- 가름대 · 눈금 ----------
bm = bmesh.new()
for h in range(12): bar(bm, h * TAU / 12 + TAU / 24, R_IN, R_OUT, 0.015, 0.0, 0.0165)
put("Divider", bm, True, 60)
bm = bmesh.new()
for i in range(60):
    big = i % 5 == 0
    bar(bm, i * TAU / 60, R_OUT - (0.075 if big else 0.042), R_OUT - 0.012, 0.018 if big else 0.008, 0.006, 0.019 if big else 0.0155)
put("Ticks", bm, True, 60)

# ---------- 녹은 금 테두리: 덩어리를 합쳐 매끈하게 ----------
def wavy(t): return 0.012 * math.sin(7 * t + 0.6) + 0.008 * math.sin(13 * t + 2.1)
bm = bmesh.new()
n = 260
rings = []
for i in range(n):                                       # 굵기가 물결치는 테
    t = i / n * TAU; R = 0.935 + wavy(t) * 0.6; w = 0.047 + wavy(t) * 0.9; hh = 0.036 + 0.006 * math.sin(5 * t + 1)
    rings.append([bm.verts.new(pt(t, R + math.cos(a) * w, 0.004 + math.sin(a) * hh)) for a in [k / 14 * TAU for k in range(14)]])
for i in range(n):
    a, b = rings[i], rings[(i + 1) % n]
    for k in range(14): bm.faces.new((a[k], a[(k + 1) % 14], b[(k + 1) % 14], b[k]))
drips = []
for i in range(17):                                      # 흘러내린 혀: 구슬을 촘촘히 이어 붙임 → 합치면 한 덩어리
    a = i * TAU / 17 + random.uniform(-0.12, 0.12); ln = random.uniform(0.05, 0.19) if i % 3 else random.uniform(0.17, 0.25)
    w = random.uniform(0.024, 0.036); drips.append((a, ln, w)); steps = 12; bend = random.uniform(-0.12, 0.12)
    for k in range(steps + 1):
        u = k / steps
        rr = w * (1.75 * (1 - u) ** 2.2 + 0.62 + (0.62 * math.exp(-((u - 1) / 0.16) ** 2)))
        p = pt(a + bend * u * u * ln / 0.2, 0.945 + ln * u, 0.004)
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1, matrix=Matrix.Translation(p) @ Matrix.Diagonal((rr, rr, rr * (0.85 if u < .9 else 0.95), 1)))
for i in range(9):                                       # 떨어져 고인 방울
    a = random.uniform(0, TAU); r = random.uniform(1.08, 1.2); s = random.uniform(0.012, 0.028)
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1, matrix=Matrix.Translation(pt(a, r, 0.0)) @ Matrix.Diagonal((s, s, s * 0.6, 1)))
melt = put("Melt", bm)
bpy.context.view_layer.objects.active = melt
rm = melt.modifiers.new("r", "REMESH"); rm.mode = "VOXEL"; rm.voxel_size = 0.0075; rm.use_smooth_shade = True
sm = melt.modifiers.new("s", "SMOOTH"); sm.factor = 0.5; sm.iterations = 6
dc = melt.modifiers.new("d", "DECIMATE"); dc.ratio = 0.3
for o in bpy.context.scene.objects: o.select_set(o == melt)
for m in ("r", "s", "d"): bpy.ops.object.modifier_apply(modifier=m)
bm = bmesh.new(); bm.from_mesh(melt.data)                # 바닥 아래는 버림
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 0.0005), plane_no=(0, 0, 1), clear_inner=True)
bm.to_mesh(melt.data); bm.free()
for p in melt.data.polygons: p.use_smooth = True

# 밑 먹선 = 금 덩어리 발치 그림자 (금을 그대로 조금 키워 납작하게)
bm = bmesh.new(); bm.from_mesh(melt.data)
low = [v for v in bm.verts if v.co.z < 0.002]
src = [(v.co.copy()) for v in bm.verts]; bm.free()
bm = bmesh.new()
steps = 360; outer = [0.0] * steps
for co in src:
    r = math.hypot(co.x, co.y)
    if r > 1.075 and co.z < 0.004 and False: continue
    a = math.atan2(-co.x, -co.y) % TAU; i = int(a / TAU * steps) % steps
    for j in (-1, 0, 1):
        if r < 1.24: outer[(i + j) % steps] = max(outer[(i + j) % steps], r)
g0 = [bm.verts.new(pt(i / steps * TAU, 0.86, 0.0002)) for i in range(steps)]
g1 = [bm.verts.new(pt((i + .5) / steps * TAU, max(0.97, min(outer[i], 1.21)) + 0.014, 0.0002)) for i in range(steps)]
for i in range(steps): bm.faces.new((g0[i], g0[(i + 1) % steps], g1[(i + 1) % steps], g1[i]))
put("MeltInk", bm, False)

# 테두리 안쪽 구슬 줄
bm = bmesh.new()
lathe(bm, [(R_OUT - 0.008, 0.004), (R_OUT - 0.004, 0.017), (R_OUT + 0.004, 0.022), (R_OUT + 0.014, 0.018)], 128)
for i in range(120):
    s = 0.0105 if i % 10 == 0 else 0.0062
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=s, matrix=Matrix.Translation(pt(i / 120 * TAU, R_OUT + 0.004, 0.022)))
put("MeltShine", bm)

# ---------- 톱니 ----------
def cog(bm, c, r, teeth, z0, z1, spokes, tooth, inner=0.7):
    out = []
    for k in range(teeth):
        for f, rr in ((-0.32, r), (-0.2, r + tooth), (0.2, r + tooth), (0.32, r)):
            a = (k + f) / teeth * TAU; out.append((c[0] + rr * math.cos(a), c[1] + rr * math.sin(a)))
    n = len(out); bev = tooth * 0.14
    def ring(k, z): return [bm.verts.new((c[0] + (x - c[0]) * k, c[1] + (y - c[1]) * k, z)) for x, y in out]
    def circ(q, z): return [bm.verts.new((c[0] + r * q * math.cos(math.atan2(y - c[1], x - c[0])), c[1] + r * q * math.sin(math.atan2(y - c[1], x - c[0])), z)) for x, y in out]
    L = [ring(1, z0), ring(1, z1 - bev), ring(1 - bev / r, z1), circ(0.93, z1), circ(0.9, z1 - (z1 - z0) * 0.3), circ(inner + .06, z1 - (z1 - z0) * 0.3), circ(inner + .03, z1), circ(inner, z1), circ(inner, z0)]
    for a, b in zip(L, L[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    for k in range(spokes):
        a = k / spokes * TAU + 0.3; d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0)); o = Vector((c[0], c[1], 0))
        pts = [o + d * r * .1 - s * r * .09, o + d * r * (inner + .02) - s * r * .055, o + d * r * (inner + .02) + s * r * .055, o + d * r * .1 + s * r * .09]
        slab(bm, [(p.x, p.y) for p in pts], z0, z1 - bev, bev)
    if spokes:
        for q, z in ((0.24, z1 + bev), (0.12, z1 + bev * 3)):
            slab(bm, [(c[0] + r * q * math.cos(k / 20 * TAU), c[1] + r * q * math.sin(k / 20 * TAU)) for k in range(20)], z0, z, bev)
bm = bmesh.new()
cog(bm, (0, 0), 1.0, 48, 0.0, 0.016, 0, 0.05, 0.9)
for a, rr, rad, tn in ((52, 1.1, .16, 12), (208, 1.13, .2, 14), (318, 1.08, .12, 10), (128, 1.07, .1, 9)):
    p = pt(math.radians(a), rr); cog(bm, (p.x, p.y), rad, tn, 0.0, 0.03, 5, rad * .2)
put("Gear", bm, True, 35)

# ---------- 가운데 축 ----------
bm = bmesh.new(); lathe(bm, [(0.0001, 0.024), (0.03, 0.0235), (0.07, 0.02), (0.1, 0.014), (0.125, 0.006), (R_IN, 0.002)], 64); put("Hub", bm)
bm = bmesh.new()
def torus(bm, R, r, z, seg=96, sides=10):
    lathe(bm, [(R + r * math.cos(k / sides * TAU), z + r * math.sin(k / sides * TAU)) for k in range(sides + 1)], seg)
torus(bm, R_IN, 0.012, 0.01); torus(bm, R_IN * 0.56, 0.007, 0.022)
put("HubRing", bm)

# ---------- 숫자: 옛 글자 윤곽 → 모서리를 깎은 돋을새김 ----------
def emboss(name, top, z0, z1, bevel, grow=0.0):
    ob = OLD[name]; bm = bmesh.new(); bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    zmax = max(v.co.z for v in bm.verts)
    keep = [f for f in bm.faces if f.normal.z > 0.5 and f.calc_center_median().z > zmax - 1e-4]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f not in keep], context="FACES")
    for v in bm.verts: v.co.z = z0
    bmesh.ops.dissolve_limit(bm, angle_limit=0.02, verts=bm.verts, edges=bm.edges)
    r = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    ups = [g for g in r["geom"] if isinstance(g, bmesh.types.BMVert)]
    for v in ups: v.co.z = z1 - bevel * 0.8
    faces = [f for f in bm.faces if f.normal.z > 0.5 and f.calc_center_median().z > z1 - bevel]
    bmesh.ops.inset_region(bm, faces=faces, thickness=bevel, depth=0, use_even_offset=name != "NumBack", use_boundary=True)
    for f in faces:
        for v in f.verts: v.co.z = z1
    bmesh.ops.triangulate(bm, faces=bm.faces)
    put(name, bm, True, 32)
for h in range(1, 13): emboss("Num_%02d" % h, True, 0.008, 0.027, 0.0055)
emboss("NumBack", True, 0.004, 0.0165, 0.004)

# ---------- 바늘: 가운데 능선 ----------
bm = bmesh.new()
half = [(-0.115, 0.0), (-0.09, .034), (-0.03, .022), (0.0, .03), (0.06, .02), (0.2, .034), (0.3, .014), (0.335, .03), (0.385, .06), (0.42, .03), (0.45, .02), (0.515, 0.0)]
Z0, Z1 = 0.026, 0.056
rows = []
for y, w in half:
    k = min(1, w / 0.02)
    rows.append([bm.verts.new((x, -y, z)) for x, z in ((-w, Z0 + .006), (-w * .55, Z0 + .012 * k + .006), (0, Z0 + (Z1 - Z0) * (0.35 + .65 * k)), (w * .55, Z0 + .012 * k + .006), (w, Z0 + .006), (0, Z0))])
for a, b in zip(rows, rows[1:]):
    for i in range(6):
        try: bm.faces.new((a[i], a[(i + 1) % 6], b[(i + 1) % 6], b[i]))
        except ValueError: pass
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
lathe(bm, [(0.075, 0.03), (0.078, 0.045), (0.06, 0.058), (0.045, 0.052), (0.035, 0.06), (0.018, 0.072), (0.0001, 0.075)], 40)
put("Hand", bm, True, 28)

print("TRIS", {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.name in ("Melt", "Gear", "Num_12", "NumBack", "Slice_01", "Hand", "MeltShine")},
      sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.context.scene.objects))
for n, o in OLD.items():
    o.data.transform(Matrix.Translation(-PIVOT[n])); o.location = PIVOT[n]; o.select_set(True)
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS",
                         bake_space_transform=True, object_types={"MESH"}, use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print("DONE", sorted(o.name for o in bpy.context.scene.objects))

if "--" in sys.argv:                                     # 미리보기 (작업대 렌더)
    col = {"Base": (.2, .09, .26), "Gear": (.3, .16, .4), "Num": (.1, .06, .2), "NumBack": (.95, .92, .96), "Slice": (.9, .85, .93), "Melt": (.95, .58, .1), "MeltInk": (.2, .06, .2),
           "MeltShine": (1, .85, .5), "Divider": (.6, .4, .15), "Ticks": (.13, .08, .22), "Hub": (.13, .08, .22), "HubRing": (.95, .58, .1), "Hand": (.13, .08, .22)}
    for o in bpy.context.scene.objects:
        k = o.name if o.name in col else o.name.split("_")[0]
        o.hide_render = k in ("Shield", "Wave", "Veins"); o.color = (*col.get(k, (1, 1, 1)), 1)
    sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.color_type = "OBJECT"; sc.display.shading.light = "STUDIO"; sc.display.shading.show_cavity = True; sc.display.shading.show_shadows = True
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = (0, 1.9, 2.4); cam.rotation_euler = (Vector((0, 0.02, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.resolution_x, sc.render.resolution_y = 1200, 900; sc.render.filepath = sys.argv[sys.argv.index("--") + 1]
    bpy.ops.render.render(write_still=True)
