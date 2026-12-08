# 11:59 추가 해금 G3 v2 — 단독 아이템 이펙트 메시, Codex 시안(docs/images/fx_concept/g3_*.png) 기준 모델링 (2026-12-08)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g3b.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_g3_*.fbx → Unity CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_g3_*.asset
#       + 미리보기 Art/tools/specs/blender_fx_g3b_preview.png
# 좌표 규칙은 blender_fx.py (Unity 좌표: X 오른쪽 · Y 위 · Z 앞). 납작한 것은 XY 평면 · +Z를 봄 (바닥에 눕힐 땐 프리팹에서 Flat 회전)
# 한 메시 = 한 색 (재질 하나) → 여러 색의 모형은 같은 원점에 메시 여러 개를 겹쳐 조립 (앞뒤 층은 메시 안에서 Z로 띄움)
# 쓰는 곳: Editor/NewItemsFxBuilder.G3.cs
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)
sys.argv = _argv
V, tube, spike, puffy, revolve, polar, build, slab = NS["V"], NS["tube"], NS["spike"], NS["puffy"], NS["revolve"], NS["polar"], NS["build"], NS["slab"]
TAU = math.tau


# ---------- 도구 ----------
def shift(bm, verts, d):
    bmesh.ops.translate(bm, verts=list(verts), vec=d)


def new_verts(bm, fn):
    """fn(bm)이 새로 만든 꼭짓점만 돌려줌 (부분 이동 · 회전용)"""
    before = set(bm.verts)
    fn(bm)
    return [v for v in bm.verts if v not in before]


def box(bm, c, size, rot=None):
    r = bmesh.ops.create_cube(bm, size=1.0)
    vs = r["verts"]
    bmesh.ops.scale(bm, vec=size, verts=vs)
    if rot is not None:
        bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=rot)
    shift(bm, vs, c)
    return vs


def facet_ball(bm, r, seed, sub=1, squash=(1, 1, 1), jit=0.12):
    """각진 보석 공: 이코스피어(분할 1)를 꼭짓점마다 조금씩 흔들어 면이 또렷한 수정 덩어리"""
    rnd = random.Random(seed)
    res = bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in res["verts"]:
        k = 1 + rnd.uniform(-jit, jit)
        v.co = Vector((v.co.x * k * squash[0], v.co.y * k * squash[1], v.co.z * k * squash[2]))
    return res["verts"]


def ring_pts(r, n=72, z=0.0, rx=None, ry=None):
    rx = rx or r; ry = ry or r
    return [V(math.cos(TAU * i / n) * rx, math.sin(TAU * i / n) * ry, z) for i in range(n)]


def almond(t, w=0.42, h=0.24):
    """아몬드(눈) 윤곽 위 점: t 0~1 위쪽 왼→오, 1~2 아래쪽 오→왼"""
    if t <= 1:
        x = -w + 2 * w * t
        return V(x, h * math.sin(math.pi * t) ** 0.9)
    s = t - 1
    x = w - 2 * w * s
    return V(x, -h * math.sin(math.pi * s) ** 0.9)


def diamond_pts(w, h, cx=0.0, cy=0.0, ang=0.0):
    ca, sa = math.cos(ang), math.sin(ang)
    raw = [(0, h), (w, 0), (0, -h), (-w, 0)]
    return [V(cx + x * ca - y * sa, cy + x * sa + y * ca) for x, y in raw]


# ================= 주시자의 눈 (시안 g3_eye) =================
# 정면 = +Z(카메라 쪽, 프리팹에서 billboard). 층: 흰자(0) → 시계 홍채(+0.06) → 눈금 · 동공(+0.1) → 눈꺼풀(+0.05~) → 금테 · 보석
def m_eye_sclera(bm):
    """흰자: 아몬드 판 (가로 반 0.42 · 세로 반 0.24), 가운데 볼록"""
    pts = [almond(2 * i / 48) for i in range(48)]
    puffy(bm, pts, 0.07, rings=3)


def m_eye_face(bm):
    """홍채 = 시계판: 반지름 0.2 원판 (크림빛), 흰자 앞"""
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: 0.2, 40), 0.035, rings=2))
    shift(bm, vs, V(0, 0, 0.07))


def m_eye_marks(bm):
    """시계 눈금 12개 + 세로 동공(고양이 눈) — 짙은 보라, 시계판 앞"""
    for k in range(12):
        a = TAU * k / 12
        L = 0.05 if k % 3 == 0 else 0.03
        c = V(math.cos(a) * (0.175 - L / 2), math.sin(a) * (0.175 - L / 2), 0.115)
        box(bm, c, V(0.016 if k % 3 else 0.022, L, 0.02), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
    pts = [V(math.cos(TAU * i / 32) * 0.045 * abs(math.cos(TAU * i / 32)) ** 0.5, math.sin(TAU * i / 32) * 0.16) for i in range(32)]
    vs = new_verts(bm, lambda b: puffy(b, pts, 0.025, rings=2))
    shift(bm, vs, V(0, 0, 0.12))


def lid_curve(top, n=28, grow=0.0):
    pts = []
    for i in range(n + 1):
        t = i / n
        p = almond(t if top else 1 + t, 0.46 + grow, 0.28 + grow)
        pts.append(V(p.x, p.y, 0.05))
    return pts


def m_eye_lids(bm):
    """수정 눈꺼풀 위 · 아래: 아몬드 테를 따라 가운데가 두툼(위 0.11 · 아래 0.08)하고 눈꼬리로 뾰족 — 5각 단면이라 면이 각져 보석처럼"""
    tube(bm, lid_curve(True), lambda s: 0.15 * math.sin(math.pi * s) ** 0.6 + 0.014, sides=5)
    tube(bm, lid_curve(False), lambda s: 0.11 * math.sin(math.pi * s) ** 0.6 + 0.014, sides=5)


def m_eye_closed(bm):
    """감은 눈: 위 · 아래 눈꺼풀이 맞닿은 납작한 수정 렌즈 (가로 0.5 · 가운데 굵기 0.14)"""
    pts = [V(-0.5 + i / 30, 0.03 * math.sin(math.pi * i / 30), 0.05) for i in range(31)]
    tube(bm, pts, lambda s: 0.14 * math.sin(math.pi * s) ** 0.75 + 0.01, sides=6)


def m_eye_frame(bm):
    """금테: 반지름 0.5 고리 + 상하좌우 마름모 장식 받침 (위아래가 큼)"""
    tube(bm, ring_pts(0.5, 72, 0.02), 0.028, sides=6, closed=True)
    for k, (w, h) in enumerate([(0.075, 0.12), (0.12, 0.06), (0.075, 0.12), (0.12, 0.06)]):
        a = TAU * k / 4 + math.pi / 2
        c = V(math.cos(a) * 0.52, math.sin(a) * 0.52)
        vs = new_verts(bm, lambda b: puffy(b, diamond_pts(w, h, c.x, c.y), 0.04, rings=1))
        shift(bm, vs, V(0, 0, 0.03))


def m_eye_gems(bm):
    """금테 장식 위 보라 보석 4개"""
    for k in range(4):
        a = TAU * k / 4 + math.pi / 2
        c = V(math.cos(a) * 0.52, math.sin(a) * 0.52)
        s = 0.045 if k % 2 == 0 else 0.035
        vs = new_verts(bm, lambda b: puffy(b, diamond_pts(s, s * 1.4, c.x, c.y), 0.035, rings=1))
        shift(bm, vs, V(0, 0, 0.07))


def m_eye_shards(bm):
    """둘레 수정 조각 12개 (반지름 0.74, 바깥을 향한 마름모)"""
    for k in range(12):
        a = TAU * k / 12 + TAU / 24
        c = V(math.cos(a) * 0.74, math.sin(a) * 0.74)
        puffy(bm, diamond_pts(0.045, 0.085, c.x, c.y, a - math.pi / 2), 0.035, rings=1)


def m_eye_blades(bm):
    """소환 빛살 8개: 반지름 0.6 → 1.05로 뻗는 쐐기 (흰빛)"""
    for k in range(8):
        a = TAU * k / 8
        d = V(math.cos(a), math.sin(a)); s = V(-d.y, d.x)
        pts = [d * 0.6 + s * 0.035, d * 1.05 + s * 0.06, d * 1.1, d * 1.05 - s * 0.06, d * 0.6 - s * 0.035]
        puffy(bm, pts, 0.02, center=d * 0.85, rings=1)


def m_eye_glyph(bm):
    """바닥 눈 문양 (명중 자리): 아몬드 테 + 가운데 둥근 홍채"""
    pts = [almond(2 * i / 48, 0.42, 0.22) for i in range(48)]
    tube(bm, pts, 0.03, sides=5, closed=True)
    puffy(bm, polar(lambda a: 0.12, 24), 0.03, rings=1)


def m_teardrop(bm):
    """수정 눈물방울 유도탄 (+Z = 날아가는 쪽): 앞 0.2 뾰족 → 0에서 가장 굵음(0.12) → 뒤 -0.55, 6각 면"""
    prof = [(0.0, 0.2), (0.07, 0.13), (0.11, 0.04), (0.12, -0.04), (0.1, -0.16), (0.065, -0.32), (0.03, -0.46), (0.0, -0.56)]
    revolve(bm, prof, 6)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, 'X'))


