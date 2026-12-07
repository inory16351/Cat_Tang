# 11:59 추가 해금 G4 — 총 스킬 이펙트 메시 (Blender 5.x 백그라운드)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g4.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_k_*.fbx → Unity 메뉴 CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_k_*.asset
#       미리보기 Art/tools/specs/blender_fx_g4_preview.png
# 쓰는 곳: Editor/NewItemsFxBuilder.G4.cs (FX_MirrorTarget · FX_NebulaShot/Blast · FX_FreezeFrame · FX_EarlyArrival · FX_MemoryEngrave · FX_DoubleExposure · FX_Requiem)
# 좌표 = Unity (X 오른쪽 · Y 위 · Z 앞). 도형 도구는 blender_fx.py · blender_fx_newitems.py 그대로 가져다 씀
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx_newitems.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)     # 아무것도 굽지 않고 도구만 (ONLY = __none__)
sys.argv = _argv
V, tube, spike, puffy, revolve, build = NS["V"], NS["tube"], NS["spike"], NS["puffy"], NS["revolve"], NS["build"]
rot_to_z, flame_sheet, tongues = NS["rot_to_z"], NS["flame_sheet"], NS["tongues"]
TAU = math.tau


def flat_ring(bm, r, w, y=0.01, n=96, jag=0.0, seed=1, sides=5):
    rnd = random.Random(seed)
    pts = [V(math.sin(TAU * i / n) * r * (1 + rnd.uniform(-jag, jag)), y, math.cos(TAU * i / n) * r * (1 + rnd.uniform(-jag, jag))) for i in range(n)]
    tube(bm, pts, lambda s: w, sides=sides, closed=True)


def prism_slab(bm, poly, t):
    """XY 다각형(오목 가능) → 두께 2t 판 (앞뒤 면 + 옆면)"""
    F = [bm.verts.new(V(p.x, p.y, t)) for p in poly]
    B = [bm.verts.new(V(p.x, p.y, -t)) for p in poly]
    bm.faces.new(F)
    bm.faces.new(B[::-1])
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((F[j], F[i], B[i], B[j]))


def lay_flat(bm, verts):
    """XY 평면(앞 +Z) 도형을 바닥(XZ, 위 +Y)으로 눕힘"""
    bmesh.ops.rotate(bm, verts=verts, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2, 3, 'X'))


# ================= 거울극장 '거울 표적' =================
def _arch(n_arc=16, w=0.25, h=1.0):
    """세운 아치 창 외곽선 (아래 가운데 원점, 반폭 w, 높이 h, 위는 반원)"""
    pts = [V(-w, 0), V(w, 0)]
    yc = h - w
    for i in range(n_arc + 1):
        a = math.pi * i / n_arc
        pts.append(V(math.cos(a) * w, yc + math.sin(a) * w))
    return pts


def m_paneframe(bm):
    """무대 거울 틀 (XY 평면, 앞 +Z, 원점 = 아래 가운데, 폭 0.5 · 높이 1): 아치 테 + 꼭대기 장식 가시 + 밑동 받침"""
    pts = _arch()
    tube(bm, pts, lambda s: 0.026, sides=6, closed=True)
    spike(bm, V(0, 1.0, 0), V(0, 1.22, 0), 0.045, sides=4)
    for dx in (-0.12, 0.12):
        spike(bm, V(dx, 0.97, 0), V(dx * 1.5, 1.1, 0), 0.03, sides=4)
    tube(bm, [V(-0.32, -0.02, 0), V(0.32, -0.02, 0)], lambda s: 0.03, sides=4)       # 받침 (땅에 박히는 날)
    spike(bm, V(0, -0.02, 0), V(0, -0.22, 0), 0.06, sides=4)


def m_paneglass(bm):
    """거울 면 (틀 안쪽 판, 얇은 볼록판)"""
    puffy(bm, _arch(16, 0.22, 0.97)[:], 0.012, center=V(0, 0.5))


