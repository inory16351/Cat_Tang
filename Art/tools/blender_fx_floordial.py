# 1장 보스 달리오스 '시각 패턴' 바닥 시계판 (2026-11-30 사용자: 그림 말고 블렌더로 굽기 · 로마숫자 말고 아라비아 숫자로 가시성
#   · 원 안전 범위 말고 로아 아르고스 피자 패턴처럼 숫자 칸(부채꼴) 자체가 안전 범위 · 손을 바닥에 짚고 에너지를 흘려보내는 이펙트)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_floordial.py
# 결과: Game/Assets/Resources/FX/FloorDial/FX_FloorDial.fbx — 반지름 1 (Unity에서 시계판 반지름만큼 키움)
#   생김새 = 달리오스 얼굴이 바닥에 녹아 퍼진 모습 (2026-11-30 사용자: 보스 몹이랑 어울리게): 창백한 라벤더 시계 얼굴 · 남색 먹 바늘 · 숫자 ·
#     흘러내리는 호박색 녹은 금 테두리 · 밑에 보라 톱니바퀴
#   - Base: 얼굴 밑판 (짙은 보라, 칸 사이 틈으로 보임)
#   - Slice_01 ~ Slice_12: 숫자 칸 = 부채꼴 조각 (안 0.14 ~ 밖 0.89, 30°) = 라벤더 얼굴. UV: U = 조각 가로 0~1, V = 안 0 ~ 밖 1
#   - Divider: 칸 사이 먹선 / Ticks: 얼굴 안쪽 분 눈금 (5분마다 굵게) / Hub · HubRing: 가운데 축
#   - Melt · MeltInk · MeltShine: 녹은 금 테두리 (물결진 띠 + 바깥으로 흘러내린 물방울 혀 16개) · 밑 먹선 · 윤기
#   - Gear: 보라 톱니 (큰 톱니 + 테두리에 걸친 작은 톱니 셋)
#   - Num_01 ~ Num_12: 아라비아 숫자 (Bookman Old Style Bold — 보스 얼굴의 세리프 숫자처럼) — 위에서 봤을 때 모두 화면 위쪽(12시)을 머리로 똑바로 섬
#   - NumBack: 숫자마다 굵게 부풀린 밝은 테 (칸이 초록 · 진홍으로 물들어도 숫자가 읽히게)
#   - Hand: 큰 시침 (남색 먹, 축 = 원점, 12시를 가리킴. Unity에서 Y축으로 돌림)
#   - Shield: 보스 몸을 덮는 반구 보호막 (반지름 1, 콜라이더에 맞춰 고르게 키움) / Wave: 보스 몸에서 퍼지는 원형 파장 고리 (안 0.86 ~ 밖 1)
#   - Veins: 손 짚은 자리에서 사방으로 뻗는 갈라진 에너지 줄기 (반지름 1, 따로 손 자리에 놓음). UV: U = 줄기 가로 0~1, V = 가운데 0 ~ 끝 1
#   좌표: 블렌더 Z 위 → FBX 내보내기(axis_forward=-Z, axis_up=Y) → Unity (x, y, z) = (-bx, bz, -by)
#        Unity 시각 θ(12시 = +Z에서 시계 방향) 방향 = 블렌더 (-sin θ, -cos θ)
import bpy, bmesh, math, os, random
from mathutils import Matrix, Vector

OUT = r"C:/Project/Cat_Tang/Game/Assets/Resources/FX/FloorDial"
FONT = r"C:/Windows/Fonts/BOOKOSB.TTF"
TAU = math.tau
R_IN, R_OUT = 0.14, 0.89          # 숫자 칸 안 · 밖 반지름 (FloorClock.SliceIn/Out과 맞춤)
NUM_R, NUM_SIZE = 0.655, 0.235    # 숫자 줄 반지름 · 글자 크기 (Arial Black 숫자 높이 ≈ 0.53 × 크기 — 반지름 8m에서 약 1m)
GAP = math.radians(0.7)           # 칸 사이 틈 (반쪽)

bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(1159)


def pt(theta, r, z=0.0):
    """Unity 시각 각도 theta(라디안, 12시에서 시계 방향) · 반지름 r → 블렌더 좌표"""
    return (-r * math.sin(theta), -r * math.cos(theta), z)