def m_burst8(bm):
    """8갈래 섬광 별 (긴 것 · 짧은 것 번갈아, 반지름 0.5)"""
    def r(a):
        u = (a / TAU * 8) % 1.0
        k = int(a / TAU * 8) % 8
        tip = (1 - abs(u - 0.5) * 2) ** 3
        return 0.09 + (0.41 if k % 2 == 0 else 0.25) * tip
    puffy(bm, polar(r, 128, a0=-TAU / 16), 0.05, rings=2)


# ----- 주시자의 눈 3D (2026-12-08 사용자: 평면 말고, 고양이 등 뒤 45도에 수평으로 떠서 대상을 바라봄) -----
# 시안 아래 옆모습처럼 둥근 눈알을 두툼한 수정 눈꺼풀이 위아래로 감쌈. +Z = 시선(앞), 눈알 반지름 0.42
EYE_R = 0.42


def onball(v, R, dz=0.0):
    """XY 평면 점을 반지름 R 구 앞면에 붙임 (z = 구 표면 + 원래 z)"""
    d = R * R - v.co.x ** 2 - v.co.y ** 2
    v.co.z = math.sqrt(max(d, 0.0)) + v.co.z + dz


def sph(R, yaw_deg, el_deg):
    y, e = math.radians(yaw_deg), math.radians(el_deg)
    return V(math.sin(y) * math.cos(e) * R, math.sin(e) * R, math.cos(y) * math.cos(e) * R)


def m_eye3d_ball(bm):
    """눈알 (반지름 0.42, 16각 · 10줄)"""
    prof = [(0.0, -EYE_R)] + [(EYE_R * math.sin(math.pi * i / 10), -EYE_R * math.cos(math.pi * i / 10)) for i in range(1, 10)] + [(0.0, EYE_R)]
    revolve(bm, prof, 16)


def m_eye3d_face(bm):
    """시계 홍채: 반지름 0.17 원판을 눈알 앞면에 굽혀 붙임"""
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: 0.17, 40), 0.02, rings=2))
    for v in vs:
        onball(v, EYE_R + 0.005)


def m_eye3d_marks(bm):
    """홍채 위 시계 눈금 12 + 세로 동공 (눈알 앞면에 굽혀 붙임)"""
    def f(b):
        for k in range(12):
            a = TAU * k / 12
            L = 0.04 if k % 3 == 0 else 0.025
            box(b, V(math.cos(a) * (0.15 - L / 2), math.sin(a) * (0.15 - L / 2), 0), V(0.014 if k % 3 else 0.02, L, 0.02), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
        pts = [V(math.cos(TAU * i / 32) * 0.038 * abs(math.cos(TAU * i / 32)) ** 0.5, math.sin(TAU * i / 32) * 0.13) for i in range(32)]
        puffy(b, pts, 0.02, rings=2)
    vs = new_verts(bm, f)
    for v in vs:
        onball(v, EYE_R + 0.025)


def lid3d(el, rad, R=0.45, n=30):
    pts = [sph(R, -88 + 176 * i / n, el) for i in range(n + 1)]
    return pts, (lambda s: rad * math.sin(math.pi * s) ** 0.55 + 0.02)


def m_eye3d_lids(bm):
    """수정 눈꺼풀 위 · 아래: 눈알 위쪽(앙각 48°) · 아래쪽(-46°)을 좌우로 감싸는 두툼한 5각 관 — 눈 틈은 ±30° 정도"""
    p, r = lid3d(48, 0.17); tube(bm, p, r, sides=5)
    p, r = lid3d(-46, 0.13); tube(bm, p, r, sides=5)


def m_eye3d_closed(bm):
    """감은 눈: 위 · 아래 눈꺼풀이 가운데서 맞닿은 두툼한 수정 띠 (앙각 0)"""
    p, r = lid3d(2, 0.24, R=0.44); tube(bm, p, r, sides=6)


def m_eye3d_spikes(bm):
    """눈 둘레 수정 가시 12개: 시선 축 둘레 반지름 0.6 → 0.9로 뻗고 끝이 살짝 뒤로 젖힘"""
    for k in range(12):
        a = TAU * k / 12 + TAU / 24
        d = V(math.cos(a), math.sin(a), 0)
        L = 0.95 if k % 3 == 1 else 0.82
        spike(bm, d * 0.6 + V(0, 0, -0.02), d * L + V(0, 0, -0.14), 0.05, sides=3, twist=a)


SHELL_TH = 100   # 껍데기가 뒤 극에서 앞으로 덮는 각 (90 = 적도) — 앞쪽 홍채 · 눈꺼풀은 열어 둠


def shell_prof(R, th_deg, n=12):
    return [(R * math.sin(math.radians(th_deg) * i / n), -R * math.cos(math.radians(th_deg) * i / n)) for i in range(n + 1)]


def to_gaze(bm, vs):
    """revolve 축(+Y) → 시선 축(+Z)"""
    bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, 'X'))


def m_eye3d_shell(bm):
    """눈알 뒤 껍데기 (2026-12-08): 뒤에서 봐도 흰 공이 아니게 — 뒤 극부터 앞 10°까지 덮는 두께 있는 보라 갑주, 8쪽 골이 진 호박 모양"""
    out = shell_prof(0.47, SHELL_TH)
    inn = [(r * 0.44 / 0.47, y * 0.44 / 0.47) for r, y in reversed(out)]
    vs = new_verts(bm, lambda b: revolve(b, out + inn, 32, fn=lambda a, t: (1 + 0.05 * abs(math.cos(4 * a)), 0.0), closed=True))
    to_gaze(bm, vs)


def m_eye3d_shell_gold(bm):
    """껍데기 금 장식: 앞 가장자리 테 + 골마다 금 갈비 8줄 + 뒤 극 금 단추 + 뒤로 젖힌 금관 가시 3개"""
    def f(b):
        th = math.radians(SHELL_TH)
        tube(b, [V(math.cos(TAU * i / 48) * 0.49 * math.sin(th), math.sin(TAU * i / 48) * 0.49 * math.sin(th), -0.49 * math.cos(th)) for i in range(48)], 0.035, sides=6, closed=True)
        for k in range(8):
            a = TAU * k / 8
            pts = [V(math.cos(a) * 0.5 * math.sin(math.radians(t)), math.sin(a) * 0.5 * math.sin(math.radians(t)), -0.5 * math.cos(math.radians(t))) for t in range(14, SHELL_TH - 4, 6)]
            tube(b, pts, 0.018, sides=5)
        shift(b, new_verts(b, lambda bb: facet_ball(bb, 0.09, 3, sub=1, jit=0.05)), V(0, 0, -0.5))
        for k, (yaw, L) in enumerate(((0, 0.55), (-38, 0.42), (38, 0.42))):
            d = V(math.sin(math.radians(yaw)) * 0.6, 0.8, -0.55).normalized()
            base = V(math.sin(math.radians(yaw)) * 0.2, 0.36, -0.22)
            spike(b, base, base + d * L, 0.06, sides=4, twist=0.3 * k)
    f(bm)


# ================= 주시자의 눈 v3 (시안 g3_eye_v3, 2026-12-08): 진짜 눈알 — 혈관 · 큰 고양이눈 홍채 · 광택 · 수정 눈꺼풀 · 신경 촉수 =================
#   +Z = 홍채 쪽. 게임은 홍채를 카메라 쪽으로 돌리고 적 쪽으로만 기울임 (Unity NewSynergies.EyeStrike)
def zpol(R, th_deg, ph_deg):
    """+Z 축 기준 구면 좌표: th = +Z에서 벌어진 각, ph = 둘레 각 (0 = +X, 90 = +Y)"""
    t, f = math.radians(th_deg), math.radians(ph_deg)
    return V(math.sin(t) * math.cos(f) * R, math.sin(t) * math.sin(f) * R, math.cos(t) * R)


IRIS_R = 0.27


def m_eye4_iris(bm):
    """큰 홍채 원판 (반지름 0.27) — 눈알 앞면에 굽혀 붙임"""
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: IRIS_R, 48), 0.015, rings=3))
    for v in vs:
        onball(v, EYE_R + 0.004)


