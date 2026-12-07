# 11:59 추가 해금 G3 — 단독 아이템 이펙트 메시 (주시자의 눈 1078 · 공전 1070 · 에퀴녹스 1082 · 플래시백 표식 · 지연 전이) (Blender 5.x 백그라운드)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems_g3.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_s_*.fbx → Unity 메뉴 CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_s_*.asset
#       + 미리보기 Art/tools/specs/blender_fx_g3_preview.png
# 도형 도구 · 좌표 규칙은 blender_fx.py 그대로 (Unity 좌표: X 오른쪽 · Y 위 · Z 앞)
# 쓰는 곳: Editor/NewItemsFxBuilder.G3.cs 가 프리팹 조립 (FX_WatcherEye … )
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)
sys.argv = _argv
V, tube, spike, puffy, revolve, polar, build = NS["V"], NS["tube"], NS["spike"], NS["puffy"], NS["revolve"], NS["polar"], NS["build"]
TAU = math.tau


def rot_to_z(bm, verts=None):
    """revolve(축 +Y)로 만든 것을 축 +Z로 눕힘"""
    bmesh.ops.rotate(bm, verts=verts or bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, 'X'))


# ================= 주시자의 눈 (보라) =================
# 눈은 카메라를 보는 조각(billboard: +Z = 카메라 쪽, 위 = 화면 위)으로 조립 → 홍채 · 동공은 XY 평면 앞(+Z)
def m_sphere(bm):
    """매끈한 구 (반지름 0.5, 16각 · 위도 10줄) — 눈알 · 섬광 심지"""
    prof = [(0.0, -0.5)] + [(0.5 * math.sin(math.pi * i / 10), -0.5 * math.cos(math.pi * i / 10)) for i in range(1, 10)] + [(0.0, 0.5)]
    revolve(bm, prof, 16)


def m_eyelid(bm):
    """눈꺼풀 테 (XY 평면, 앞 +Z): 고양이 눈 아몬드 테 — 위아래 가운데가 두껍고 눈꼬리로 가늘어지며 양 끝이 날개처럼 뻗음 (가로 반지름 0.62 · 세로 0.3)"""
    N = 64
    pts = []
    for i in range(N):
        a = TAU * i / N
        x = math.cos(a) * 0.5
        y = math.sin(a) * 0.3 * (1 - 0.25 * math.cos(a) ** 2)
        pts.append(V(x, y, 0))
    tube(bm, pts, lambda s: 0.018 + 0.03 * abs(math.sin(TAU * s)) ** 1.5, sides=6, closed=True)
    # 눈꼬리 날개: 양 끝에서 바깥 · 살짝 위로 휘며 뾰족
    for sgn in (1, -1):
        wing = [V(sgn * (0.48 + 0.24 * t), 0.02 + 0.1 * t * t, 0) for t in [i / 12 for i in range(13)]]
        tube(bm, wing, lambda s: 0.03 * (1 - s) + 0.002, sides=5)


def m_iris(bm):
    """홍채 (XY 평면, 앞 +Z, 반지름 0.22): 가운데가 볼록한 원판 + 바깥 테두리 톱니 (빛이 퍼지는 홍채 결)"""
    pts = polar(lambda a: 0.22 * (1 + 0.06 * math.cos(a * 18)), 72)
    puffy(bm, pts, 0.045, rings=3)


def m_pupil(bm):
    """세로 동공 (XY 평면, 앞 +Z): 고양이 눈 렌즈꼴 (가로 반폭 0.055 · 세로 반높이 0.2)"""
    pts = []
    for i in range(40):
        a = TAU * i / 40
        pts.append(V(math.cos(a) * 0.055 * abs(math.cos(a)) ** 0.4, math.sin(a) * 0.2))
    puffy(bm, pts, 0.03, rings=2)


def m_eyefins(bm):
    """눈 둘레 날개 살 8개 (XY 평면): 반지름 0.42에서 0.8까지 한쪽으로 휘어 뻗는 칼날 — 셔터 · 감시 장치처럼 천천히 돎. 위아래 살이 가장 김"""
    for k in range(8):
        a0 = TAU * k / 8 + math.pi / 8
        L = 0.8 if k in (1, 2, 5, 6) else 0.66
        pts = []
        for i in range(14):
            t = i / 13
            r = 0.42 + (L - 0.42) * t
            a = a0 + 0.45 * t * t
            pts.append(V(math.cos(a) * r, math.sin(a) * r, 0))
        tube(bm, pts, lambda s: 0.035 * (1 - s) ** 0.8 + 0.003, sides=4)


def m_needle(bm):
    """시선 바늘 (유도탄 몸, +Z = 날아가는 쪽): 4면 마름모 단면, 앞 0.3 뾰족 → 0에서 가장 굵음(0.07) → 뒤 -1.0까지 길게 가늘어짐"""
    prof = [(0.0, 0.3), (0.035, 0.18), (0.07, 0.0), (0.05, -0.25), (0.03, -0.55), (0.012, -0.85), (0.0, -1.0)]
    revolve(bm, prof, 4)
    rot_to_z(bm)


