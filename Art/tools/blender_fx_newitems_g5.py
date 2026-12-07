# 11:59 추가 해금(2026-12-07) 이펙트 메시 — G5 기존 9종 10단계 완성 연출 (Blender 5.x 백그라운드)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g5.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_t_*.fbx → Unity 메뉴 CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_t_*.asset
#       + 미리보기 Art/tools/specs/blender_fx_g5_preview.png
# 좌표: Unity 기준 (X 오른쪽 · Y 위 · Z 앞) — blender_fx.py 규칙 그대로
# 쓰는 곳: Editor/NewItemsFxBuilder.G5.cs (FX_ReaperWave · FX_ClockCollapse · FX_StopRupture · FX_GiantWraith · FX_RewindBolt · FX_ProphecyReady · FX_DodgeLock · FX_TraitComplete)
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx_newitems.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)      # blender_fx.py + 환각 도구 (아무것도 굽지 않음)
sys.argv = _argv
V, tube, spike, revolve, build, rot_to_z = NS["V"], NS["tube"], NS["spike"], NS["revolve"], NS["build"], NS["rot_to_z"]
TAU = math.tau


def blade_band(bm, A, r_out, width, thick, n=72, center=V(0, 0, 0)):
    """초승달 낫날 띠 (XY 평면, 축 +Z): 각도 a ∈ [-A, A] (a = 0이 +Y), 바깥 날 반지름 r_out · 폭 width(a) · 두께 thick(a).
    단면 = 안쪽 등(두꺼움) → 바깥 날(종이처럼 얇음) — 닫힌 껍질"""
    cols = []
    for i in range(n + 1):
        s = i / n
        a = -A + 2 * A * s
        d = V(math.sin(a), math.cos(a), 0)
        w = width(s)
        t = thick(s)
        outer = center + d * r_out
        inner = center + d * (r_out - w)
        mid = center + d * (r_out - w * 0.62)
        cols.append([inner + V(0, 0, t * 0.7), mid + V(0, 0, t), outer + V(0, 0, 0.002),
                     outer - V(0, 0, 0.002), mid - V(0, 0, t), inner - V(0, 0, t * 0.7)])
    vs = [[bm.verts.new(p) for p in c] for c in cols]
    m = 6
    for i in range(n):
        for k in range(m):
            l = (k + 1) % m
            bm.faces.new((vs[i][k], vs[i][l], vs[i + 1][l], vs[i + 1][k]))
    bm.faces.new(vs[0][::-1])
    bm.faces.new(vs[-1])


# ================= 종말: 사신 낫 =================
def m_scythe(bm):
    """사신 낫날 휘두름 (XY 평면 · 축 +Z, 가운데 = 원점): 반지름 1 원호 240°(a = 0이 +Y), 폭은 머리(+a 끝 쪽)에서 가장 넓은 0.44 →
    꼬리 쪽으로 가늘게 끌림 · 양 끝 뾰족. 프리팹은 이걸 눕혀 돌리면 수평 낫 휘두름, 세우면 내려찍기"""
    A = math.radians(120)
    width = lambda s: 0.44 * math.sin(math.pi * (s ** 2.2)) ** 0.85 + 0.008          # 머리(s≈0.73)에서 가장 넓고 꼬리로 실처럼 끌림
    thick = lambda s: 0.045 * (math.sin(math.pi * s) ** 0.5) * (0.4 + 0.6 * s)
    blade_band(bm, A, 1.0, width, thick, n=96)
    # 등 쪽 이빨 가시 3개 (날의 등에서 안쪽으로 짧게 꺾여 들어감 — 낫이 거칠게 보이게)
    for s, L in ((0.55, 0.16), (0.72, 0.2), (0.86, 0.14)):
        a = -A + 2 * A * s
        d = V(math.sin(a), math.cos(a), 0)
        tng = V(math.cos(a), -math.sin(a), 0)
        b = d * (1.0 - width(s) * 0.95)
        spike(bm, b, b - d * L - tng * L * 0.6, 0.035, sides=3)


def m_crack(bm):
    """바닥 균열 (XZ 바닥 · 축 +Y, 반지름 1): 가운데에서 들쭉날쭉 뻗는 금 8갈래 + 곁가지 — 납작한 관(높이 0.25배)"""
    rnd = random.Random(5)
    for k in range(8):
        a = TAU * k / 8 + rnd.uniform(-0.25, 0.25)
        L = rnd.uniform(0.7, 1.0)
        pts = []
        p = V(0, 0, 0)
        steps = 7
        for i in range(steps + 1):
            s = i / steps
            jit = rnd.uniform(-0.35, 0.35) if 0 < i < steps else 0
            aa = a + jit * 0.5
            pts.append(V(math.sin(aa) * L * s, 0, math.cos(aa) * L * s))
        tube(bm, pts, lambda s: 0.04 * (1 - s) + 0.006, sides=4)
        if k % 2 == 0:
            j = rnd.randint(2, 4)
            q = pts[j]
            b = a + rnd.choice((-1, 1)) * rnd.uniform(0.5, 0.9)
            tube(bm, [q, q + V(math.sin(b), 0, math.cos(b)) * rnd.uniform(0.18, 0.3)], lambda s: 0.022 * (1 - s) + 0.004, sides=4)
    for v in bm.verts:
        v.co.y *= 0.25