def m_eye4_streaks(bm):
    """홍채 무늬: 바깥 테 + 방사 줄무늬 28 + 가장자리 시계 눈금 12 (진보라)"""
    def f(b):
        tube(b, ring_pts(IRIS_R - 0.012, 56), 0.012, sides=5, closed=True)
        rnd = random.Random(11)
        for k in range(28):
            a = TAU * k / 28 + rnd.uniform(-0.04, 0.04)
            r0, r1 = rnd.uniform(0.07, 0.1), rnd.uniform(0.17, 0.23)
            box(b, V(math.cos(a) * (r0 + r1) / 2, math.sin(a) * (r0 + r1) / 2, 0), V(0.008, r1 - r0, 0.012), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
        for k in range(12):
            a = TAU * k / 12
            L = 0.035 if k % 3 == 0 else 0.022
            box(b, V(math.cos(a) * (IRIS_R - 0.03 - L / 2), math.sin(a) * (IRIS_R - 0.03 - L / 2), 0), V(0.016, L, 0.014), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
    vs = new_verts(bm, f)
    for v in vs:
        onball(v, EYE_R + 0.016)


def m_eye4_pupil(bm):
    """세로 고양이 동공 (폭 0.09 · 높이 0.36)"""
    pts = [V(math.cos(TAU * i / 40) * 0.045 * abs(math.cos(TAU * i / 40)) ** 0.6, math.sin(TAU * i / 40) * 0.18) for i in range(40)]
    vs = new_verts(bm, lambda b: puffy(b, pts, 0.015, rings=2))
    for v in vs:
        onball(v, EYE_R + 0.026)


def m_eye4_shine(bm):
    """젖은 광택: 홍채 왼쪽 위의 큰 흰 점 + 작은 점"""
    def f(b):
        for c, r, rg in ((V(-0.1, 0.11), 0.055, 2), (V(-0.02, 0.17), 0.022, 1)):
            puffy(b, [p + c for p in polar(lambda a: r, 16)], 0.012, center=c, rings=rg)
    vs = new_verts(bm, f)
    for v in vs:
        onball(v, EYE_R + 0.04)


def m_eye4_veins(bm):
    """혈관 9줄: 눈알 뒤에서 앞으로 구불구불 기어 와 홍채 둘레(+Z에서 55°)쯤에서 사라짐 · 가지 1~2개"""
    rnd = random.Random(5)
    R = EYE_R + 0.006
    for k in range(9):
        ph = 360 * k / 9 + rnd.uniform(-12, 12)
        th0, th1 = rnd.uniform(118, 140), rnd.uniform(52, 62)
        n = 14
        pts = []
        for i in range(n + 1):
            u = i / n
            pts.append(zpol(R, th0 + (th1 - th0) * u, ph + 9 * math.sin(u * 7 + k) + rnd.uniform(-2, 2)))
        tube(bm, pts, lambda s: 0.013 * (1 - s) + 0.004, sides=4)
        for j in range(rnd.choice((1, 2))):
            i0 = rnd.randint(4, 9)
            u0 = i0 / n
            th_a = th0 + (th1 - th0) * u0
            sgn = rnd.choice((-1, 1))
            bp = [zpol(R, th_a - 14 * v, ph + 9 * math.sin(u0 * 7 + k) + sgn * 20 * v) for v in (0, 0.25, 0.5, 0.75, 1)]
            tube(bm, bp, lambda s: 0.008 * (1 - s) + 0.003, sides=4)


def m_eye4_lids(bm):
    """수정 눈꺼풀 초승달 위 · 아래: 눈알에서 조금 떠서 홍채 위 · 아래를 감쌈 (4각 단면 = 각진 수정)"""
    def lid(el, rad):
        pts = [sph(0.5, -80 + 160 * i / 28, el) for i in range(29)]
        tube(bm, pts, lambda s: rad * math.sin(math.pi * s) ** 0.6 + 0.012, sides=4)
    lid(50, 0.1)
    lid(-48, 0.085)


def m_eye4_tendrils(bm):
    """신경 촉수 5가닥: 눈알 뒤 극 둘레에서 뒤 · 아래로 늘어지며 끝이 가늘어짐 (흔들리는 곡선)"""
    rnd = random.Random(8)
    for k in range(5):
        ph = -150 + 75 * k + rnd.uniform(-10, 10)
        base = zpol(EYE_R * 0.96, 150, ph)
        out = V(base.x, base.y, 0).normalized() if (base.x or base.y) else V(0, -1, 0)
        L = rnd.uniform(0.45, 0.6)
        pts = []
        for i in range(12):
            u = i / 11
            p = base + V(0, 0, -1) * (L * u) + out * (0.12 * u) + V(0, -1, 0) * (0.22 * u * u)
            p += out.cross(V(0, 0, 1)) * 0.05 * math.sin(u * 9 + k)
            pts.append(p)
        tube(bm, pts, lambda s: 0.04 * (1 - s) ** 0.8 + 0.008, sides=6)


# ---- 홍채 구슬탄 (시안 오른쪽 아래): 작은 보라 구 + 마젠타 홍채 + 세로 동공 + 엇갈린 고리 2개, +Z = 날아가는 쪽 ----
ORB_R = 0.18


def m_eye4_orb(bm):
    prof = [(0.0, -ORB_R)] + [(ORB_R * math.sin(math.pi * i / 8), -ORB_R * math.cos(math.pi * i / 8)) for i in range(1, 8)] + [(0.0, ORB_R)]
    revolve(bm, prof, 14)


def m_eye4_orb_iris(bm):
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: 0.13, 28), 0.01, rings=2))
    for v in vs:
        onball(v, ORB_R + 0.004)


def m_eye4_orb_slit(bm):
    pts = [V(math.cos(TAU * i / 24) * 0.028 * abs(math.cos(TAU * i / 24)) ** 0.6, math.sin(TAU * i / 24) * 0.1) for i in range(24)]
    vs = new_verts(bm, lambda b: puffy(b, pts, 0.01, rings=1))
    for v in vs:
        onball(v, ORB_R + 0.014)


def m_eye4_orb_rings(bm):
    """엇갈린 고리 2개 (반지름 0.28): 날아가는 축(Z)을 품은 판을 Z 둘레로 ±35° 돌려 X자로 겹침"""
    for tilt in (35, -35):
        vs = new_verts(bm, lambda b: tube(b, ring_pts(0.28, 40), 0.016, sides=5, closed=True))
        bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, 'X'))
        bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(tilt), 3, 'Z'))


# ================= 주시자의 눈 v4 (시안 g3_eye_v4, 2026-12-08): 고대의 우주적 눈 — 눈꺼풀 없음 =================
#   갈라진 검보라 공허 눈알 + 마젠타 빛 틈 · 별 반점, 보라 · 마젠타 · 연분홍 겹 홍채 + 들쭉날쭉한 세로 균열 동공,
#   눈알 둘레 살 고리 + 뼈 가시 12, 아래로 늘어진 빨판 촉수 7. 허공 균열(rift)에서 나왔다가 다시 빨려 들어감
def sph_walk(rnd, th0, ph0, steps, step_deg, avoid=40):
    """구면 위를 지그재그로 걷는 균열 경로 (+Z에서 avoid° 안 = 홍채 자리는 피함)"""
    th, ph = th0, ph0
    ang = rnd.uniform(0, 360)
    pts = [(th, ph)]
    for i in range(steps):
        ang += rnd.choice((-1, 1)) * rnd.uniform(25, 60)
        th += math.cos(math.radians(ang)) * step_deg
        ph += math.sin(math.radians(ang)) * step_deg / max(0.3, math.sin(math.radians(th)))
        th = min(175, max(avoid + 4, th))
        pts.append((th, ph))
    return pts


def m_eye5_cracks(bm):
    """빛 틈 16줄 (+ 가지): 눈알 표면을 지그재그로 가로지르는 마젠타 금"""
    rnd = random.Random(21)
    R = EYE_R + 0.006
    for k in range(16):
        path = sph_walk(rnd, rnd.uniform(55, 165), rnd.uniform(0, 360), rnd.randint(5, 8), 11)
        tube(bm, [zpol(R, a, b) for a, b in path], lambda s: 0.016 * (1 - s) + 0.006, sides=4)
        if rnd.random() < 0.6:
            i0 = rnd.randint(1, len(path) - 2)
            br = sph_walk(rnd, path[i0][0], path[i0][1], 3, 9)
            tube(bm, [zpol(R, a, b) for a, b in br], lambda s: 0.01 * (1 - s) + 0.004, sides=4)