def m_crackring(bm):
    """바닥에 금 간 고리 (축 +Y, 반지름 1): 들쭉날쭉한 고리 + 안팎으로 뻗는 갈래 금 14개 (가늘어짐)"""
    rnd = random.Random(5)
    flat_ring(bm, 1.0, 0.024, jag=0.035, seed=5)
    for k in range(14):
        a = TAU * k / 14 + rnd.uniform(-0.12, 0.12)
        r0, r1 = rnd.uniform(0.3, 0.6), rnd.uniform(1.15, 1.35)
        pts = []
        for i in range(7):
            s = i / 6
            r = r0 + (r1 - r0) * s
            aa = a + rnd.uniform(-0.06, 0.06)
            pts.append(V(math.sin(aa) * r, 0.01, math.cos(aa) * r))
        tube(bm, pts, lambda s: 0.02 * (1 - 0.7 * abs(s - 0.55) * 1.8) + 0.004, sides=4)
        if k % 2 == 0:                                         # 곁가지
            m = pts[4]
            b = a + rnd.choice((-1, 1)) * 0.35
            tube(bm, [m, m + V(math.sin(b) * 0.22, 0, math.cos(b) * 0.22)], lambda s: 0.012 * (1 - s) + 0.003, sides=4)


# ================= 부서진 천구 '성운탄' =================
def m_nebula(bm):
    """성운 소용돌이 (바닥과 나란한 XZ 원판, 축 +Y, 반지름 1): 납작한 가운데 덩이 + 나선 팔 3개 (굵게 시작해 가늘게) + 팔을 따라 작은 가스 혹"""
    rnd = random.Random(3)
    core = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.24)["verts"]
    bmesh.ops.scale(bm, vec=(1, 0.45, 1), verts=core)
    for k in range(3):
        pts = []
        for i in range(48):
            s = i / 47
            a = TAU * k / 3 + s * math.pi * 1.5
            r = 0.15 + 0.85 * s
            pts.append(V(math.sin(a) * r, 0.03 * math.sin(s * 9), math.cos(a) * r))
        tube(bm, pts, lambda s: 0.1 * (1 - s) ** 1.2 + 0.012, sides=6)
        for j in range(5):
            s = rnd.uniform(0.15, 0.85)
            a = TAU * k / 3 + s * math.pi * 1.5
            r = 0.15 + 0.85 * s
            c = V(math.sin(a) * r, 0, math.cos(a) * r)
            b = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.07 * (1 - s) + 0.025)["verts"]
            bmesh.ops.translate(bm, vec=c, verts=b)


def m_gastail(bm):
    """성운 꼬리 (원점 = 머리, -Z로 길이 1): 혹이 비틀리며 이어진 가스 꼬리, 끝으로 가늘게"""
    prof = [(0.0, 0.16), (0.13, 0.1), (0.19, 0.0)]
    for i in range(1, 13):
        s = i / 12
        prof.append((0.19 * (1 - s) ** 0.8 * (1 + 0.18 * math.sin(s * 14)), -s))
    prof[-1] = (0.0, -1.0)
    revolve(bm, prof, 10, fn=lambda a, t: (1 + 0.22 * math.sin(3 * a + t * 10), 0.0))
    rot_to_z(bm)


def m_armshard(bm):
    """부서진 천구의 고리 조각 (XY 평면, 원점 = 조각 가운데): 반지름 0.5 · 0.43 두 띠를 눈금 살이 이음 (70°), 양 끝은 부러진 가시"""
    a0, a1 = math.radians(55), math.radians(125)
    def arc(r):
        return [V(math.cos(a0 + (a1 - a0) * i / 24) * r, math.sin(a0 + (a1 - a0) * i / 24) * r - 0.465) for i in range(25)]
    tube(bm, arc(0.5), lambda s: 0.022, sides=5)
    tube(bm, arc(0.43), lambda s: 0.014, sides=5)
    for i in range(1, 9):
        a = a0 + (a1 - a0) * i / 9
        tube(bm, [V(math.cos(a) * 0.43, math.sin(a) * 0.43 - 0.465), V(math.cos(a) * (0.5 if i % 2 else 0.53), math.sin(a) * (0.5 if i % 2 else 0.53) - 0.465)], lambda s: 0.008, sides=4)
    for a, sgn in ((a0, -1), (a1, 1)):                          # 부러진 끝
        d = V(-math.sin(a), math.cos(a)) * sgn
        c = V(math.cos(a) * 0.465, math.sin(a) * 0.465 - 0.465)
        spike(bm, c, c + d * 0.09 + V(0.02 * sgn, 0.03), 0.04, sides=3)