def finish(bm, name, smooth=False, up=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    if up:                                   # 납작한 판은 모두 위(+Z)를 보게
        for p in me.polygons:
            if p.normal.z < -0.5:
                p.flip()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def annulus(bm, r0, r1, z, a0=0.0, a1=TAU, seg=96, uvl=None, rings=1):
    """r0~r1 고리 (a0~a1 부채꼴). uvl 있으면 U = 각도 0~1, V = 반지름 0~1"""
    n = max(2, seg)
    grid = []
    for j in range(rings + 1):
        r = r0 + (r1 - r0) * j / rings
        grid.append([bm.verts.new(pt(a0 + (a1 - a0) * i / n, r, z)) for i in range(n + 1)])
    for j in range(rings):
        for i in range(n):
            q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
            f = bm.faces.new(q)
            if uvl:
                for loop, (ii, jj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                    loop[uvl].uv = (ii / n, jj / rings)
    return grid


def tube(bm, pts, radius, sides=8, closed=False):
    n = len(pts)
    rings = []
    for i, p in enumerate(pts):
        a = pts[(i + 1) % n] if closed or i + 1 < n else p
        b = pts[i - 1] if closed or i > 0 else p
        t = Vector(a) - Vector(b)
        t = t.normalized() if t.length > 0 else Vector((1, 0, 0))
        up = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        n1 = t.cross(up).normalized()
        n2 = t.cross(n1).normalized()
        rings.append([bm.verts.new(Vector(p) + radius * (math.cos(s / sides * TAU) * n1 + math.sin(s / sides * TAU) * n2)) for s in range(sides)])
    segs = n if closed else n - 1
    for i in range(segs):
        A, B = rings[i], rings[(i + 1) % n]
        for s in range(sides):
            bm.faces.new((A[s], A[(s + 1) % sides], B[(s + 1) % sides], B[s]))
    if not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])


def slab(bm, outline, z0, z1):
    """닫힌 윤곽(블렌더 xy)을 z0~z1로 세운 판"""
    lo = [bm.verts.new((x, y, z0)) for x, y in outline]
    hi = [bm.verts.new((x, y, z1)) for x, y in outline]
    bm.faces.new(hi)
    bm.faces.new(list(reversed(lo)))
    n = len(outline)
    for i in range(n):
        bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))


def radial_bar(bm, theta, r0, r1, w, z0, z1):
    d = Vector(pt(theta, 1))
    s = Vector((-d.y, d.x, 0)) * (w / 2)
    a, b = d * r0, d * r1
    slab(bm, [(a.x - s.x, a.y - s.y), (b.x - s.x, b.y - s.y), (b.x + s.x, b.y + s.y), (a.x + s.x, a.y + s.y)], z0, z1)


# ---------- 바닥 판 ----------
bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")
annulus(bm, 0.0001, R_OUT + 0.02, 0.0, seg=96, uvl=uvl, rings=4)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
finish(bm, "Base")

# ---------- 숫자 칸 (부채꼴 12) ----------
for h in range(1, 13):
    c = h * TAU / 12
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    annulus(bm, R_IN, R_OUT, 0.004, c - TAU / 24 + GAP, c + TAU / 24 - GAP, seg=12, uvl=uvl, rings=6)
    finish(bm, "Slice_%02d" % h)

# ---------- 달리오스 얼굴처럼 (2026-11-30 사용자: 보스 몹이랑 어울리게, 너무 다름) ----------
#   보스 = 창백한 라벤더 시계 얼굴 + 짙은 남색 바늘 · 숫자 + 흘러내리는 호박색 녹은 금 + 보라 톱니바퀴
#   → 바닥 시계판도 보스 얼굴이 바닥에 녹아 퍼진 모습: 칸 선 · 눈금 · 바늘은 남색 먹, 테두리는 녹아 바깥으로 흘러내리는 금(물방울 혀), 밑에 보라 톱니

# 칸 사이 먹선 (남색)
bm = bmesh.new()
for h in range(12):
    radial_bar(bm, h * TAU / 12 + TAU / 24, R_IN, R_OUT, 0.011, 0.004, 0.011)
finish(bm, "Divider")

# 분 눈금: 얼굴 안쪽 테두리 (5분 자리는 길고 굵게)
bm = bmesh.new()
for i in range(60):
    big = i % 5 == 0
    radial_bar(bm, i * TAU / 60, R_OUT - (0.065 if big else 0.035), R_OUT - 0.008, 0.016 if big else 0.007, 0.008, 0.013)
finish(bm, "Ticks")


def wavy(theta):
    return 0.95 + 0.012 * math.sin(7 * theta + 0.6) + 0.008 * math.sin(13 * theta + 2.1)