def m_eye5_stars(bm):
    """공허 속 별 반점 40: 작은 4각 별 조각 (홍채 밖)"""
    rnd = random.Random(33)
    for k in range(40):
        th, ph = rnd.uniform(48, 170), rnd.uniform(0, 360)
        p = zpol(EYE_R + 0.008, th, ph)
        n = p.normalized()
        sz = rnd.uniform(0.012, 0.024)
        vs = new_verts(bm, lambda b: puffy(b, [V(math.cos(TAU * i / 8) * sz * (1 if i % 2 == 0 else 0.4), math.sin(TAU * i / 8) * sz * (1 if i % 2 == 0 else 0.4)) for i in range(8)], 0.006, rings=1))
        rot = V(0, 0, 1).rotation_difference(n).to_matrix()
        bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=rot)
        shift(bm, vs, p)


def iris_disc(bm, r, dz, n=48):
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: r, n), 0.012, rings=3))
    for v in vs:
        onball(v, EYE_R + dz)


def m_eye5_iris_outer(bm):
    iris_disc(bm, 0.31, 0.004)


def m_eye5_iris_mid(bm):
    iris_disc(bm, 0.235, 0.014)


def m_eye5_iris_inner(bm):
    iris_disc(bm, 0.15, 0.024, 40)


def m_eye5_ridges(bm):
    """홍채 겹 고리의 방사 골 36 + 고리 경계 2줄 (진보라)"""
    def f(b):
        rnd = random.Random(4)
        for k in range(36):
            a = TAU * k / 36 + rnd.uniform(-0.03, 0.03)
            r0, r1 = 0.245, rnd.uniform(0.28, 0.3)
            box(b, V(math.cos(a) * (r0 + r1) / 2, math.sin(a) * (r0 + r1) / 2, 0), V(0.009, r1 - r0, 0.012), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
        for r in (0.235, 0.15):
            tube(b, ring_pts(r, 48), 0.008, sides=4, closed=True)
    vs = new_verts(bm, f)
    for v in vs:
        onball(v, EYE_R + 0.03)


def m_eye5_pupil(bm):
    """들쭉날쭉한 세로 균열 동공 (높이 0.34 · 폭 0.1): 가장자리가 톱니"""
    N = 44
    pts = []
    for i in range(N):
        a = TAU * i / N
        y = 0.17 * math.cos(a)
        w = 0.05 * math.sin(a) * (1 - (y / 0.17) ** 2) ** 0.5 * 1.4
        jag = 1.0 + (0.45 if i % 2 == 0 else -0.25)
        pts.append(V(w * jag, y))
    vs = new_verts(bm, lambda b: puffy(b, pts, 0.012, rings=2))
    for v in vs:
        onball(v, EYE_R + 0.04)


def m_eye5_socket(bm):
    """살 고리: 눈알 둘레(적도 조금 뒤)를 감싸는 마디진 두툼한 관"""
    tube(bm, ring_pts(0.45, 64, z=-0.06), lambda s: 0.06 + 0.018 * abs(math.sin(s * math.pi * 18)), sides=8, closed=True)


def m_eye5_spines(bm):
    """뼈 가시 12: 살 고리에서 바깥 · 살짝 앞으로 뻗음 (큰 것 · 작은 것 번갈아)"""
    for k in range(12):
        a = TAU * k / 12 + TAU / 24
        d = V(math.cos(a), math.sin(a), 0)
        L = 0.36 if k % 2 == 0 else 0.24
        base = d * 0.47 + V(0, 0, -0.04)
        spike(bm, base, base + (d + V(0, 0, 0.35)).normalized() * L, 0.06 if k % 2 == 0 else 0.045, sides=4, twist=a)


TENT_ANG = [-160, -138, -116, -90, -64, -42, -20]


def tentacle_pts(k):
    rnd = random.Random(50 + k)
    a = math.radians(TENT_ANG[k])
    out = V(math.cos(a), math.sin(a), 0)
    base = out * 0.45 + V(0, 0, -0.1)
    L = rnd.uniform(0.75, 1.0)
    curl = rnd.choice((-1, 1))
    pts = []
    n = 16
    for i in range(n):
        u = i / (n - 1)
        p = base + V(0, -1, 0) * (L * u) + out * (0.25 * u) + V(0, 0, -0.25 * u)
        side = out.cross(V(0, 0, 1))
        p += side * curl * (0.18 * u * u * u + 0.04 * math.sin(u * 6 + k))   # 끝이 말림
        pts.append(p)
    return pts


def m_eye5_tentacles(bm):
    """촉수 7: 살 고리 아래쪽에서 늘어져 뒤 · 바깥으로 흐르고 끝이 옆으로 말림"""
    for k in range(len(TENT_ANG)):
        tube(bm, tentacle_pts(k), lambda s: 0.075 * (1 - s) ** 0.9 + 0.012, sides=7)


def m_eye5_suckers(bm):
    """빨판: 촉수 앞(카메라 · +Z 쪽) 면을 따라 작은 원판 (마젠타)"""
    for k in range(len(TENT_ANG)):
        pts = tentacle_pts(k)
        for i in range(2, 14, 2):
            tan = (pts[i + 1] - pts[i - 1]).normalized()
            n = tan.cross(V(1, 0, 0))
            if n.length < 1e-3:
                n = V(0, 0, 1)
            n.normalize()
            if n.z < 0:
                n = -n
            r = (0.075 * (1 - i / 15) ** 0.9 + 0.012)
            sz = r * 0.55
            vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: sz, 10), sz * 0.35, rings=1))
            rot = V(0, 0, 1).rotation_difference(n).to_matrix()
            bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=rot)
            shift(bm, vs, pts[i] + n * r * 0.85)


# ---- 허공 균열 (원점 = 균열 가운데, XY 판 · +Z = 눈이 나오는 쪽): 세로로 긴 톱니 렌즈 ----
def rift_outline(n=40):
    rnd = random.Random(9)
    pts = []
    for i in range(n):
        a = TAU * i / n
        y = 0.95 * math.cos(a)
        x = 0.62 * math.sin(a) * abs(math.sin(a)) ** 0.35
        k = 1.0 + (0.22 if i % 2 == 0 else -0.08) + rnd.uniform(-0.06, 0.06)
        pts.append(V(x * k, y * (1 + (0.05 if i % 2 == 0 else 0))))
    return pts


def m_eye5_rift(bm):
    """균열 속 공허 (짙은 판)"""
    puffy(bm, rift_outline(), 0.02, rings=2)
    shift(bm, list(bm.verts), V(0, 0, -0.02))


def m_eye5_rift_edge(bm):
    """균열 테두리: 톱니 외곽을 따르는 빛 관 + 바깥으로 튄 금 6줄"""
    pts = rift_outline()
    tube(bm, [p * 1.01 for p in pts], 0.035, sides=5, closed=True)
    rnd = random.Random(12)
    for k in range(6):
        p0 = pts[rnd.randrange(len(pts))]
        d = V(p0.x, p0.y, 0).normalized()
        q = [p0, p0 + d * 0.12 + V(rnd.uniform(-0.05, 0.05), rnd.uniform(-0.05, 0.05), 0), p0 + d * 0.24 + V(rnd.uniform(-0.08, 0.08), rnd.uniform(-0.08, 0.08), 0)]
        tube(bm, q, lambda s: 0.022 * (1 - s) + 0.005, sides=4)


def m_eye5_rift_shards(bm):
    """균열 둘레에 떠 있는 공허 수정 조각 8"""
    rnd = random.Random(14)
    for k in range(8):
        a = TAU * k / 8 + rnd.uniform(-0.3, 0.3)
        c = V(math.cos(a) * rnd.uniform(0.75, 0.95), math.sin(a) * rnd.uniform(1.0, 1.2), rnd.uniform(-0.1, 0.15))
        vs = new_verts(bm, lambda b: facet_ball(b, rnd.uniform(0.04, 0.07), k, sub=1, squash=(0.6, 1.4, 0.6), jit=0.15))
        bmesh.ops.rotate(bm, verts=vs, cent=(0, 0, 0), matrix=Matrix.Rotation(rnd.uniform(0, TAU), 3, 'Z'))
        shift(bm, vs, c)


# ---- 공허 구슬탄: 갈라진 검은 구 + 마젠타 금 + 마젠타 균열 동공 (+ v3 고리 재사용) ----
def m_eye5_orb_cracks(bm):
    rnd = random.Random(61)
    R = ORB_R + 0.004
    for k in range(7):
        path = sph_walk(rnd, rnd.uniform(60, 160), rnd.uniform(0, 360), 4, 18, avoid=35)
        tube(bm, [zpol(R, a, b) for a, b in path], lambda s: 0.01 * (1 - s) + 0.004, sides=4)