# ================= 에필로그 '정지화면' =================
def _rect(w, h):
    return [V(-w, -h), V(w, -h), V(w, h), V(-w, h)]


def m_filmframe(bm):
    """필름 한 칸 (XY 평면, 앞 +Z, 가운데 원점, 가로 1.5 · 세로 1): 바깥 테 + 화면 창 + 위아래 톱니 구멍 9개씩 + 네 귀 꺾쇠"""
    tube(bm, _rect(0.75, 0.5), lambda s: 0.03, sides=4, closed=True)
    tube(bm, _rect(0.66, 0.32), lambda s: 0.018, sides=4, closed=True)
    for row in (0.41, -0.41):
        for i in range(9):
            x = -0.64 + i * 0.16
            tube(bm, [V(x - 0.035, row - 0.03), V(x + 0.035, row - 0.03), V(x + 0.035, row + 0.03), V(x - 0.035, row + 0.03)], lambda s: 0.007, sides=4, closed=True)
    for sx in (-1, 1):
        for sy in (-1, 1):
            c = V(0.58 * sx, 0.24 * sy)
            tube(bm, [c + V(-0.12 * sx, 0), c, c + V(0, -0.08 * sy)], lambda s: 0.012, sides=4)


def m_shutter(bm):
    """조리개 (바닥 XZ, 축 +Y, 바깥 반지름 1): 바람개비처럼 휜 날 7장이 가운데 구멍(0.32)을 남김, 날 사이 좁은 틈 + 바깥 테"""
    n, span, twist = 7, math.radians(44), math.radians(50)
    def sp(b, s):                                            # 바깥(s=0) → 구멍(s=1)으로 휘어 드는 나선
        r = 1.0 - 0.68 * s
        a = b + twist * s
        return V(math.cos(a) * r, math.sin(a) * r)
    for k in range(n):
        a0 = TAU * k / n
        poly = [V(math.cos(a0 + span * i / 8), math.sin(a0 + span * i / 8)) for i in range(9)]
        poly += [sp(a0 + span, i / 10) for i in range(1, 11)]
        poly += [V(math.cos(a0 + twist + span * (1 - i / 8)) * 0.32, math.sin(a0 + twist + span * (1 - i / 8)) * 0.32) for i in range(1, 8)]
        poly += [sp(a0, 1 - i / 10) for i in range(0, 10)]
        vs_before = set(bm.verts)
        prism_slab(bm, poly, 0.012)
        new = [v for v in bm.verts if v not in vs_before]
        lay_flat(bm, new)
        bmesh.ops.translate(bm, vec=V(0, 0.004 * k, 0), verts=new)
    vs_before = set(bm.verts)
    pts = [V(math.cos(TAU * i / 96), math.sin(TAU * i / 96)) for i in range(96)]
    tube(bm, pts, lambda s: 0.03, sides=5, closed=True)
    lay_flat(bm, [v for v in bm.verts if v not in vs_before])


# ================= 종착역 '조기 도착' =================
def m_rails(bm):
    """선로 한 토막 (바닥, 가운데 원점, Z로 길이 1 — -0.5 ~ 0.5): 레일 2줄(x ±0.18) + 침목 12개"""
    for x in (-0.18, 0.18):
        tube(bm, [V(x, 0.03, -0.5), V(x, 0.03, 0.5)], lambda s: 0.022, sides=4)
    for i in range(12):
        z = -0.46 + i * 0.0836
        tube(bm, [V(-0.29, 0.0, z), V(0.29, 0.0, z)], lambda s: 0.02, sides=4)


