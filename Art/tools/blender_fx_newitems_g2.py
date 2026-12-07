# 11:59 추가 해금 G2 유성(3011) 이펙트 메시 (Blender 5.x 백그라운드)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g2.py [-- 이름 ... | -- preview]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_met_*.fbx → Unity 메뉴 CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_met_*.asset
# 쓰는 곳: Editor/NewItemsFxBuilder.G2.cs (FX_MeteorBolt · FX_MeteorHit · FX_StarGate · FX_Supernova · FX_PulsarBuff)
# 좌표 = Unity (X 오른쪽 · Y 위 · Z 앞). 도형 도구는 blender_fx.py · blender_fx_newitems.py 그대로
#   "preview" 인자를 주면 다 구운 뒤 6개를 늘어놓은 미리보기 Art/tools/specs/blender_fx_g2_preview.png 를 렌더
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx_newitems.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)      # blender_fx.py도 그 안에서 읽힘 · ONLY=["__none__"]라 아무것도 안 구움
sys.argv = _argv
V, tube, spike, puffy, revolve, build, rot_to_z = NS["V"], NS["tube"], NS["spike"], NS["puffy"], NS["revolve"], NS["build"], NS["rot_to_z"]
TAU = math.tau


def star4(bm, c, L, Lz, w, sides=4):
    """4갈래 별 결정: c에서 ±X ±Y로 길이 L, ±Z로 Lz 가시 (뿌리 굵기 w)"""
    for d in (V(1, 0, 0), V(-1, 0, 0), V(0, 1, 0), V(0, -1, 0)):
        spike(bm, c, c + d * L, w, sides=sides)
    if Lz > 0:
        for d in (V(0, 0, 1), V(0, 0, -1)):
            spike(bm, c, c + d * Lz, w * 0.8, sides=sides)


def octa(bm, c, r):
    """작은 8면 결정 (별자리 노드)"""
    P = [c + V(r, 0, 0), c + V(-r, 0, 0), c + V(0, r * 1.3, 0), c + V(0, -r * 1.3, 0), c + V(0, 0, r), c + V(0, 0, -r)]
    vs = [bm.verts.new(p) for p in P]
    for a, b in ((0, 2), (2, 1), (1, 3), (3, 0)):
        bm.faces.new((vs[a], vs[b], vs[4]))
        bm.faces.new((vs[b], vs[a], vs[5]))


# ---------- 아치 (성문) ----------
def arch_pts(w, y_post, y_apex, y_bot, n_arc=28, n_post=10):
    """뾰족 아치 외곽선: 왼쪽 아래 → 왼 기둥 위로 → 오지브 → 꼭대기 → 오른쪽 → 오른 기둥 아래로 (열린 선)
    오지브 = 반대편에 중심을 둔 두 원호 (기둥 꼭대기 (±w, y_post)와 꼭대기 (0, y_apex)를 지남)"""
    h = y_apex - y_post
    R = (w * w + h * h) / (2 * w)
    th = math.acos((R - w) / R)                 # 오른쪽 원호: 중심 (w-R, y_post), 각 0 → th
    pts = []
    for i in range(n_post):
        pts.append(V(-w, y_bot + (y_post - y_bot) * i / n_post, 0))
    for i in range(n_arc + 1):                   # 왼쪽 원호: 중심 (R-w, y_post), 각 pi → pi-th
        a = math.pi - th * i / n_arc
        pts.append(V((R - w) + R * math.cos(a), y_post + R * math.sin(a), 0))
    for i in range(1, n_arc + 1):                # 오른쪽 원호: 꼭대기 → 기둥 꼭대기
        a = th * (1 - i / n_arc)
        pts.append(V((w - R) + R * math.cos(a), y_post + R * math.sin(a), 0))
    for i in range(1, n_post + 1):
        pts.append(V(w, y_post - (y_post - y_bot) * i / n_post, 0))
    return pts


OUTER = dict(w=0.5, y_post=0.2, y_apex=1.0, y_bot=-0.9)
INNER = dict(w=0.42, y_post=0.2, y_apex=0.9, y_bot=-0.9)