# ================= 공전 (별빛 흰색) =================
def m_star4(bm):
    """4갈래 별 돌 (원점 중심): 가로 · 세로(XY)로 긴 가시 0.5, 앞뒤(Z)로 짧은 가시 0.2 — 3D로 돌며 반짝이는 별 조각"""
    for d, L, w in [(V(1, 0, 0), 0.5, 0.11), (V(-1, 0, 0), 0.5, 0.11), (V(0, 1, 0), 0.5, 0.11), (V(0, -1, 0), 0.5, 0.11),
                    (V(0, 0, 1), 0.2, 0.09), (V(0, 0, -1), 0.2, 0.09)]:
        spike(bm, V(0, 0, 0), d * L, w, sides=4, twist=math.pi / 4)


def m_tail(bm):
    """별 꼬리 (원점 = 머리, -Z로 길이 1): 둥근 머리 0.08 → 뒤로 가늘어지는 물방울 · 단면에 비틀린 홈 5줄 (흐르는 빛 결)"""
    prof = [(0.0, 0.08)]
    for i in range(1, 25):
        s = i / 24
        y = 0.08 - 1.08 * s
        r = 0.09 * math.sin(min(1.0, s * 6) * math.pi / 2) * (1 - s) ** 1.4
        prof.append((max(r, 0.002), y))
    prof.append((0.0, -1.0))
    revolve(bm, prof, 15, fn=lambda a, t: (1 + 0.22 * math.cos(5 * a + t * 9), 0.0))
    rot_to_z(bm)


def m_halo(bm):
    """가는 고리 (XY 평면, 반지름 0.5, 굵기 0.014) — 별 둘레를 도는 궤도 · 조여드는 고리"""
    pts = [V(math.cos(TAU * i / 72) * 0.5, math.sin(TAU * i / 72) * 0.5, 0) for i in range(72)]
    tube(bm, pts, 0.014, sides=6, closed=True)


def m_hoop(bm):
    """누운 고리 (축 +Y, XZ 평면, 반지름 1, 굵기 0.03) — FxPart.growXZ로 조이거나 번지게 (지연 전이 죔쇠)"""
    pts = [V(math.sin(TAU * i / 72), 0, math.cos(TAU * i / 72)) for i in range(72)]
    tube(bm, pts, 0.03, sides=6, closed=True)


# ================= 에퀴녹스 (해 주황 · 달 하늘빛) =================
def m_corona(bm):
    """해 코로나 (XY 평면, 앞 +Z): 반지름 0.3 원판에서 불꽃 혀 12개가 솟음 (긴 것 · 짧은 것 번갈아, 끝이 한쪽으로 휨)"""
    def r(a):
        u = (a / TAU * 12) % 1.0
        k = int(a / TAU * 12) % 12
        tip = math.sin(math.pi * u) ** 2.4
        return 0.3 + (0.2 if k % 2 == 0 else 0.12) * tip
    pts = []
    for i in range(144):
        a = TAU * i / 144
        rr = r(a)
        a2 = a + 0.08 * (rr - 0.3) / 0.2          # 혀 끝이 돌아가는 쪽으로 휨
        pts.append(V(math.cos(a2) * rr, math.sin(a2) * rr))
    puffy(bm, pts, 0.05, rings=3)


def m_moon(bm):
    """초승달 (XY 평면, 앞 +Z): 둥근 단면의 두꺼운 뿔 — 반지름 0.38 원호(-125° → 125°, 오른쪽이 볼록)를 따라 가운데 0.13 · 끝 뾰족"""
    pts = []
    for i in range(41):
        s = i / 40
        a = math.radians(-125 + 250 * s)
        pts.append(V(math.cos(a) * 0.38 + 0.06, math.sin(a) * 0.4, 0))
    tube(bm, pts, lambda s: 0.13 * math.sin(math.pi * s) ** 0.85 + 0.004, sides=10)


# ================= 미리보기 =================
SHAPES = [
    ("fx_n_s_sphere", m_sphere), ("fx_n_s_eyelid", m_eyelid), ("fx_n_s_iris", m_iris), ("fx_n_s_pupil", m_pupil), ("fx_n_s_eyefins", m_eyefins),
    ("fx_n_s_needle", m_needle), ("fx_n_s_star4", m_star4), ("fx_n_s_tail", m_tail), ("fx_n_s_halo", m_halo), ("fx_n_s_hoop", m_hoop),
    ("fx_n_s_corona", m_corona), ("fx_n_s_moon", m_moon),
]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
made = []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
    made.append(name)

# 미리보기: 블렌더 좌표(Unity → Blender: x → -x, z(앞) → -y, y(위) → z) — 카메라는 블렌더 -Y(= Unity +Z 앞) 쪽에서 봄
sc = bpy.context.scene
obs = [bpy.data.objects[n] for n in made if n in bpy.data.objects]
for i, ob in enumerate(obs):
    ob.location = ((i % 6) * 1.4 - 3.5, 0, -(i // 6) * 1.4 + 0.7)
    if ob.name in ("fx_n_s_needle", "fx_n_s_tail"):
        ob.rotation_euler = (0, 0, math.radians(90))   # 옆에서 보이게
cam = bpy.data.cameras.new("cam"); cam.type = 'ORTHO'; cam.ortho_scale = 9
co = bpy.data.objects.new("cam", cam); sc.collection.objects.link(co)
co.location = (0, -10, 0); co.rotation_euler = (math.radians(90), 0, 0)
sc.camera = co
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'SINGLE'
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1500, 600
sc.render.filepath = os.path.join(HERE, "specs", "blender_fx_g3_preview.png")
bpy.ops.render.render(write_still=True)
print("DONE newitems g3", len(made))
