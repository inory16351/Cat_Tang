# 11:59 추가 해금 G3 v3 — 공전 행성 8개 · 종착역 시계 마법진 (2026-12-08, Codex 시안 docs/images/fx_concept/g3_orbit_v3.png · g3_delay_v3.png 기준)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g3c.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_g3_pl_* · fx_n_g3_mc_*.fbx → Unity CatTang/FX 메시 가져오기 → Resources/FX/Meshes/*.asset
#       + 미리보기 Art/tools/specs/blender_fx_g3c_preview.png
# 좌표 규칙은 blender_fx.py (Unity 좌표: X 오른쪽 · Y 위 · Z 앞)
# 한 메시 = 한 색 (재질 하나) → 행성은 몸통 공 위에 같은 각진 공의 면 일부(띠 · 대륙 · 구름 · 무늬)를 살짝 띄워 겹침
#   행성 극 = +Y (프리팹에서 기울이고 극 둘레로 돌림), 각진 로우폴리 장난감 느낌 (이코스피어 분할 2~3 + 꼭짓점 흔들기)
# 시계 마법진 = XY 평면 · +Z를 봄 (프리팹에서 바닥에 눕힘), 반지름 1. 바깥 테는 30° 조각 하나를 12번 돌려 놓아 시계 방향으로 '그려지게'
# 쓰는 곳: Editor/NewItemsFxBuilder.G3.cs (Planet · DelayTransfer)
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)
sys.argv = _argv
V, tube, puffy, polar, build, slab = NS["V"], NS["tube"], NS["puffy"], NS["polar"], NS["build"], NS["slab"]
TAU = math.tau


# ---------- 행성 도구 ----------
def ico_faces(sub, seed, jit):
    """같은 씨앗이면 늘 같은 각진 공 (단위 반지름) → 면마다 꼭짓점 좌표 목록"""
    bm2 = bmesh.new()
    bmesh.ops.create_icosphere(bm2, subdivisions=sub, radius=1.0)
    rnd = random.Random(seed)
    for v in bm2.verts:
        v.co = v.co * (1 + rnd.uniform(-jit, jit))
    faces = [[v.co.copy() for v in f.verts] for f in bm2.faces]
    bm2.free()
    return faces


_NZ = {}


def noise(d, seed, f=2.5, n=6):
    """공 위의 부드러운 무늬 값 (-1~1 근처): 방향 여러 개에 대한 사인 합"""
    if seed not in _NZ:
        rnd = random.Random(seed)
        _NZ[seed] = [(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized(), 1 + i * 0.35, rnd.uniform(0, TAU)) for i in range(n)]
    return sum(math.sin(d.dot(a) * f * m + p) for a, m, p in _NZ[seed]) / n


def lon(d):
    return math.atan2(d.z, d.x)


def planet_part(r, sub, seed, jit, pred, lift=1.0):
    """각진 공(반지름 r)의 면 중 pred(면 가운데 방향)인 것만 lift배 띄워 한 메시로"""
    def f(bm):
        for fv in ico_faces(sub, seed, jit):
            c = sum(fv, Vector()) / len(fv)
            d = c.normalized()
            if not pred(d):
                continue
            bm.faces.new([bm.verts.new(p * r * lift) for p in fv])
    return f


def annulus(r0, r1, t, n=72, axis="y"):
    """납작한 고리판 (두께 2t). axis y = XZ 평면(적도 고리), z = XY 평면"""
    def f(bm):
        def P(r, a, h):
            c, s = math.cos(a) * r, math.sin(a) * r
            return V(c, h, s) if axis == "y" else V(c, s, h)
        rings = [[bm.verts.new(P(r, TAU * i / n, h)) for i in range(n)] for r, h in ((r0, t), (r1, t), (r1, -t), (r0, -t))]
        for k in range(4):
            A, B = rings[k], rings[(k + 1) % 4]
            for i in range(n):
                j = (i + 1) % n
                bm.faces.new((A[i], A[j], B[j], B[i]))
    return f


def on(fns):
    def f(bm):
        for g in fns:
            g(bm)
    return f


ALL = lambda d: True

# 행성 정의: 이름 → [(부위, 만드는 함수)] (반지름 · 분할 · 씨앗 · 흔들기는 행성마다 같아야 겹친 면이 몸통과 맞음)
PL = {}