# ================= 메멘토 '기억 각인' =================
def m_engrave(bm):
    """새긴 글씨 띠 (바닥 XZ, 축 +Y, 반지름 1): 안팎 고리(0.76 · 1.0) 사이에 끌로 판 획 무리 (글자처럼 칸마다 2~3획, 기호 X)"""
    rnd = random.Random(16)
    flat_ring(bm, 1.0, 0.016)
    flat_ring(bm, 0.76, 0.012)
    cells = 26
    for c in range(cells):
        a = TAU * c / cells
        for _ in range(rnd.randint(2, 3)):
            r0, r1 = rnd.uniform(0.8, 0.88), rnd.uniform(0.89, 0.97)
            da0, da1 = rnd.uniform(-0.06, 0.06), rnd.uniform(-0.06, 0.06)
            p0 = V(math.sin(a + da0) * r0, 0.012, math.cos(a + da0) * r0)
            p1 = V(math.sin(a + da1) * r1, 0.012, math.cos(a + da1) * r1)
            tube(bm, [p0, p1], lambda s: 0.011 * (1 - 0.6 * s) + 0.003, sides=4)    # 끌 자국: 한쪽이 깊고 끝이 빠짐
        if c % 3 == 0:
            p = V(math.sin(a + 0.12) * 0.88, 0.012, math.cos(a + 0.12) * 0.88)
            b = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.016)["verts"]
            bmesh.ops.translate(bm, vec=p, verts=b)


# ================= 레퀴엠 '진혼곡' =================
def m_soulwave(bm):
    """영혼 파도 (바닥 원, 반지름 1, 축 +Y): 둥근 혼불 혀 14개가 바깥으로 크게 젖혀지며 솟은 막 — 끝이 길게 휘어 꼬리처럼"""
    N = 260
    base = [V(math.sin(TAU * i / N), 0.0, math.cos(TAU * i / N)) for i in range(N + 1)]
    rnd = random.Random(21)
    k = 14
    amp = [rnd.uniform(0.55, 1.0) for _ in range(k)]
    def h(s):
        i = min(k - 1, int(s * k))
        return 0.07 + 0.55 * amp[i] * tongues(s, k, 0.0, 1.4)
    flame_sheet(bm, base, h, lean=1.1, rows=9, thick=0.004, out_lean=0.4)


SHAPES = [
    ("fx_n_k_paneframe", m_paneframe), ("fx_n_k_paneglass", m_paneglass), ("fx_n_k_crackring", m_crackring),
    ("fx_n_k_nebula", m_nebula), ("fx_n_k_gastail", m_gastail), ("fx_n_k_armshard", m_armshard),
    ("fx_n_k_filmframe", m_filmframe), ("fx_n_k_shutter", m_shutter), ("fx_n_k_rails", m_rails),
    ("fx_n_k_engrave", m_engrave), ("fx_n_k_soulwave", m_soulwave),
]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
made = []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
    made.append(bpy.data.objects[name])


def preview(objs):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "RANDOM"
    sc.display.shading.show_cavity = True
    sc.render.resolution_x, sc.render.resolution_y = 1800, 900
    path = os.path.join(HERE, "specs", "blender_fx_g4_preview.png")
    sc.render.filepath = path
    cols = 6
    for i, o in enumerate(objs):
        o.location = ((i % cols - (cols - 1) / 2) * 2.7, 0, -(i // cols) * 2.9)
    cam = bpy.data.cameras.new("c"); cam.type = "ORTHO"; cam.ortho_scale = 17
    co = bpy.data.objects.new("c", cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, -12, 4.5); co.rotation_euler = (math.radians(70), 0, 0)
    bpy.ops.render.render(write_still=True)
    print("PREVIEW", path)


if made:
    preview(made)
print("DONE g4", len(made))