def melt_band(name, grow, z):
    """녹은 금 띠: 얼굴 테두리(R_OUT)에서 물결진 바깥 선까지 + 바깥으로 흘러내린 물방울 혀들"""
    bm = bmesh.new()
    n = 180
    inner = [bm.verts.new(pt(i / n * TAU, R_OUT - 0.012 - grow * 0.4, z)) for i in range(n)]
    outer = [bm.verts.new(pt(i / n * TAU, wavy(i / n * TAU) + grow, z)) for i in range(n)]
    for i in range(n):
        bm.faces.new((inner[i], inner[(i + 1) % n], outer[(i + 1) % n], outer[i]))
    for (a, ln, w) in DRIPS:                         # 물방울 혀: 띠에서 뻗은 줄기 + 끝의 둥근 방울
        d = Vector(pt(a, 1)); s = Vector((-d.y, d.x, 0))
        r0, r1 = wavy(a) - 0.03, wavy(a) + ln
        ww = w + grow
        bulb = w * 1.25 + grow
        neck = r1 - bulb * 0.9
        # 띠에 붙은 밑동은 넓게 → 목은 가늘게 → 끝은 둥근 방울 (녹아 흘러내린 금)
        outline = [d * r0 - s * (w * 1.9 + grow), d * (r0 + (neck - r0) * 0.45) - s * (w * 1.05 + grow), d * neck - s * (w * 0.8 + grow)]
        for k in range(13):                          # 끝 방울 (반원보다 조금 큰 호)
            t = -math.pi * 0.62 + k / 12 * math.pi * 1.24
            c = d * (r1 - bulb * 0.15)
            outline.append(c + s * math.sin(t) * bulb + d * math.cos(t) * bulb)
        outline += [d * neck + s * (w * 0.8 + grow), d * (r0 + (neck - r0) * 0.45) + s * (w * 1.05 + grow), d * r0 + s * (w * 1.9 + grow)]
        vs = [bm.verts.new((p.x, p.y, z)) for p in outline]
        bm.faces.new(vs)
    return finish(bm, name)


DRIPS = []
for i in range(11):                                  # 흘러내린 물방울: 고르지 않게 (긴 것 · 짧은 것, 굵고 둥글게)
    a = i * TAU / 11 + random.uniform(-0.18, 0.18)
    DRIPS.append((a, random.uniform(0.06, 0.17), random.uniform(0.026, 0.04)))
melt_band("MeltInk", 0.014, 0.003)                   # 녹은 금 밑 먹선 (짙은 자주)
melt_band("Melt", 0.0, 0.007)                        # 녹은 금 (호박색)

bm = bmesh.new()                                     # 녹은 금 위 윤기 (얇은 밝은 선)
tube(bm, [pt(i / 120 * TAU, R_OUT + 0.012, 0.012) for i in range(120)], 0.006, sides=6, closed=True)
for (a, ln, w) in DRIPS:
    if ln > 0.09:
        d = Vector(pt(a, 1)); s = Vector((-d.y, d.x, 0))
        p0, p1 = d * (wavy(a) + 0.01) - s * w * 0.35, d * (wavy(a) + ln - w * 0.8) - s * w * 0.35
        tube(bm, [tuple(p0) [:2] + (0.012,), tuple(p1)[:2] + (0.012,)], 0.004, sides=5)
finish(bm, "MeltShine", up=False)


def cog(bm, center, r, teeth, z0, z1, hole=0.45, spokes=4, tooth=None):
    """톱니바퀴 (보스 어깨의 보라 톱니): 바퀴 고리 + 뭉툭한 톱니 + 바큇살 + 축"""
    cx, cy = center
    ring_in, ring_out = r * 0.72, r
    tl = tooth if tooth is not None else r * 0.2
    for k in range(teeth):
        a = k / teeth * TAU
        d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0))
        tw = r * math.pi / teeth * 0.62
        b = [Vector((cx, cy, 0)) + d * ring_out * 0.97 - s * tw, Vector((cx, cy, 0)) + d * (ring_out + tl) - s * tw * 0.78,
             Vector((cx, cy, 0)) + d * (ring_out + tl) + s * tw * 0.78, Vector((cx, cy, 0)) + d * ring_out * 0.97 + s * tw]
        slab(bm, [(p.x, p.y) for p in b], z0, z1)
    m = 36
    lo = [Vector((cx + ring_in * math.cos(k / m * TAU), cy + ring_in * math.sin(k / m * TAU), 0)) for k in range(m)]
    hi = [Vector((cx + ring_out * math.cos(k / m * TAU), cy + ring_out * math.sin(k / m * TAU), 0)) for k in range(m)]
    for k in range(m):
        slab(bm, [(lo[k].x, lo[k].y), (lo[(k + 1) % m].x, lo[(k + 1) % m].y), (hi[(k + 1) % m].x, hi[(k + 1) % m].y), (hi[k].x, hi[k].y)], z0, z1)
    for k in range(spokes):
        a = k / spokes * TAU + 0.3
        d = Vector((math.cos(a), math.sin(a), 0)); s = Vector((-d.y, d.x, 0)) * r * 0.07
        p0, p1 = Vector((cx, cy, 0)) + d * r * hole * 0.4, Vector((cx, cy, 0)) + d * ring_in * 1.02
        slab(bm, [(p0.x - s.x, p0.y - s.y), (p1.x - s.x, p1.y - s.y), (p1.x + s.x, p1.y + s.y), (p0.x + s.x, p0.y + s.y)], z0, z1)
    hub = [(cx + r * 0.22 * math.cos(k / 16 * TAU), cy + r * 0.22 * math.sin(k / 16 * TAU)) for k in range(16)]
    slab(bm, hub, z0, z1 + 0.003)