def planet(name, r, sub, seed, jit, parts):
    PL[name] = [("body", planet_part(r, sub, seed, jit, ALL))] + [(k, fn(r, sub, seed, jit)) for k, fn in parts]


def patch(pred, lift=1.015):
    return lambda r, sub, seed, jit: planet_part(r, sub, seed, jit, pred, lift)


def ring_part(r0, r1, t, axis="y"):
    return lambda r, sub, seed, jit: annulus(r0, r1, t, axis=axis)


# 수성: 회색 + 짙은 운석 구덩이
planet("mercury", 0.24, 3, 11, 0.035, [("dark", patch(lambda d: noise(d, 101, 6.0) > 0.18))])
# 금성: 크림 노랑 + 소용돌이 구름 띠
planet("venus", 0.28, 3, 12, 0.03, [("band", patch(lambda d: math.sin(d.y * 9 + 1.7 * math.sin(lon(d) * 2)) > 0.35))])
# 지구: 파란 바다 + 초록 대륙 + 흰 구름 · 극지
planet("earth", 0.29, 3, 13, 0.03, [
    ("land", patch(lambda d: noise(d, 131, 2.2) > 0.12)),
    ("cloud", patch(lambda d: noise(d, 132, 3.4) > 0.5 or abs(d.y) > 0.88, 1.045)),
])
# 화성: 붉은 주황 + 짙은 얼룩 + 흰 극관
planet("mars", 0.26, 3, 14, 0.035, [
    ("dark", patch(lambda d: noise(d, 141, 3.0) > 0.2)),
    ("cap", patch(lambda d: d.y > 0.74, 1.03)),
])
# 목성: 크림 바탕 + 황갈 띠 + 녹 띠 + 대적점
_SPOT = Vector((math.cos(0.5) * math.cos(-0.35), math.sin(-0.35), math.sin(0.5) * math.cos(-0.35))).normalized()
planet("jupiter", 0.36, 3, 15, 0.025, [
    ("tan", patch(lambda d: math.sin(d.y * 11 + 0.15 * math.sin(lon(d) * 3)) > 0.3)),
    ("rust", patch(lambda d: math.sin(d.y * 11 + 1.4) > 0.8, 1.025)),
    ("spot", patch(lambda d: (d - _SPOT).length < 0.24, 1.04)),
])
# 토성: 금빛 베이지 + 짙은 띠 + 넓은 고리 2겹
planet("saturn", 0.3, 3, 16, 0.025, [
    ("band", patch(lambda d: math.sin(d.y * 9) > 0.45)),
    ("ring_in", ring_part(0.42, 0.54, 0.012)),
    ("ring_out", ring_part(0.57, 0.68, 0.012)),
])
# 천왕성: 청록 + 밝은 극 + 가는 고리
planet("uranus", 0.28, 3, 17, 0.03, [
    ("pale", patch(lambda d: d.y > 0.55)),
    ("ring", ring_part(0.42, 0.47, 0.01)),
])
# 해왕성: 짙은 파랑 + 흰 구름 줄 + 짙은 점
_NSPOT = Vector((math.cos(-0.6), -0.3, math.sin(-0.6))).normalized()
planet("neptune", 0.28, 3, 18, 0.03, [
    ("streak", patch(lambda d: abs(d.y - 0.3 - 0.08 * math.sin(lon(d) * 2)) < 0.12 and -0.9 < lon(d) < 1.6, 1.035)),
    ("dark", patch(lambda d: (d - _NSPOT).length < 0.3)),
])


# ---------- 시계 마법진 (시안 g3_delay_v3) ----------
MC_IN, MC_OUT, MC_GLYPH = 0.6, 0.97, 0.79


def m_mc_inner(bm):
    """안쪽 고리 (반지름 0.6) — 가장 먼저 그려짐"""
    tube(bm, [V(math.cos(TAU * i / 96) * MC_IN, math.sin(TAU * i / 96) * MC_IN) for i in range(96)], 0.022, sides=6, closed=True)


def m_mc_arc(bm):
    """바깥 테 30° 조각 (+Y 가운데, -15°~+15°): 굵은 선 + 안쪽 가는 선 — 12개를 돌려 놓아 한 바퀴"""
    for rr, w in ((MC_OUT, 0.03), (MC_OUT - 0.07, 0.012)):
        pts = [V(math.cos(math.pi / 2 + math.radians(-15 + 30 * i / 12)) * rr, math.sin(math.pi / 2 + math.radians(-15 + 30 * i / 12)) * rr) for i in range(13)]
        tube(bm, pts, w, sides=6, closed=False)