def m_eye5_orb_slit(bm):
    N = 28
    pts = []
    for i in range(N):
        a = TAU * i / N
        y = 0.12 * math.cos(a)
        w = 0.035 * math.sin(a) * (1 - (y / 0.12) ** 2) ** 0.5 * 1.4
        pts.append(V(w * (1.4 if i % 2 == 0 else 0.8), y))
    vs = new_verts(bm, lambda b: puffy(b, pts, 0.012, rings=1))
    for v in vs:
        onball(v, ORB_R + 0.008)


# ================= 공전 (시안 g3_orbit) =================
def m_planet(bm):
    """작은 행성 탄: 각진 보석 공 (반지름 0.25)"""
    facet_ball(bm, 0.25, 7, sub=1, jit=0.1)


def m_planet_ring(bm):
    """행성 고리 (XY 평면, 반지름 0.36, 굵기 0.035, 6각 단면) — 프리팹에서 기울임"""
    tube(bm, ring_pts(0.36, 48), 0.035, sides=6, closed=True)


def m_orrery(bm):
    """천구 고리 (XY 평면 → 바닥에 눕힘, 반지름 1): 금 고리 + 4방 블록 눈금"""
    tube(bm, ring_pts(1.0, 96), 0.045, sides=6, closed=True)
    for k in range(4):
        a = TAU * k / 4
        box(bm, V(math.cos(a), math.sin(a), 0), V(0.16, 0.1, 0.14), Matrix.Rotation(a, 3, 'Z'))


def m_orrery_dash(bm):
    """천구 안쪽 점선 (반지름 0.88, 짧은 막대 32개)"""
    for k in range(32):
        a = TAU * (k + 0.5) / 32
        box(bm, V(math.cos(a) * 0.88, math.sin(a) * 0.88, 0), V(0.022, 0.09, 0.02), Matrix.Rotation(a, 3, 'Z'))


def m_reticle(bm):
    """명중 조준 고리: 반지름 0.5 고리를 4조각으로 끊고 끊긴 자리마다 안쪽 눈금"""
    for k in range(4):
        a0 = TAU * k / 4 + 0.22
        pts = [V(math.cos(a0 + (TAU / 4 - 0.44) * i / 16) * 0.5, math.sin(a0 + (TAU / 4 - 0.44) * i / 16) * 0.5) for i in range(17)]
        tube(bm, pts, 0.03, sides=5)
        a = TAU * k / 4
        box(bm, V(math.cos(a) * 0.45, math.sin(a) * 0.45, 0), V(0.03, 0.12, 0.03), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))


def m_gem_chip(bm):
    """작은 수정 부스러기 (각진 공을 납작 · 길게)"""
    facet_ball(bm, 0.2, 13, sub=1, squash=(0.7, 1.3, 0.6), jit=0.25)


# ================= 에퀴녹스 (시안 g3_equinox) =================
def m_sun_rays(bm):
    """해 불꽃잎 12장: 반지름 0.22 원판에서 뾰족한 잎이 0.5까지, 끝이 한쪽으로 휨 · 두툼한 단면"""
    def r(a):
        u = (a / TAU * 12) % 1.0
        k = int(a / TAU * 12) % 12
        tip = (1 - abs(u - 0.5) * 2) ** 0.85
        return 0.22 + (0.28 if k % 2 == 0 else 0.2) * tip
    pts = []
    for i in range(192):
        a = TAU * i / 192
        rr = r(a)
        a2 = a + 0.12 * (rr - 0.22) / 0.28
        pts.append(V(math.cos(a2) * rr, math.sin(a2) * rr))
    puffy(bm, pts, 0.07, rings=3)


def m_sun_disc(bm):
    """해 얼굴: 12각 보석 원판 (반지름 0.25), 불꽃잎 앞"""
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: 0.25, 12), 0.09, rings=3))
    shift(bm, vs, V(0, 0, 0.05))


def m_moon_body(bm):
    """초승달 돌 (XY 평면, 앞 +Z): 바깥 반지름 0.45 · 안쪽 원을 오른쪽으로 비켜 깎은 두툼한 달 (8각 단면 관을 엮음)"""
    n = 40
    pts = []
    for i in range(n + 1):
        s = i / n
        a = math.radians(-118 + 236 * s)
        pts.append(V(-math.cos(a) * 0.36 + 0.06, math.sin(a) * 0.42, 0))
    tube(bm, pts, lambda s: 0.15 * math.sin(math.pi * s) ** 0.8 + 0.006, sides=8)


def m_moon_craters(bm):
    """달 구멍 5개 (짙은 하늘빛 납작 원판, 달 앞면에 박힘)"""
    for (a, rr, s) in [(-60, 0.36, 0.05), (-15, 0.38, 0.04), (20, 0.37, 0.055), (55, 0.34, 0.035), (85, 0.3, 0.03)]:
        t = math.radians(a)
        c = V(-math.cos(t) * 0.36 + 0.06, math.sin(t) * 0.42 * (rr / 0.36), 0.11)
        vs = new_verts(bm, lambda b: puffy(b, polar(lambda q: s, 12), 0.015, rings=1))
        shift(bm, vs, c)


def m_eclipse_disc(bm):
    """일식 검은 원판 (반지름 0.5) — 해 코로나 앞"""
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda a: 0.5, 48), 0.06, rings=2))
    shift(bm, vs, V(0, 0, 0.1))


def m_half_disc(bm):
    """바닥 반원판 (반지름 1, 오른쪽 반 +X) — 낮(금) · 밤(파랑) 두 장으로 원을 나눔"""
    pts = [V(0, -1.0)] + [V(math.cos(-math.pi / 2 + math.pi * i / 36), math.sin(-math.pi / 2 + math.pi * i / 36)) for i in range(1, 36)] + [V(0, 1.0)]
    puffy(bm, pts, 0.025, center=V(0.45, 0), rings=2)


def m_spike_rim(bm):
    """바닥 원 둘레 가시 테 (반지름 1.0 고리 + 바깥으로 짧은 가시 36개)"""
    tube(bm, ring_pts(1.0, 96), 0.03, sides=5, closed=True)
    for k in range(36):
        a = TAU * k / 36
        d = V(math.cos(a), math.sin(a))
        L = 0.16 if k % 2 == 0 else 0.1
        spike(bm, d * 1.0, d * (1.0 + L), 0.035, sides=3)


def m_star_small(bm):
    """작은 4갈래 별 문양 (반지름 0.5, 납작)"""
    def r(a):
        u = (a / TAU * 4) % 1.0
        return 0.1 + 0.4 * (1 - abs(u - 0.5) * 2) ** 3
    puffy(bm, polar(r, 64, a0=-TAU / 8), 0.04, rings=2)


def m_dome_edges(bm):
    """수정 돔 테 (반지름 1 반구, 이코스피어 분할 2의 위쪽 모서리를 굵은 관으로)"""
    tmp = bmesh.new()
    res = bmesh.ops.create_icosphere(tmp, subdivisions=2, radius=1.0)
    edges = []
    for e in tmp.edges:
        a, b = e.verts[0].co.copy(), e.verts[1].co.copy()
        # Unity Y 위 = 이코스피어 z → (x, z, y)로 바꿔 씀
        A, B = V(a.x, a.z, a.y), V(b.x, b.z, b.y)
        if A.y >= -0.05 and B.y >= -0.05:
            edges.append((A, B))
    tmp.free()
    for A, B in edges:
        A2 = V(A.x, max(A.y, 0.0), A.z); B2 = V(B.x, max(B.y, 0.0), B.z)
        pts = [A2.lerp(B2, i / 6) for i in range(7)]
        pts = [p.normalized() * 1.0 if p.length > 1e-3 else p for p in pts]
        tube(bm, pts, 0.022, sides=4)


def m_dome_glass(bm):
    """수정 돔 면 (반지름 0.98 반구, 각진 면) — 반투명 빛 재질"""
    res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.98)
    for v in res["verts"]:
        v.co = Vector((v.co.x, v.co.z, v.co.y))
    kill = [v for v in bm.verts if v.co.y < -0.2]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    for v in bm.verts:
        if v.co.y < 0:
            v.co.y = 0.0


def m_clock_hands(bm):
    """시곗바늘 둘 (XY 평면, 위 +Y = 긴 바늘) + 가운데 축 — 돔 안 · 지연 다이얼"""
    def needle(angle_deg, L, w):
        a = math.radians(angle_deg)
        d = V(math.cos(a), math.sin(a)); s = V(-d.y, d.x)
        pts = [d * (-0.08), s * w + d * (L * 0.2), d * L, -s * w + d * (L * 0.2)]
        puffy(bm, pts, 0.045, center=d * (L * 0.22), rings=1)
    needle(90, 0.5, 0.06)
    needle(-35, 0.32, 0.07)
    puffy(bm, polar(lambda a: 0.07, 16), 0.06)