# 보라 톱니: 시계판 밑 큰 톱니 하나(바깥으로 톱니만 비죽) + 테두리에 걸친 작은 톱니 셋
bm = bmesh.new()
cog(bm, (0.0, 0.0), 0.985, 44, 0.0, 0.004, spokes=0, tooth=0.055)
for (a, rr, rad, tn) in ((math.radians(52), 1.03, 0.16, 12), (math.radians(208), 1.05, 0.2, 14), (math.radians(318), 1.02, 0.12, 10)):
    c = pt(a, rr)
    cog(bm, (c[0], c[1]), rad, tn, 0.0015, 0.0055)
finish(bm, "Gear")

# 가운데 축 (남색 먹 + 호박색 고리, 보스 얼굴 바늘 축처럼)
bm = bmesh.new()
annulus(bm, 0.0001, R_IN, 0.006, seg=48)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
finish(bm, "Hub")
bm = bmesh.new()
tube(bm, [pt(i / 64 * TAU, R_IN, 0.012) for i in range(64)], 0.01, sides=6, closed=True)
tube(bm, [pt(i / 48 * TAU, R_IN * 0.55, 0.012) for i in range(48)], 0.007, sides=6, closed=True)
finish(bm, "HubRing", up=False)

# ---------- 아라비아 숫자 ----------
font = bpy.data.fonts.load(FONT)


def number_mesh(text, center, offset, z, depth, name):
    cu = bpy.data.curves.new(name, "FONT")
    cu.body = text
    cu.font = font
    cu.size = NUM_SIZE
    cu.align_x = "CENTER"
    cu.align_y = "CENTER"
    cu.offset = offset                                # 굵게 부풀림 (먹선용)
    cu.extrude = depth / 2
    cu.resolution_u = 6
    ob = bpy.data.objects.new(name, cu)
    bpy.context.scene.collection.objects.link(ob)
    # 글자 위쪽 = 블렌더 -Y (= Unity +Z, 화면 위), 오른쪽 = 블렌더 -X (= Unity +X)
    ob.matrix_world = Matrix.Translation(Vector((center[0], center[1], z + depth / 2))) @ Matrix.Rotation(math.pi, 4, "Z")
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.scene.objects:
        o.select_set(o == ob)
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return ob


backs = []
for h in range(1, 13):
    c = pt(h * TAU / 12, NUM_R)
    o = number_mesh(str(h), c, 0.0, 0.012, 0.01, "Num_%02d" % h)
    o.data.name = o.name
    b = number_mesh(str(h), c, 0.016, 0.009, 0.006, "NumBack_%02d" % h)
    backs.append(b)
# 먹선은 한 덩어리로
bpy.ops.object.select_all(action="DESELECT")
for b in backs:
    b.select_set(True)
bpy.context.view_layer.objects.active = backs[0]
bpy.ops.object.join()
backs[0].name = "NumBack"
backs[0].data.name = "NumBack"

# ---------- 큰 시침 (12시를 가리킴, 축 = 원점) ----------
bm = bmesh.new()
L = 0.5                                                # 끝 = 숫자 줄 바로 안쪽 (숫자를 안 가림)
prof = [(0.0, -0.10), (0.03, -0.075), (0.022, 0.0), (0.03, 0.18), (0.012, 0.30), (0.05, 0.38), (0.018, 0.44), (0.0, L)]
outline = [(-x, -y) for x, y in prof] + [(x, -y) for x, y in reversed(prof[1:-1])]   # 블렌더 -Y = 12시
slab(bm, outline, 0.02, 0.034)
tube(bm, [pt(i / 32 * TAU, 0.06, 0.036) for i in range(32)], 0.014, sides=6, closed=True)   # 축 고리
bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.035, radius2=0.035, depth=0.02, matrix=Matrix.Translation(Vector((0, 0, 0.04))))
tube(bm, [pt(i / 24 * TAU, 0.032, 0.03) for i in range(24)], 0.006, sides=6, closed=True)
finish(bm, "Hand", up=False)