def m_mc_tick(bm):
    """시 눈금 (안쪽 고리 안, +Y 쪽)"""
    slab(bm, [V(-0.022, 0.44), V(0.022, 0.44), V(0.022, 0.54), V(-0.022, 0.54)], 0.02)


def m_mc_tick_major(bm):
    """12 · 3 · 6 · 9시 굵은 눈금"""
    slab(bm, [V(-0.034, 0.4), V(0.034, 0.4), V(0.034, 0.54), V(-0.034, 0.54)], 0.022)


def glyph(paths, s=0.075):
    """테 사이 각진 문양 (+Y 자리 반지름 0.79, 크기 s): 꺾은선 여러 개를 가는 관으로"""
    def f(bm):
        for p in paths:
            tube(bm, [V(x * s, MC_GLYPH + y * s) for x, y in p], 0.012, sides=5, closed=False)
    return f


GLYPHS = [
    [[(0, 1), (0.75, 0), (0, -1), (-0.75, 0), (0, 1)], [(0, 0.35), (0.25, 0), (0, -0.35), (-0.25, 0), (0, 0.35)]],      # 마름모 (12 · 3 · 6 · 9시)
    [[(-0.7, 0.8), (0.7, 0.8), (0.7, 0.1), (-0.4, 0.1), (-0.4, -0.8), (0.7, -0.8)]],                                      # 각진 S
    [[(-0.7, -0.8), (-0.7, 0.8), (0.7, 0.8), (0.7, -0.2), (-0.1, -0.2), (-0.1, 0.3)]],                                    # 각진 소용돌이
    [[(-0.7, 0.8), (0.2, 0.8), (0.2, -0.8)], [(-0.7, 0.0), (0.7, 0.0)], [(0.7, 0.5), (0.7, -0.5)]],                        # 갈고리
]


def m_mc_hand_hour(bm):
    pts = [V(-0.035, -0.06), V(0.035, -0.06), V(0.03, 0.26), V(0.08, 0.24), V(0, 0.36), V(-0.08, 0.24), V(-0.03, 0.26)]
    slab(bm, pts, 0.022)


def m_mc_hand_min(bm):
    pts = [V(-0.025, -0.08), V(0.025, -0.08), V(0.022, 0.44), V(0.065, 0.42), V(0, 0.56), V(-0.065, 0.42), V(-0.022, 0.44)]
    slab(bm, pts, 0.02)


def m_mc_hub(bm):
    tube(bm, [V(math.cos(TAU * i / 24) * 0.055, math.sin(TAU * i / 24) * 0.055) for i in range(24)], 0.018, sides=6, closed=True)


SHAPES = [("fx_n_g3_pl_" + n + "_" + k, fn) for n, parts in PL.items() for k, fn in parts] + [
    ("fx_n_g3_mc_inner", m_mc_inner), ("fx_n_g3_mc_arc", m_mc_arc), ("fx_n_g3_mc_tick", m_mc_tick), ("fx_n_g3_mc_tick_major", m_mc_tick_major),
    ("fx_n_g3_mc_glyph_0", glyph(GLYPHS[0])), ("fx_n_g3_mc_glyph_1", glyph(GLYPHS[1])), ("fx_n_g3_mc_glyph_2", glyph(GLYPHS[2])), ("fx_n_g3_mc_glyph_3", glyph(GLYPHS[3])),
    ("fx_n_g3_mc_hand_hour", m_mc_hand_hour), ("fx_n_g3_mc_hand_min", m_mc_hand_min), ("fx_n_g3_mc_hub", m_mc_hub),
]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
made = []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
    made.append(name)