# ================= 플래시백 (시안 g3_flashback) =================
def octagon(r, z=0.0):
    return [V(math.cos(TAU * k / 8 + TAU / 16) * r, math.sin(TAU * k / 8 + TAU / 16) * r, z) for k in range(8)]


def m_medal_rim(bm):
    """추억 메달 테: 팔각 굵은 테 (반지름 0.45, 6각 단면)"""
    tube(bm, octagon(0.43), 0.075, sides=6, closed=True)


def m_medal_face(bm):
    """추억 메달 얼굴: 팔각 판 (반지름 0.4, 크림빛)"""
    puffy(bm, octagon(0.4), 0.04, rings=2)


def m_medal_marks(bm):
    """메달 시계 눈금 4개 + 바늘 둘 (짙은 자주)"""
    for k in range(4):
        a = TAU * k / 4
        box(bm, V(math.cos(a) * 0.28, math.sin(a) * 0.28, 0.06), V(0.03, 0.08, 0.02), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
    for ang, L in [(90, 0.22), (20, 0.18)]:
        a = math.radians(ang)
        d = V(math.cos(a), math.sin(a))
        tube(bm, [V(0, 0, 0.07), V(d.x * L, d.y * L, 0.07)], 0.025, sides=5)
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda q: 0.05, 12), 0.03, rings=1))
    shift(bm, vs, V(0, 0, 0.07))


def photo_quad(seed):
    rnd = random.Random(seed)
    base = [(-0.5, -0.36), (0.5, -0.36), (0.5, 0.36), (-0.5, 0.36)]
    pts = [V(x + rnd.uniform(-0.04, 0.04), y + rnd.uniform(-0.04, 0.04)) for x, y in base]
    # 한 귀퉁이를 찢어 낸 듯 비스듬히 자름
    c = rnd.randrange(4)
    p0, p1, p2 = pts[c - 1], pts[c], pts[(c + 1) % 4]
    cut = [p1.lerp(p0, rnd.uniform(0.3, 0.5)), p1.lerp(p2, rnd.uniform(0.3, 0.5))]
    return pts[:c] + cut + pts[c + 1:]


def m_photo_rim(seed):
    def f(bm):
        poly = photo_quad(seed)
        tube(bm, [V(p.x, p.y, 0) for p in poly], 0.05, sides=4, closed=True)
    return f


def m_photo_pic(seed):
    def f(bm):
        poly = photo_quad(seed)
        c = sum(poly, V(0, 0)) / len(poly)
        inner = [c.lerp(p, 0.86) for p in poly]
        puffy(bm, inner, 0.022, center=c, rings=1)
    return f


def m_petals(bm):
    """꽃잎 폭발 8장: 뾰족한 수정 꽃잎 (반지름 0.12 → 0.5), 두툼"""
    def r(a):
        u = (a / TAU * 8) % 1.0
        return 0.12 + 0.38 * (1 - abs(u - 0.5) * 2) ** 0.75
    puffy(bm, polar(r, 128), 0.08, rings=3)


def m_petal_core(bm):
    """꽃잎 가운데 흰 빛살 8줄 (가늘고 뾰족, 꽃잎 앞)"""
    for k in range(8):
        a = TAU * (k + 0.5) / 8
        d = V(math.cos(a), math.sin(a)); s = V(-d.y, d.x)
        vs = new_verts(bm, lambda b: puffy(b, [d * 0.02 + s * 0.04, d * 0.4, d * 0.02 - s * 0.04, -d * 0.02], 0.02, center=d * 0.12, rings=1))
        shift(bm, vs, V(0, 0, 0.09))


def m_film_frame(bm):
    """필름 액자: 네모 테 (반 0.5, 4각 단면 굵게)"""
    sq = [V(-0.5, -0.5), V(0.5, -0.5), V(0.5, 0.5), V(-0.5, 0.5)]
    tube(bm, sq, 0.05, sides=4, closed=True)


def m_film_band(bm):
    """필름 띠 고리 (바닥, 반지름 0.85~1.0 납작한 띠)"""
    n = 64
    outer = [V(math.cos(TAU * i / n) * 1.0, math.sin(TAU * i / n) * 1.0) for i in range(n)]
    inner = [V(math.cos(TAU * i / n) * 0.8, math.sin(TAU * i / n) * 0.8) for i in range(n)]
    t = 0.03
    ov = [bm.verts.new((p.x, p.y, t)) for p in outer] + [bm.verts.new((p.x, p.y, -t)) for p in outer]
    iv = [bm.verts.new((p.x, p.y, t)) for p in inner] + [bm.verts.new((p.x, p.y, -t)) for p in inner]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ov[i], ov[j], iv[j], iv[i]))                      # 앞
        bm.faces.new((iv[n + i], iv[n + j], ov[n + j], ov[n + i]))      # 뒤
        bm.faces.new((ov[j], ov[i], ov[n + i], ov[n + j]))              # 바깥 벽
        bm.faces.new((iv[i], iv[j], iv[n + j], iv[n + i]))              # 안 벽


def m_film_holes(bm):
    """필름 구멍 24개 (띠 앞면에 박힌 짙은 네모)"""
    for k in range(24):
        a = TAU * k / 24
        box(bm, V(math.cos(a) * 0.9, math.sin(a) * 0.9, 0.03), V(0.09, 0.08, 0.02), Matrix.Rotation(a, 3, 'Z'))


# ================= 종착역 지연 전이 (시안 g3_delay) =================
def m_watch_case(bm):
    """회중시계 금 케이스: 굵은 둥근 테 (반지름 0.42) + 위 꼭지 + 고리"""
    tube(bm, ring_pts(0.42, 48), 0.07, sides=8, closed=True)
    box(bm, V(0, 0.52, 0), V(0.1, 0.12, 0.1))
    tube(bm, [V(math.cos(TAU * i / 24) * 0.1, 0.66 + math.sin(TAU * i / 24) * 0.08, 0) for i in range(24)], 0.025, sides=6, closed=True)


def m_watch_face(bm):
    """회중시계 얼굴 (반지름 0.38 크림빛 판)"""
    puffy(bm, polar(lambda a: 0.38, 40), 0.04, rings=2)


def m_watch_marks(bm):
    """회중시계 눈금 12개 + 바늘 (짙은 청동)"""
    for k in range(12):
        a = TAU * k / 12
        L = 0.08 if k % 3 == 0 else 0.05
        box(bm, V(math.cos(a) * (0.32 - L / 2), math.sin(a) * (0.32 - L / 2), 0.05), V(0.025, L, 0.02), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))
    a = math.radians(40)
    d = V(math.cos(a), math.sin(a)); s = V(-d.y, d.x)
    vs = new_verts(bm, lambda b: puffy(b, [-d * 0.05, s * 0.04 + d * 0.06, d * 0.27, -s * 0.04 + d * 0.06], 0.025, center=d * 0.06, rings=1))
    shift(bm, vs, V(0, 0, 0.06))
    vs = new_verts(bm, lambda b: puffy(b, polar(lambda q: 0.045, 12), 0.03, rings=1))
    shift(bm, vs, V(0, 0, 0.065))


def rail_y(z):
    return 0.9 * math.sin(math.pi * z)


def m_rail_bars(bm):
    """공중 레일 (원점 → +Z 1, 가운데가 0.9 솟은 아치): 금빛 레일 두 줄 (x ±0.16, 4각 단면)"""
    for x in (-0.16, 0.16):
        pts = [V(x, rail_y(i / 40), i / 40) for i in range(41)]
        tube(bm, pts, 0.03, sides=4)


def m_rail_ties(bm):
    """레일 침목 (짙은 갈색 각목 14개, 레일 아래)"""
    for k in range(14):
        z = (k + 0.5) / 14
        y = rail_y(z) - 0.035
        slope = math.atan2(0.9 * math.pi * math.cos(math.pi * z), 1.0)
        box(bm, V(0, y, z), V(0.5, 0.04, 0.05), Matrix.Rotation(-slope, 3, 'X'))


def m_dial_ring(bm):
    """바닥 시계 다이얼 (XY → 바닥, 반지름 1): 굵은 금 테 + 눈금 12개"""
    tube(bm, ring_pts(1.0, 96), 0.05, sides=6, closed=True)
    tube(bm, ring_pts(0.78, 96), 0.02, sides=5, closed=True)
    for k in range(12):
        a = TAU * k / 12
        L = 0.16 if k % 3 == 0 else 0.1
        box(bm, V(math.cos(a) * (0.94 - L / 2), math.sin(a) * (0.94 - L / 2), 0), V(0.05 if k % 3 == 0 else 0.035, L, 0.04), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))