def m_comet(bm):
    """유성 꼬리: 머리 = 원점 (앞 +Z로 0.12까지 둥근 머리), 반지름 0.12 → -Z 1.0까지 멱곡선으로 가늘어져 뾰족.
    단면 5갈래 홈이 꼬리로 갈수록 깊어지며 비틀림 (불꽃 줄기)"""
    prof = [(0.0, 0.12)]
    for i in range(1, 6):                        # 둥근 머리
        a = math.pi / 2 * (1 - i / 6)
        prof.append((0.12 * math.cos(a), 0.12 * math.sin(a)))
    prof.append((0.12, 0.0))
    for i in range(1, 30):                       # 꼬리
        s = i / 30
        prof.append((0.12 * (1 - s) ** 1.6, -s))
    prof.append((0.0, -1.0))
    n = len(prof)
    head = 7 / n

    def fn(a, t):
        k = max(0.0, (t - head) / (1 - head))
        return 1 + 0.18 * math.cos(5 * a + k * 6) * min(1.0, k * 3), 0.0
    revolve(bm, prof, 20, fn)
    rot_to_z(bm)


def m_star(bm):
    """별 결정 (유성 머리 · 파편): 원점 중심 4갈래 — ±X ±Y 0.5 · ±Z 0.22, 뿌리 굵기 0.12"""
    star4(bm, V(0, 0, 0), 0.5, 0.22, 0.12)


def m_nova(bm):
    """바닥 별 폭발 (축 +Y): 8갈래 빛살 — 긴 것 1.0 · 짧은 것 0.55 번갈아, 골 0.13 오목, 반 두께 0.03"""
    out = []
    K, SEG = 8, 8
    for i in range(K):
        tip = 1.0 if i % 2 == 0 else 0.55
        nxt = 0.55 if i % 2 == 0 else 1.0
        a0 = TAU * i / K
        half = TAU / K / 2
        for j in range(SEG):                     # 빛살 끝 → 골 (오목: 골 쪽으로 빨리 줄어듦)
            u = 1 - j / SEG
            out.append(V(math.cos(a0 + half * (j / SEG)) * (0.13 + (tip - 0.13) * u ** 1.7),
                         math.sin(a0 + half * (j / SEG)) * (0.13 + (tip - 0.13) * u ** 1.7)))
        for j in range(SEG):                     # 골 → 다음 빛살 끝
            u = j / SEG
            a = a0 + half + half * u
            out.append(V(math.cos(a) * (0.13 + (nxt - 0.13) * u ** 1.7), math.sin(a) * (0.13 + (nxt - 0.13) * u ** 1.7)))
    puffy(bm, out, 0.03, rings=2)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2, 3, 'X'))


def m_gate(bm):
    """성문 틀 (XY 평면 · 앞 +Z, 원점 = 문 가운데): 뾰족 아치 2겹 + 문턱 + 꼭대기 큰 별 + 틀 위 작은 별 마디 7"""
    outer = arch_pts(**OUTER)
    tube(bm, outer + [V(0, OUTER["y_bot"], 0)], 0.03, sides=6, closed=True)          # 바깥선 (아래 = 문턱)
    tube(bm, arch_pts(**INNER), 0.018, sides=6)                                       # 안쪽선
    tube(bm, [V(-0.6, -0.97, 0), V(0.6, -0.97, 0)], 0.022, sides=6)                    # 아래 단
    star4(bm, V(0, 1.06, 0), 0.22, 0.08, 0.045)                                         # 꼭대기 큰 별
    # 틀 위 작은 별 마디: 기둥 · 원호 자리
    n = len(outer)
    for k, (f, L) in enumerate([(0.06, 0.08), (0.2, 0.095), (0.36, 0.11), (0.64, 0.11), (0.8, 0.095), (0.94, 0.08)]):
        star4(bm, outer[int(f * (n - 1))], L, L * 0.4, L * 0.36)
    star4(bm, V(0, -0.9, 0), 0.08, 0.03, 0.026)                                         # 문턱 가운데