# ---------- 손 짚은 자리 에너지 줄기 ----------
bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")


def ribbon(points, w0, w1, v0, v1):
    n = len(points)
    L_, R_ = [], []
    for i, p in enumerate(points):
        a = points[min(i + 1, n - 1)]
        b = points[max(i - 1, 0)]
        t = (Vector(a) - Vector(b)).normalized()
        s = Vector((-t.y, t.x, 0))
        w = w0 + (w1 - w0) * i / (n - 1)
        L_.append(bm.verts.new(Vector(p) - s * w / 2))
        R_.append(bm.verts.new(Vector(p) + s * w / 2))
    for i in range(n - 1):
        f = bm.faces.new((L_[i], R_[i], R_[i + 1], L_[i + 1]))
        va, vb = v0 + (v1 - v0) * i / (n - 1), v0 + (v1 - v0) * (i + 1) / (n - 1)
        for loop, uv in zip(f.loops, ((0, va), (1, va), (1, vb), (0, vb))):
            loop[uvl].uv = uv


def branch(start, ang, length, w0, v0, depth):
    pts, p, a = [start], Vector(start), ang
    steps = 9
    for i in range(steps):
        a += random.uniform(-0.35, 0.35)
        p = p + Vector((math.cos(a), math.sin(a), 0)) * (length / steps)
        pts.append((p.x, p.y, 0.003))
    v1 = v0 + length
    ribbon(pts, w0, 0.006, v0, min(1.0, v1))
    if depth > 0:
        for k in (3, 6):
            if random.random() < 0.8:
                q = pts[k]
                sub = random.choice((-1, 1)) * random.uniform(0.5, 0.9)
                branch(q, a + sub, length * random.uniform(0.35, 0.5), w0 * 0.55, v0 + length * k / steps, depth - 1)


for i in range(8):
    a0 = i * TAU / 8 + random.uniform(-0.25, 0.25)
    branch((0.0, 0.0, 0.003), a0, random.uniform(0.75, 1.0), 0.07, 0.0, 1)
finish(bm, "Veins")

# ---------- 보스 몸 보호막 · 원형 파장 (2026-11-30 사용자: 중앙에서 쓰고, 보스 몸체에도 둥글게 보호막과 원형 파장) ----------
# Shield: 바닥에 앉은 반구 껍질 반지름 1 (2026-11-30 사용자: 세로로 늘인 반구는 타원 · 구는 공중에 뜬 것처럼 보임 → 반구로 덮되
#   고른 비율. FloorClock이 보스 발밑에 놓고, 무릎 꿇는 동안 낮춘 콜라이더(캡슐) 전체 + 바닥 짚은 손까지 덮는 반지름으로 키움)
#   UV: U = 둘레 0~1, V = 바닥 0 ~ 꼭대기 1 (CatTang/TimeDome 셰이더 껍질 규칙 — 바닥 테두리에 밝은 선)
bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")
NU, NV = 48, 14
grid = [[bm.verts.new((math.cos(i / NU * TAU) * math.cos(j / NV * math.pi / 2), math.sin(i / NU * TAU) * math.cos(j / NV * math.pi / 2), math.sin(j / NV * math.pi / 2)))
         for j in range(NV + 1)] for i in range(NU + 1)]
for i in range(NU):
    for j in range(NV):
        f = bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
        for loop, (ii, jj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
            loop[uvl].uv = (ii / NU, jj / NV)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
sh = finish(bm, "Shield", smooth=True, up=False)
for p in sh.data.polygons:                           # 바깥을 보게
    if p.normal.dot(p.center) < 0:
        p.flip()
# Wave: 바닥에 납작한 고리 (안 0.86 ~ 밖 1) — 보스 몸에서 바깥으로 퍼지는 파장, 보호막 밑동 고리로도 씀
bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")
annulus(bm, 0.86, 1.0, 0.0, seg=96, uvl=uvl, rings=2)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
finish(bm, "Wave")

os.makedirs(OUT, exist_ok=True)
for ob in bpy.context.scene.objects:
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "FX_FloorDial.fbx"), use_selection=True, axis_forward='-Z', axis_up='Y',
                         apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True, object_types={'MESH'},
                         use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
print("EXPORTED", sorted(o.name for o in bpy.context.scene.objects))
print("DONE")