def m_dial_hand(bm):
    """다이얼 바늘 (XY, 원점에서 +Y로 0.85, 화살 끝) + 축"""
    pts = [V(-0.05, -0.12), V(0.05, -0.12), V(0.045, 0.62), V(0.11, 0.6), V(0, 0.86), V(-0.11, 0.6), V(-0.045, 0.62)]
    slab(bm, pts, 0.03)
    puffy(bm, polar(lambda a: 0.1, 16), 0.05, rings=1)


def m_bell(bm):
    """종 모양 충격파 (축 +Y, 아래 열림): 바닥 반지름 0.5 · 높이 0.8 · 얇은 껍질 + 위 손잡이"""
    prof = [(0.5, 0.0), (0.46, 0.06), (0.36, 0.2), (0.33, 0.4), (0.3, 0.58), (0.22, 0.72), (0.1, 0.79), (0.0, 0.8)]
    inner = [(r * 0.9, y * 0.95) for r, y in reversed(prof[:-1])]
    revolve(bm, prof + [(0.0, 0.8)][:0] + inner, 24, closed=True)
    tube(bm, [V(math.cos(TAU * i / 20) * 0.08, 0.86 + math.sin(TAU * i / 20) * 0.07, 0) for i in range(20)], 0.022, sides=6, closed=True)


def m_gear_bit(bm):
    """톱니바퀴 조각 (XY, 90° 호, 반지름 0.3~0.42 + 톱니 3개)"""
    n = 16
    a0, a1 = 0.0, math.pi / 2
    outer = [V(math.cos(a0 + (a1 - a0) * i / n) * 0.36, math.sin(a0 + (a1 - a0) * i / n) * 0.36) for i in range(n + 1)]
    inner = [V(math.cos(a1 - (a1 - a0) * i / n) * 0.22, math.sin(a1 - (a1 - a0) * i / n) * 0.22) for i in range(n + 1)]
    slab(bm, outer + inner, 0.05)
    for k in range(3):
        a = a0 + (a1 - a0) * (k + 0.5) / 3
        box(bm, V(math.cos(a) * 0.41, math.sin(a) * 0.41, 0), V(0.09, 0.1, 0.1), Matrix.Rotation(a - math.pi / 2, 3, 'Z'))


# ================= 목록 · 미리보기 =================
SHAPES = [
    ("fx_n_g3_eye_sclera", m_eye_sclera), ("fx_n_g3_eye_face", m_eye_face), ("fx_n_g3_eye_marks", m_eye_marks), ("fx_n_g3_eye_lids", m_eye_lids),
    ("fx_n_g3_eye_closed", m_eye_closed), ("fx_n_g3_eye_frame", m_eye_frame), ("fx_n_g3_eye_gems", m_eye_gems), ("fx_n_g3_eye_shards", m_eye_shards),
    ("fx_n_g3_eye_blades", m_eye_blades), ("fx_n_g3_eye_glyph", m_eye_glyph), ("fx_n_g3_teardrop", m_teardrop), ("fx_n_g3_burst8", m_burst8),
    ("fx_n_g3_eye3d_ball", m_eye3d_ball), ("fx_n_g3_eye3d_face", m_eye3d_face), ("fx_n_g3_eye3d_marks", m_eye3d_marks), ("fx_n_g3_eye3d_lids", m_eye3d_lids),
    ("fx_n_g3_eye3d_closed", m_eye3d_closed), ("fx_n_g3_eye3d_spikes", m_eye3d_spikes),
    ("fx_n_g3_eye3d_shell", m_eye3d_shell), ("fx_n_g3_eye3d_shell_gold", m_eye3d_shell_gold),
    ("fx_n_g3_eye4_iris", m_eye4_iris), ("fx_n_g3_eye4_streaks", m_eye4_streaks), ("fx_n_g3_eye4_pupil", m_eye4_pupil), ("fx_n_g3_eye4_shine", m_eye4_shine),
    ("fx_n_g3_eye4_veins", m_eye4_veins), ("fx_n_g3_eye4_lids", m_eye4_lids), ("fx_n_g3_eye4_tendrils", m_eye4_tendrils),
    ("fx_n_g3_eye5_cracks", m_eye5_cracks), ("fx_n_g3_eye5_stars", m_eye5_stars), ("fx_n_g3_eye5_iris_outer", m_eye5_iris_outer),
    ("fx_n_g3_eye5_iris_mid", m_eye5_iris_mid), ("fx_n_g3_eye5_iris_inner", m_eye5_iris_inner), ("fx_n_g3_eye5_ridges", m_eye5_ridges),
    ("fx_n_g3_eye5_pupil", m_eye5_pupil), ("fx_n_g3_eye5_socket", m_eye5_socket), ("fx_n_g3_eye5_spines", m_eye5_spines),
    ("fx_n_g3_eye5_tentacles", m_eye5_tentacles), ("fx_n_g3_eye5_suckers", m_eye5_suckers), ("fx_n_g3_eye5_rift", m_eye5_rift),
    ("fx_n_g3_eye5_rift_edge", m_eye5_rift_edge), ("fx_n_g3_eye5_rift_shards", m_eye5_rift_shards), ("fx_n_g3_eye5_orb_cracks", m_eye5_orb_cracks),
    ("fx_n_g3_eye5_orb_slit", m_eye5_orb_slit),
    ("fx_n_g3_eye4_orb", m_eye4_orb), ("fx_n_g3_eye4_orb_iris", m_eye4_orb_iris), ("fx_n_g3_eye4_orb_slit", m_eye4_orb_slit), ("fx_n_g3_eye4_orb_rings", m_eye4_orb_rings),
    ("fx_n_g3_planet", m_planet), ("fx_n_g3_planet_ring", m_planet_ring), ("fx_n_g3_orrery", m_orrery), ("fx_n_g3_orrery_dash", m_orrery_dash),
    ("fx_n_g3_reticle", m_reticle), ("fx_n_g3_gem_chip", m_gem_chip),
    ("fx_n_g3_sun_rays", m_sun_rays), ("fx_n_g3_sun_disc", m_sun_disc), ("fx_n_g3_moon_body", m_moon_body), ("fx_n_g3_moon_craters", m_moon_craters),
    ("fx_n_g3_eclipse", m_eclipse_disc), ("fx_n_g3_half_disc", m_half_disc), ("fx_n_g3_spike_rim", m_spike_rim), ("fx_n_g3_star_small", m_star_small),
    ("fx_n_g3_dome_edges", m_dome_edges), ("fx_n_g3_dome_glass", m_dome_glass), ("fx_n_g3_clock_hands", m_clock_hands),
    ("fx_n_g3_medal_rim", m_medal_rim), ("fx_n_g3_medal_face", m_medal_face), ("fx_n_g3_medal_marks", m_medal_marks),
    ("fx_n_g3_photo_rim_0", m_photo_rim(3)), ("fx_n_g3_photo_pic_0", m_photo_pic(3)), ("fx_n_g3_photo_rim_1", m_photo_rim(8)), ("fx_n_g3_photo_pic_1", m_photo_pic(8)),
    ("fx_n_g3_petals", m_petals), ("fx_n_g3_petal_core", m_petal_core), ("fx_n_g3_film_frame", m_film_frame), ("fx_n_g3_film_band", m_film_band), ("fx_n_g3_film_holes", m_film_holes),
    ("fx_n_g3_watch_case", m_watch_case), ("fx_n_g3_watch_face", m_watch_face), ("fx_n_g3_watch_marks", m_watch_marks),
    ("fx_n_g3_rail_bars", m_rail_bars), ("fx_n_g3_rail_ties", m_rail_ties), ("fx_n_g3_dial_ring", m_dial_ring), ("fx_n_g3_dial_hand", m_dial_hand),
    ("fx_n_g3_bell", m_bell), ("fx_n_g3_gear_bit", m_gear_bit),
]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