def m_veil(bm):
    """성문 막: 안쪽선 아치 외곽을 채운 아주 얇은 판 (가산 빛)"""
    pts = arch_pts(**INNER)
    out = [V(p.x, p.y) for p in pts] + [V(0.2, -0.9), V(0, -0.9), V(-0.2, -0.9)]
    puffy(bm, out, 0.01, center=V(0, 0.0), rings=2)


def m_constel(bm):
    """별자리 (아치 안쪽): 노드 9개 — 아래에서 위로 이어지는 한 줄(7) + 3번 노드에서 갈래 하나(2), 선 굵기 0.008, 노드 8면 결정 0.035"""
    rnd = random.Random(3011)
    base = [(-0.18, -0.68), (0.12, -0.45), (-0.08, -0.18), (0.2, 0.08), (-0.05, 0.33), (0.14, 0.55), (0.0, 0.76),
            (-0.26, 0.02), (-0.3, 0.32)]
    P = [V(x + rnd.uniform(-0.04, 0.04), y + rnd.uniform(-0.04, 0.04), 0) for x, y in base]
    for a, b in [(0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (2, 7), (7, 8)]:
        tube(bm, [P[a], P[b]], 0.008, sides=4)
    for i, p in enumerate(P):
        octa(bm, p, 0.035 * (1.3 if i in (0, 6, 8) else 1.0))



def m_skyring(bm):
    """하늘 별자리 원 (2026-12-07 사용자: 성문 대신 하늘 별자리 원 — 환각의 로마 숫자 시계 마법진과 겹치지 않게 시계 눈금 · 숫자 없이 별자리 선 위주):
    XY 평면(앞 +Z), 반지름 1. 가는 바깥 고리(1.0) + 점선 안쪽 고리(0.82, 호 16조각) + 바깥 가는 눈금 48 (가운데는 비움 — 실제 별자리가 들어감)"""
    def ring(r, w, n=120):
        pts = [V(math.cos(TAU * i / n) * r, math.sin(TAU * i / n) * r, 0) for i in range(n)]
        tube(bm, pts, lambda s: w, sides=5, closed=True)
    ring(1.0, 0.016)
    for k in range(16):                                   # 점선 안쪽 고리
        a0 = TAU * k / 16 + 0.04; a1 = a0 + TAU / 16 * 0.62
        pts = [V(math.cos(a0 + (a1 - a0) * j / 6) * 0.82, math.sin(a0 + (a1 - a0) * j / 6) * 0.82, 0) for j in range(7)]
        tube(bm, pts, lambda s: 0.009, sides=4)
    for k in range(48):                                   # 바깥 고리 바깥쪽 가는 눈금 (별처럼 안 보이게 납작한 선만)
        a = TAU * k / 48
        d = V(math.cos(a), math.sin(a), 0)
        tube(bm, [d * 1.03, d * (1.09 if k % 4 == 0 else 1.055)], 0.006, sides=4)
    # (2026-12-07 사용자: "별이 있는 자리에만 별" → 별빛 살 · 결정 마디는 별처럼 보여서 뺌)
    # (2026-12-07 사용자: 가짜 별자리는 별자리 같지 않음 → 뺌. 실제 별자리는 fx_n_met_clN 선 + 빌더가 별 조각을 따로 놓음)


def m_skydisc(bm):
    """별자리 원 막: 반지름 0.84 아주 얇은 원판 (가산 빛)"""
    pts = [V(math.cos(TAU * i / 64) * 0.84, math.sin(TAU * i / 64) * 0.84) for i in range(64)]
    puffy(bm, pts, 0.01, center=V(0, 0), rings=2)



# ---------- 실제 별자리 (Art/tools/specs/met_constellations.json — 빌더와 같은 정규화) ----------
import json
CONST = json.load(open(os.path.join(HERE, "specs", "met_constellations.json"), encoding="utf-8"))["items"]


def const_pts(item, R=0.62):
    """별 좌표를 가운데 맞춤 → 가장 먼 별이 반지름 R (NewItemsFxBuilder.G2.cs ConstPts와 같은 식)"""
    xs = [p[0] for p in item["stars"]]; ys = [p[1] for p in item["stars"]]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    m = max(math.hypot(x - cx, y - cy) for x, y in zip(xs, ys)) or 1.0
    return [V((x - cx) / m * R, (y - cy) / m * R, 0) for x, y in zip(xs, ys)]


def const_lines(i):
    """별자리 선: 별 사이를 굵기 0.02 관으로 (바닥에 깔아 위에서 봐도 보이게), 별 자리 근처 0.06은 비워 별이 또렷하게"""
    def make(bm):
        P = const_pts(CONST[i])
        for a, b in CONST[i]["lines"]:
            d = P[b] - P[a]
            L = d.length
            if L < 0.13: continue
            u = d / L
            tube(bm, [P[a] + u * 0.06, P[b] - u * 0.06], 0.02, sides=4)
    return make


SHAPES = [
    ("fx_n_met_comet", m_comet), ("fx_n_met_star", m_star), ("fx_n_met_nova", m_nova),
    ("fx_n_met_gate", m_gate), ("fx_n_met_veil", m_veil), ("fx_n_met_constel", m_constel),
    ("fx_n_met_skyring", m_skyring), ("fx_n_met_skydisc", m_skydisc),
] + [("fx_n_met_cl%d" % i, const_lines(i)) for i in range(len(CONST))]
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PREVIEW = "preview" in ARGS
ONLY = [a for a in ARGS if a != "preview"]
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
print("DONE newitems g2", len(SHAPES))

if PREVIEW:
    # 미리보기: Unity (ux, uy, uz) → Blender (-ux, -uz, uy). 카메라는 Unity -Z 쪽 조금 위에서 +Z를 봄
    sc = bpy.context.scene
    cols = [(1, .55, .3, 1), (.95, .9, .4, 1), (.5, .8, 1, 1), (.85, .85, 1, 1), (.4, .6, 1, 1), (1, .7, 1, 1)]
    obs = [o for o in sc.objects if o.type == 'MESH']
    obs.sort(key=lambda o: [n for n, _ in SHAPES].index(o.name) if o.name in [n for n, _ in SHAPES] else 99)
    for i, o in enumerate(obs):
        o.location = (-(i - (len(obs) - 1) / 2) * 2.6 * -1, 0, 0)
        if o.name == "fx_n_met_comet":
            o.rotation_euler = (0, 0, math.radians(90)); o.scale = (1.6, 1.6, 1.6)
        if o.name == "fx_n_met_star":
            o.scale = (1.6, 1.6, 1.6); o.rotation_euler = (math.radians(15), 0, math.radians(20))
        o.color = cols[i % len(cols)]
    cam_d = bpy.data.cameras.new("cam"); cam_d.type = 'ORTHO'; cam_d.ortho_scale = 16.5
    cam = bpy.data.objects.new("cam", cam_d); sc.collection.objects.link(cam)
    cam.location = (0, 8, 4.5)
    cam.rotation_euler = (math.radians(62), 0, math.radians(180))
    sc.camera = cam
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.light = 'STUDIO'
    sc.display.shading.color_type = 'OBJECT'
    sc.display.shading.show_cavity = True
    sc.display.shading.show_object_outline = True
    w = bpy.data.worlds.new("w"); w.color = (0.05, 0.06, 0.1); sc.world = w
    sc.render.resolution_x, sc.render.resolution_y = 2000, 560
    sc.render.filepath = os.path.join(HERE, "specs", "blender_fx_g2_preview.png")
    bpy.ops.render.render(write_still=True)
    for o in obs:
        vs = o.data.vertices                     # 메시 자체 좌표 (Blender) → Unity: ux = -bx · uy = bz · uz = -by
        ux = [-v.co.x for v in vs]; uy = [v.co.z for v in vs]; uz = [-v.co.y for v in vs]
        print("BOUNDS %s x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f" % (o.name, min(ux), max(ux), min(uy), max(uy), min(uz), max(uz)))