# ---------- 미리보기: 행성 8개 줄 + 시계 마법진 (게임 카메라처럼 위에서 비스듬히) ----------
COL = {
    "mercury_body": (0.66, 0.66, 0.7), "mercury_dark": (0.42, 0.42, 0.47),
    "venus_body": (1.0, 0.9, 0.62), "venus_band": (0.9, 0.66, 0.3),
    "earth_body": (0.15, 0.45, 0.95), "earth_land": (0.35, 0.75, 0.25), "earth_cloud": (1, 1, 1),
    "mars_body": (0.9, 0.35, 0.15), "mars_dark": (0.6, 0.18, 0.08), "mars_cap": (1, 1, 1),
    "jupiter_body": (1.0, 0.9, 0.75), "jupiter_tan": (0.85, 0.6, 0.38), "jupiter_rust": (0.7, 0.35, 0.18), "jupiter_spot": (0.9, 0.3, 0.15),
    "saturn_body": (0.95, 0.82, 0.5), "saturn_band": (0.8, 0.64, 0.35), "saturn_ring_in": (0.95, 0.85, 0.6), "saturn_ring_out": (0.85, 0.72, 0.45),
    "uranus_body": (0.35, 0.85, 0.9), "uranus_pale": (0.65, 0.95, 0.97), "uranus_ring": (0.8, 0.95, 1.0),
    "neptune_body": (0.15, 0.3, 0.9), "neptune_streak": (1, 1, 1), "neptune_dark": (0.08, 0.15, 0.55),
}
sc = bpy.context.scene
names = list(PL.keys())
for gi, n in enumerate(names):
    for k, _ in PL[n]:
        key = "fx_n_g3_pl_" + n + "_" + k
        if key not in bpy.data.objects:
            continue
        ob = bpy.data.objects[key]
        ob.location = (gi * 0.95 - 3.3, 0, 0.6)
        tilt = math.radians(82 if n == "uranus" else (20 if n == "saturn" else 12))
        ob.rotation_euler = (math.radians(15), tilt, 0)
        mat = bpy.data.materials.new("m_" + key)
        mat.diffuse_color = (*COL.get(n + "_" + k, (0.8, 0.8, 0.8)), 1)
        ob.data.materials.clear(); ob.data.materials.append(mat)
mc = [o for o in bpy.data.objects if o.name.startswith("fx_n_g3_mc_")]
gold = bpy.data.materials.new("m_gold"); gold.diffuse_color = (1.0, 0.8, 0.35, 1)
for o in mc:
    o.data.materials.clear(); o.data.materials.append(gold)
    o.location = (0, 0, -0.9)
    o.scale = (0.85, 0.85, 0.85)
# 미리보기에선 바깥 조각 · 눈금 · 문양을 한 바퀴 돌려 복제
for base, step, kinds in (("fx_n_g3_mc_arc", 30, 12), ("fx_n_g3_mc_tick", 30, 12)):
    if base in bpy.data.objects:
        src = bpy.data.objects[base]
        for i in range(1, kinds):
            c = src.copy(); c.data = src.data; sc.collection.objects.link(c)
            c.rotation_euler = (0, math.radians(step * i), 0)
for i in range(12):
    g = "fx_n_g3_mc_glyph_%d" % (0 if i % 3 == 0 else 1 + i % 3)
    if g in bpy.data.objects:
        src = bpy.data.objects[g]
        c = src.copy(); c.data = src.data; sc.collection.objects.link(c)
        c.rotation_euler = (0, math.radians(30 * i), 0)
for n in ("fx_n_g3_mc_glyph_0", "fx_n_g3_mc_glyph_1", "fx_n_g3_mc_glyph_2", "fx_n_g3_mc_glyph_3"):
    if n in bpy.data.objects:
        bpy.data.objects[n].hide_render = True
if "fx_n_g3_mc_tick_major" in bpy.data.objects:
    bpy.data.objects["fx_n_g3_mc_tick_major"].hide_render = True
if "fx_n_g3_mc_hand_min" in bpy.data.objects:
    bpy.data.objects["fx_n_g3_mc_hand_min"].rotation_euler = (0, math.radians(-60), 0)
if "fx_n_g3_mc_hand_hour" in bpy.data.objects:
    bpy.data.objects["fx_n_g3_mc_hand_hour"].rotation_euler = (0, math.radians(-200), 0)
cam = bpy.data.cameras.new("cam"); cam.type = 'ORTHO'; cam.ortho_scale = 8
co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co)
co.location = (0, -10, 0); co.rotation_euler = (math.radians(90), 0, 0)
sc.camera = co
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'MATERIAL'
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000
sc.render.filepath = os.path.join(HERE, "specs", "blender_fx_g3c_preview.png")
bpy.ops.render.render(write_still=True)
print("DONE newitems g3c", len(made))