# 주시자의 눈 촉수 뼈대 경로 (2026-12-08 사용자: 리깅해서 촉수로 균열을 비집고 나오게) → Unity 빌더가 뼈 · 스킨 가중치를 입힘
#   촉수 k마다 경로 점 16개 (Unity 좌표, 눈 원점) + 굵기 식 r(s) = 0.075 (1 - s)^0.9 + 0.012 · 빨판은 경로 점 2, 4, … 12 자리
def dump_tentacle_chains():
    import json
    out = {"radius": [0.075, 0.9, 0.012], "chains": [[[p.x, p.y, p.z] for p in tentacle_pts(k)] for k in range(len(TENT_ANG))]}
    path = os.path.join(HERE, "specs", "eye5_tentacle_chains.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(out, f, indent=1)
    print("chains ->", path)


dump_tentacle_chains()
if ONLY == ["chains"]:
    sys.exit(0)
made = []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
    made.append(name)

# 미리보기: 모형별로 겹쳐 놓고 색을 입혀 정면(+Z = 블렌더 -Y 쪽)에서 찍음 — 시안과 나란히 비교
COL = {
    "sclera": (0.97, 0.95, 1.0), "face": (1.0, 0.96, 0.88), "marks": (0.25, 0.12, 0.45), "lids": (0.6, 0.42, 1.0), "closed": (0.6, 0.42, 1.0),
    "frame": (1.0, 0.75, 0.2), "gems": (0.6, 0.35, 0.95), "shards": (0.7, 0.55, 1.0), "blades": (1, 1, 1), "glyph": (0.7, 0.55, 1.0),
    "teardrop": (0.75, 0.6, 1.0), "burst8": (0.9, 0.85, 1.0), "planet": (0.85, 0.9, 1.0), "planet_ring": (1.0, 0.8, 0.25), "orrery": (1.0, 0.8, 0.25),
    "orrery_dash": (1, 1, 1), "reticle": (0.85, 0.9, 1.0), "gem_chip": (0.85, 0.9, 1.0), "sun_rays": (1.0, 0.62, 0.15), "sun_disc": (1.0, 0.92, 0.45),
    "moon_body": (0.88, 0.92, 1.0), "moon_craters": (0.55, 0.65, 0.85), "eclipse": (0.12, 0.08, 0.15), "half_disc": (1.0, 0.8, 0.3), "spike_rim": (1.0, 0.85, 0.35),
    "star_small": (1, 1, 1), "dome_edges": (0.8, 0.9, 1.0), "dome_glass": (0.7, 0.85, 1.0), "clock_hands": (1.0, 0.85, 0.4),
    "medal_rim": (1.0, 0.45, 0.7), "medal_face": (1.0, 0.95, 0.85), "medal_marks": (0.55, 0.12, 0.35), "photo_rim": (1.0, 0.92, 0.8), "photo_pic": (0.85, 0.6, 0.4),
    "petals": (1.0, 0.5, 0.75), "petal_core": (1, 1, 1), "film_frame": (1.0, 0.88, 0.6), "film_band": (1.0, 0.9, 0.75), "film_holes": (0.35, 0.1, 0.2),
    "watch_case": (1.0, 0.72, 0.2), "watch_face": (1.0, 0.95, 0.8), "watch_marks": (0.4, 0.22, 0.08), "rail_bars": (1.0, 0.75, 0.25), "rail_ties": (0.45, 0.25, 0.12),
    "eye3d_ball": (0.97, 0.95, 1.0), "eye3d_face": (1.0, 0.96, 0.88), "eye3d_marks": (0.25, 0.12, 0.45), "eye3d_lids": (0.6, 0.42, 1.0),
    "eye3d_closed": (0.6, 0.42, 1.0), "eye3d_spikes": (0.7, 0.55, 1.0), "eye3d_shell": (0.3, 0.16, 0.5), "eye3d_shell_gold": (1.0, 0.75, 0.2),
    "eye4_iris": (0.62, 0.25, 0.95), "eye4_streaks": (0.3, 0.08, 0.45), "eye4_pupil": (0.06, 0.02, 0.1), "eye4_shine": (1, 1, 1), "eye4_veins": (0.85, 0.3, 0.6),
    "eye4_lids": (0.72, 0.55, 1.0), "eye4_tendrils": (0.4, 0.2, 0.55), "eye4_orb": (0.55, 0.25, 0.9), "eye4_orb_iris": (0.95, 0.35, 0.95), "eye4_orb_slit": (0.08, 0.02, 0.12),
    "eye4_orb_rings": (0.8, 0.65, 1.0),
    "eye5_ball": (0.2, 0.08, 0.28), "eye5_cracks": (1.0, 0.3, 0.85), "eye5_stars": (0.95, 0.85, 1.0), "eye5_iris_outer": (0.5, 0.2, 0.9),
    "eye5_iris_mid": (1.0, 0.3, 0.8), "eye5_iris_inner": (1.0, 0.7, 0.92), "eye5_ridges": (0.25, 0.05, 0.35), "eye5_pupil": (0.03, 0.0, 0.05),
    "eye5_socket": (0.55, 0.2, 0.25), "eye5_spines": (0.92, 0.8, 0.6), "eye5_tentacles": (0.22, 0.08, 0.3), "eye5_suckers": (1.0, 0.35, 0.8),
    "eye5_rift": (0.06, 0.02, 0.1), "eye5_rift_edge": (1.0, 0.35, 0.85), "eye5_rift_shards": (0.6, 0.35, 0.95), "eye5_orb": (0.2, 0.08, 0.28),
    "eye5_orb_cracks": (1.0, 0.3, 0.85), "eye5_orb_slit": (1.0, 0.4, 0.9),
    "dial_ring": (1.0, 0.75, 0.25), "dial_hand": (1.0, 0.85, 0.35), "bell": (1.0, 0.8, 0.3), "gear_bit": (1.0, 0.7, 0.2),
}
GROUPS = [
    ["eye3d_ball", "eye5_cracks", "eye5_stars", "eye5_iris_outer", "eye5_iris_mid", "eye5_iris_inner", "eye5_ridges", "eye5_pupil", "eye5_socket", "eye5_spines", "eye5_tentacles", "eye5_suckers"],
    ["eye5_rift", "eye5_rift_edge", "eye5_rift_shards"],
    ["eye4_orb", "eye5_orb_cracks", "eye5_orb_slit", "eye4_orb_rings"],
    ["eye3d_ball", "eye4_veins", "eye4_iris", "eye4_streaks", "eye4_pupil", "eye4_shine", "eye4_lids", "eye4_tendrils"],
    ["eye4_orb", "eye4_orb_iris", "eye4_orb_slit", "eye4_orb_rings"],
    ["eye3d_ball", "eye3d_face", "eye3d_marks", "eye3d_lids", "eye3d_shell", "eye3d_shell_gold", "eye_gems", "eye3d_spikes"],
    ["eye3d_ball", "eye3d_closed", "eye3d_shell", "eye3d_shell_gold"],
    ["eye_sclera", "eye_face", "eye_marks", "eye_lids", "eye_frame", "eye_gems", "eye_shards"], ["eye_closed", "eye_frame"], ["eye_blades"], ["eye_glyph"],
    ["teardrop"], ["burst8"], ["planet", "planet_ring"], ["orrery", "orrery_dash"], ["reticle"], ["gem_chip"],
    ["sun_rays", "sun_disc"], ["moon_body", "moon_craters"], ["sun_rays", "eclipse"], ["half_disc", "spike_rim"], ["star_small"], ["dome_glass", "dome_edges", "clock_hands"],
    ["medal_rim", "medal_face", "medal_marks"], ["photo_rim_0", "photo_pic_0"], ["photo_rim_1", "photo_pic_1"], ["petals", "petal_core"], ["film_frame"], ["film_band", "film_holes"],
    ["watch_case", "watch_face", "watch_marks"], ["rail_bars", "rail_ties"], ["dial_ring", "dial_hand"], ["bell"], ["gear_bit"],
]
sc = bpy.context.scene
for gi, g in enumerate(GROUPS):
    for key in g:
        n = "fx_n_g3_" + key
        if n not in bpy.data.objects:
            continue
        ob = bpy.data.objects[n]
        if ob.users_collection and ob.get("placed"):
            ob = ob.copy(); ob.data = ob.data; sc.collection.objects.link(ob)
        ob["placed"] = 1
        ob.location = ((gi % 9) * 1.6 - 6.4, 0, -(gi // 9) * 1.6 + 1.6)
        base = key.rsplit("_", 1)[0] if key[-1].isdigit() else key
        base = base.replace("eye_", "") if base.startswith("eye_") else base
        mat = bpy.data.materials.new("m_" + n + str(gi))
        mat.diffuse_color = (*COL.get(base, (0.8, 0.8, 0.8)), 1)
        ob.data.materials.clear(); ob.data.materials.append(mat)
        if gi < 6:
            ob.rotation_euler = (math.radians(-25), 0, math.radians(-50))    # 3D 눈: 위 · 옆에서 비스듬히 (게임 카메라처럼)
        if key in ("rail_bars", "rail_ties", "teardrop", "bell"):
            ob.rotation_euler = (0, 0, math.radians(90)) if key != "bell" else (0, 0, 0)
cam = bpy.data.cameras.new("cam"); cam.type = 'ORTHO'; cam.ortho_scale = 15
co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co)
co.location = (0, -10, -0.8); co.rotation_euler = (math.radians(90), 0, 0)
sc.camera = co
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'MATERIAL'
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1800, 900
sc.render.filepath = os.path.join(HERE, "specs", "blender_fx_g3b_preview.png")
bpy.ops.render.render(write_still=True)
print("DONE newitems g3b", len(made))