# ================= 지연: 무너지는 큰 시계 =================
def m_clockarc(bm):
    """큰 시계판의 1/4 조각 (XY 평면 · 축 +Z, 원의 가운데 = 원점): 바깥 테(반지름 1, 굵기 0.04) + 안쪽 테(0.84) 90° 원호,
    시 눈금 3개(굵은 쐐기) · 분 눈금, 양 끝은 깨진 들쭉날쭉한 단면 — 네 조각을 0 · 90 · 180 · 270°로 돌리면 시계 하나"""
    A0, A1 = math.radians(2), math.radians(88)
    def arc(r, w, n=36):
        pts = [V(math.sin(A0 + (A1 - A0) * i / n) * r, math.cos(A0 + (A1 - A0) * i / n) * r, 0) for i in range(n + 1)]
        tube(bm, pts, lambda s: w, sides=6)
    arc(1.0, 0.045); arc(0.84, 0.02)
    for k in range(3):                                   # 시 눈금 (30° 간격, 15 · 45 · 75°)
        a = math.radians(15 + 30 * k)
        d = V(math.sin(a), math.cos(a), 0)
        spike(bm, d * 0.98, d * 0.7, 0.05, sides=4)
    for k in range(18):                                  # 분 눈금
        a = A0 + (A1 - A0) * (k + 0.5) / 18
        d = V(math.sin(a), math.cos(a), 0)
        tube(bm, [d * 0.86, d * 0.93], lambda s: 0.008, sides=4)
    # 깨진 끝: 양 끝 테에 작은 파편 가시
    for a, sg in ((A0, -1), (A1, 1)):
        d = V(math.sin(a), math.cos(a), 0)
        tng = V(math.cos(a), -math.sin(a), 0) * sg
        for r, L in ((1.0, 0.09), (0.92, 0.06), (0.84, 0.07)):
            spike(bm, d * r, d * r + tng * L + d * 0.02, 0.03, sides=3)


# ================= 영원: 시간 결정 =================
def m_crystal(bm):
    """시간 결정 (축 +Z, 길이 1): 6각 기둥 — 뿌리(원점) 살짝 뾰족 → 0.12에 굵기 0.13 → 0.72까지 곧게 → 끝 1.0 뾰족"""
    prof = [(0.0, -0.06), (0.13, 0.12), (0.13, 0.72), (0.0, 1.0)]
    revolve(bm, prof, 6)
    rot_to_z(bm)


# ================= 되감기: 역행탄 =================
def m_coil(bm):
    """역행탄 꼬리 (축 +Z, 머리 = 원점, 꼬리 -Z 1.4): 두 가닥 나선이 2.5바퀴 감기며 뒤로 갈수록 벌어지고 가늘어짐 —
    스핀을 거꾸로 주면 '뒤로 감기는' 궤적"""
    for k in range(2):
        pts = []
        for i in range(121):
            s = i / 120
            a = TAU * 2.5 * s + k * math.pi
            r = 0.12 + 0.2 * s
            pts.append(V(math.cos(a) * r, math.sin(a) * r, -1.4 * s))
        tube(bm, pts, lambda s: 0.034 * (1 - s) + 0.005, sides=5)


# ================= 타임슬립 · 완성 표시: 눈금 고리 =================
def m_tickring(bm):
    """눈금 고리 (XY 평면 · 축 +Z, 반지름 1): 가는 테 + 분 눈금 60 (5칸마다 굵은 시 눈금 쐐기)"""
    pts = [V(math.cos(TAU * i / 128), math.sin(TAU * i / 128), 0) for i in range(128)]
    tube(bm, pts, lambda s: 0.016, sides=5, closed=True)
    for k in range(60):
        a = TAU * k / 60
        d = V(math.sin(a), math.cos(a), 0)
        if k % 5 == 0:
            spike(bm, d * 1.0, d * 0.8, 0.04, sides=4)
        else:
            tube(bm, [d * 0.99, d * 0.92], lambda s: 0.007, sides=4)


def m_tick(bm):
    """시 눈금 하나 (XY 평면 · 축 +Z, 시계 가운데 = 원점): +Y 0.78 → 1.0 굵은 쐐기 + 끝 마름모 — 돌려 놓으면 둘레 12자리"""
    spike(bm, V(0, 1.0, 0), V(0, 0.76, 0), 0.06, sides=4)
    spike(bm, V(0, 1.0, 0), V(0, 1.1, 0), 0.04, sides=4)


SHAPES = [
    ("fx_n_t_scythe", m_scythe), ("fx_n_t_crack", m_crack), ("fx_n_t_clockarc", m_clockarc), ("fx_n_t_crystal", m_crystal),
    ("fx_n_t_coil", m_coil), ("fx_n_t_tickring", m_tickring), ("fx_n_t_tick", m_tick),
]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
built = []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
    built.append(bpy.data.objects[name])
print("DONE g5", len(built))


def preview(objs, path):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "SINGLE"
    sc.render.resolution_x, sc.render.resolution_y = 1800, 700
    sc.render.filepath = path
    cols = 4
    for i, o in enumerate(objs):
        o.location = ((i % cols - (cols - 1) / 2) * 2.6, -(i // cols) * 2.6 + 1.3, 0)
    cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 11.0
    co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -7.5, 9.0); co.rotation_euler = (math.radians(40), 0, 0)
    bpy.ops.render.render(write_still=True)


if built and not ONLY:
    preview(built, os.path.join(HERE, "specs", "blender_fx_g5_preview.png"))
