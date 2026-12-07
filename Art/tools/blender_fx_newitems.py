# 11:59 추가 해금(2026-12-07) 이펙트 메시 — 환각 · 유성 · 새 탄 · 총 스킬 · 9종 10단계 (Blender 5.x 백그라운드)
#   "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_fx_newitems.py [-- 이름 ...]
# 결과: Game/Assets/Art/FX/Meshes/fx_n_*.fbx → Unity 메뉴 CatTang/FX 메시 가져오기 → Resources/FX/Meshes/fx_n_*.asset
# 도형 도구 · 좌표 규칙은 blender_fx.py 그대로 (Unity 좌표: X 오른쪽 · Y 위 · Z 앞)
# 쓰는 곳: Editor/NewItemsFxBuilder.cs 가 프리팹 조립 (FX_HallucLaser … )
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix, noise

HERE = os.path.dirname(os.path.abspath(__file__))
_argv = sys.argv
sys.argv = [_argv[0], "--", "__none__"]
NS = {"__file__": os.path.join(HERE, "blender_fx.py")}
exec(open(NS["__file__"], encoding="utf-8").read(), NS)
sys.argv = _argv
V, tube, spike, puffy, revolve, polar, build, crystal = NS["V"], NS["tube"], NS["spike"], NS["puffy"], NS["revolve"], NS["polar"], NS["build"], NS["crystal"]
TAU = math.tau


def rot_to_z(bm, verts=None):
    """revolve(축 +Y)로 만든 것을 축 +Z로 눕힘"""
    bmesh.ops.rotate(bm, verts=verts or bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, 'X'))


# ================= 환각 =================
def m_beam(bm):
    """환영 레이저 심지: 6각 기둥 (원점 → +Z 10m), 반지름 0.09 — 0.6m마다 프리즘 마디가 부풀고, 양 끝은 뾰족"""
    prof = [(0.0, 0.0)]
    n = 120
    for i in range(1, n):
        s = i / n
        z = s * 10.0
        r = 0.09 * (1 + 0.35 * max(0.0, math.cos(z / 0.6 * TAU)) ** 6)
        r *= min(1.0, s * 40) * min(1.0, (1 - s) * 18)
        prof.append((r, z))
    prof.append((0.0, 10.0))
    revolve(bm, prof, 6)
    rot_to_z(bm)


def m_beamshell(bm):
    """레이저 껍질: 굵기 0.02 띠 3가닥이 반지름 0.2로 감기며 원점 → +Z 10m (16바퀴), 끝으로 갈수록 가늘게"""
    for k in range(3):
        pts = []
        for i in range(321):
            s = i / 320
            a = TAU * (16 * s) + k * TAU / 3
            r = 0.2 * (0.55 + 0.45 * min(1, s * 8))
            pts.append(V(math.cos(a) * r, math.sin(a) * r, s * 10.0))
        tube(bm, pts, lambda s: 0.026 * (1 - 0.6 * s) + 0.006, sides=5)


def m_frame(bm):
    """깨진 거울 틀: 세운 타원 고리 (XY 평면, 앞 +Z), 가로 반지름 0.5 · 세로 0.78, 금 간 틈 2곳 + 꼭대기 장식 가시 3 · 둘레 작은 마름모"""
    N = 96
    gaps = [(0.13, 0.17), (0.61, 0.645)]
    seg = []
    cur = []
    for i in range(N + 1):
        s = i / N
        if any(a <= s <= b for a, b in gaps):
            if len(cur) > 1: seg.append(cur)
            cur = []
            continue
        a = TAU * s + math.pi / 2
        wob = 1 + 0.03 * math.sin(a * 9)
        cur.append(V(math.cos(a) * 0.5 * wob, math.sin(a) * 0.78 * wob, 0.0))
    if len(cur) > 1: seg.append(cur)
    for pts in seg:
        tube(bm, pts, lambda s: 0.045, sides=7)
    # 꼭대기 장식 가시 (위로 뻗는 프리즘 3개)
    for k, (dx, h) in enumerate([(-0.16, 0.22), (0.0, 0.34), (0.16, 0.22)]):
        spike(bm, V(dx, 0.76, 0), V(dx * 1.6, 0.76 + h, 0), 0.06, sides=4)
    # 둘레 작은 마름모 8개
    for k in range(8):
        a = TAU * k / 8 + 0.2
        c = V(math.cos(a) * 0.6, math.sin(a) * 0.9, 0)
        spike(bm, c - V(math.cos(a), math.sin(a), 0) * 0.06, c + V(math.cos(a), math.sin(a), 0) * 0.08, 0.04, sides=4)


def m_prism(bm):
    """프리즘 조각: 6면 쌍뿔 (원점 중심, +Z로 길이 1, 굵기 0.22), 한쪽이 더 김"""
    prof = [(0.0, -0.38), (0.11, -0.12), (0.11, 0.18), (0.0, 0.62)]
    revolve(bm, prof, 6)
    rot_to_z(bm)


def m_halo(bm):
    """거대 환영 후광: XY 평면 고리 (반지름 0.5) + 바깥으로 뻗는 프리즘 살 12개 (긴 것 · 짧은 것 번갈아)"""
    pts = [V(math.cos(TAU * i / 64) * 0.5, math.sin(TAU * i / 64) * 0.5, 0) for i in range(64)]
    tube(bm, pts, lambda s: 0.02, sides=6, closed=True)
    for k in range(12):
        a = TAU * k / 12
        d = V(math.cos(a), math.sin(a), 0)
        L = 0.3 if k % 2 == 0 else 0.16
        spike(bm, d * 0.52, d * (0.52 + L), 0.05 if k % 2 == 0 else 0.035, sides=4)


def m_zodiac(bm):
    """10단계 마무리 마법진 (조디악 레이처럼 별자리 원, 2026-12-07 사용자: 조디악 레이 참고 · 원본 도형): XY 평면(앞 +Z), 바깥 반지름 1.
    바깥 고리 2겹(1.0 · 0.88) 사이에 눈금 36개, 12각 별({12/5} 엇갈린 별선), 안쪽 고리 0.42 + 바퀴살 12, 가운데 작은 고리 0.16"""
    def ring(r, w, n=96):
        pts = [V(math.cos(TAU * i / n) * r, math.sin(TAU * i / n) * r, 0) for i in range(n)]
        tube(bm, pts, lambda s: w, sides=5, closed=True)
    ring(1.0, 0.018); ring(0.88, 0.012); ring(0.42, 0.012); ring(0.16, 0.01, 48)
    for k in range(36):
        a = TAU * k / 36
        d = V(math.cos(a), math.sin(a), 0)
        L = 0.07 if k % 3 == 0 else 0.035
        tube(bm, [d * 0.885, d * (0.885 + L)], lambda s: 0.006, sides=4)
    P = [V(math.cos(TAU * k / 12 + math.pi / 2) * 0.86, math.sin(TAU * k / 12 + math.pi / 2) * 0.86, 0) for k in range(12)]
    for k in range(12):
        tube(bm, [P[k], P[(k + 5) % 12]], lambda s: 0.006, sides=4)
    for k in range(12):
        a = TAU * k / 12 + math.pi / 12
        d = V(math.cos(a), math.sin(a), 0)
        tube(bm, [d * 0.17, d * 0.42], lambda s: 0.006, sides=4)


def m_glyph(bm):
    """마법진 별자리 표식 하나 (XY 평면, 앞 +Z, 크기 약 0.16): 마름모 테 + 가운데 십자 + 위로 짧은 가시 — 원 둘레 12자리에 하나씩 켜짐"""
    r = 0.08
    pts = [V(0, r, 0), V(r * 0.7, 0, 0), V(0, -r, 0), V(-r * 0.7, 0, 0)]
    tube(bm, pts, lambda s: 0.012, sides=4, closed=True)
    tube(bm, [V(0, -r * 0.55, 0), V(0, r * 0.55, 0)], lambda s: 0.009, sides=4)
    tube(bm, [V(-r * 0.4, 0, 0), V(r * 0.4, 0, 0)], lambda s: 0.009, sides=4)
    spike(bm, V(0, r, 0), V(0, r + 0.07, 0), 0.02, sides=4)


ROMAN = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"]


def numeral(text):
    """로마 숫자 (2026-12-07 사용자: 마법진에 로마 숫자 붙여 시계 느낌): XY 평면(앞 +Z), 글자 높이 0.2, 가운데 정렬.
    획 = 가는 관 · I는 위아래 세리프, V · X는 빗금 두 줄, 글자 위아래로 가로줄(시계 숫자판 띠)"""
    def make(bm):
        h, w, gap, t = 0.2, 0.11, 0.03, 0.013
        widths = [0.035 if c == "I" else w for c in text]
        total = sum(widths) + gap * (len(text) - 1)
        x = -total / 2
        for c, cw in zip(text, widths):
            cx = x + cw / 2
            if c == "I":
                tube(bm, [V(cx, -h / 2, 0), V(cx, h / 2, 0)], lambda s: t, sides=4)
                for y in (-h / 2, h / 2):
                    tube(bm, [V(cx - 0.022, y, 0), V(cx + 0.022, y, 0)], lambda s: t * 0.7, sides=4)
            elif c == "V":
                tube(bm, [V(cx - cw / 2, h / 2, 0), V(cx, -h / 2, 0), V(cx + cw / 2, h / 2, 0)], lambda s: t, sides=4)
            elif c == "X":
                tube(bm, [V(cx - cw / 2, h / 2, 0), V(cx + cw / 2, -h / 2, 0)], lambda s: t, sides=4)
                tube(bm, [V(cx + cw / 2, h / 2, 0), V(cx - cw / 2, -h / 2, 0)], lambda s: t, sides=4)
            x += cw + gap
        for y in (-h / 2 - 0.035, h / 2 + 0.035):
            tube(bm, [V(-total / 2 - 0.02, y, 0), V(total / 2 + 0.02, y, 0)], lambda s: t * 0.55, sides=4)
    return make


def m_hand(bm):
    """시계 바늘 (XY 평면, 앞 +Z, 가운데 = 원점, 바늘 끝 +Y 0.82): 가는 몸통 → 끝 마름모 촉 · 가운데 고리 · 뒤로 짧은 꼬리 + 작은 고리 (반지름 1 마법진에 맞춤)"""
    tube(bm, [V(0, 0.05, 0), V(0, 0.62, 0)], lambda s: 0.02 * (1 - 0.4 * s), sides=4)
    tip = [V(0, 0.6, 0), V(0.055, 0.7, 0), V(0, 0.82, 0), V(-0.055, 0.7, 0)]
    tube(bm, tip, lambda s: 0.012, sides=4, closed=True)
    spike(bm, V(0, 0.8, 0), V(0, 0.9, 0), 0.02, sides=4)
    pts = [V(math.cos(TAU * i / 24) * 0.05, math.sin(TAU * i / 24) * 0.05, 0) for i in range(24)]
    tube(bm, pts, lambda s: 0.012, sides=4, closed=True)
    tube(bm, [V(0, -0.05, 0), V(0, -0.2, 0)], lambda s: 0.016, sides=4)
    pts = [V(math.cos(TAU * i / 20) * 0.035, -0.23 + math.sin(TAU * i / 20) * 0.035, 0) for i in range(20)]
    tube(bm, pts, lambda s: 0.01, sides=4, closed=True)


def m_ray(bm):
    """응축 레이저 (2026-12-07 사용자: 마지막 레이저 일직선 느낌): 마디 없는 매끈한 16각 기둥, 원점 → +Z 10m, 반지름 0.1.
    시작은 둥글게 0.15m 안에 차오르고 끝은 0.3m 안에 뾰족 — 가운데는 굵기 그대로 곧게"""
    prof = [(0.0, 0.0)]
    for i in range(1, 7):
        s = i / 6
        prof.append((0.1 * math.sin(s * math.pi / 2), 0.15 * s))
    prof += [(0.1, 2.0), (0.1, 5.0), (0.1, 8.0), (0.1, 9.7), (0.05, 9.88), (0.0, 10.0)]
    revolve(bm, prof, 16)
    rot_to_z(bm)


def ribbon(bm, pts, half, twist, thick=0.004):
    """납작한 리본 띠: 중심선 pts를 따라 폭 방향이 twist(s)(라디안, 0 = 눕힘 · pi/2 = 세움)만큼 비틀림 · half(s) = 반폭
    얇은 두께(thick)를 줘서 양면이 다 보이게 (단면 = 납작한 사각형)"""
    n = len(pts)
    up = V(0, 1, 0)
    rings = []
    for i, c in enumerate(pts):
        s = i / (n - 1)
        t = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        side = t.cross(up)
        side = side.normalized() if side.length > 1e-5 else V(1, 0, 0)
        upp = side.cross(t).normalized()
        th = twist(s)
        w = side * math.cos(th) + upp * math.sin(th)
        nrm = t.cross(w).normalized() * thick
        h = half(s)
        rings.append([bm.verts.new(c + w * h + nrm), bm.verts.new(c - w * h + nrm), bm.verts.new(c - w * h - nrm), bm.verts.new(c + w * h - nrm)])
    for i in range(n - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(4):
            bm.faces.new((r0[k], r0[(k + 1) % 4], r1[(k + 1) % 4], r1[k]))
    # 양 끝을 막아 닫힌 껍질로 (열린 얇은 띠는 법선 재계산이 뒤집혀 Unity 뒷면 컬링에서 톱니처럼 구멍이 남)
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])


def flame_sheet(bm, base, height, lean, rows=6, thick=0.003, out_lean=0.06):
    """불꽃 막(2026-12-07 사용자: "리본 느낌으로" → "가시 같음, 불꽃 같지 않음"): 바닥 선 base를 따라 세운 납작한 띠,
    위 가장자리가 height(s)대로 불꽃 혀 모양 — 혀 끝은 진행 반대쪽으로 휘어 넘어감(lean · 높이 제곱) · 살짝 바깥으로 기울어짐.
    얇은 두께로 닫힌 껍질(양면 보임 · 법선 재계산 안정)"""
    n = len(base)
    up = V(0, 1, 0)
    grid = []
    for i, c in enumerate(base):
        s = i / (n - 1)
        t = (base[min(n - 1, i + 1)] - base[max(0, i - 1)]).normalized()
        outv = t.cross(up).normalized()
        h = height(s)
        col = []
        for j in range(rows + 1):
            v = j / rows
            q = c + up * (v * h) - t * (lean * (v * v) * h) + outv * (out_lean * v * h)
            col.append(q)
        grid.append((col, outv))
    F = [[bm.verts.new(q + o * thick) for q in col] for col, o in grid]
    B = [[bm.verts.new(q - o * thick) for q in col] for col, o in grid]
    for i in range(n - 1):
        for j in range(rows):
            bm.faces.new((F[i][j], F[i + 1][j], F[i + 1][j + 1], F[i][j + 1]))
            bm.faces.new((B[i][j + 1], B[i + 1][j + 1], B[i + 1][j], B[i][j]))
    for i in range(n - 1):                                   # 아래 · 위 가장자리
        bm.faces.new((F[i][0], B[i][0], B[i + 1][0], F[i + 1][0]))
        bm.faces.new((F[i + 1][rows], B[i + 1][rows], B[i][rows], F[i][rows]))
    for i, sgn in ((0, 1), (n - 1, -1)):                    # 양 끝
        for j in range(rows):
            f = (F[i][j], F[i][j + 1], B[i][j + 1], B[i][j])
            bm.faces.new(f if sgn > 0 else f[::-1])


def tongues(s, k, ph, sharp=2.2):
    """0~1 불꽃 혀 줄: k개 봉우리, 넓은 뿌리 · 둥글게 모이는 끝 (가시처럼 곧은 삼각형 X)"""
    u = (s * k + ph) % 1.0
    return math.sin(math.pi * u) ** sharp


def m_flametrail(bm):
    """땅에서 솟는 짧은 불꽃 혀 무리 (2026-12-07: 가시 X → 불꽃 막): 원점에서 +Z로 0.5m 바닥 선, 혀 3개가 0.7m까지 솟아
    끝이 뒤(-Z)로 휘어 넘어감 · 가운데 혀가 가장 큼"""
    base = [V(0.04 * math.sin(i / 40 * math.pi * 1.3), 0.0, i / 40 * 0.5) for i in range(41)]
    env = lambda s: math.sin(math.pi * s) ** 0.6
    ribbon_h = lambda s: env(s) * (0.12 + 0.55 * tongues(s, 3, 0.0, 1.6) * (1.0 - 0.45 * abs(s - 0.5) * 2))
    flame_sheet(bm, base, ribbon_h, lean=0.35, rows=7)


def m_flameswirl(bm):
    """바닥을 둥글게 도는 불꽃 막 (2026-12-07 사용자: 둥글게 궤적 따라 회전 · "덩어리 별로" → "리본 느낌" → "가시 같음, 불꽃처럼"):
    원점 = 회전 중심(바닥), 반지름 1 원호(꼬리 0° → 머리 110°, Unity x = sin a · z = cos a, +Y 회전 = 머리가 앞섬) 바닥 선 위에
    세운 불꽃 띠 — 꼬리는 낮게 잦아들고 머리 쪽이 가장 높음, 위 가장자리에 크기가 제각각인 불꽃 혀 6개가 진행 반대쪽(꼬리 쪽)으로 휘어 넘어감"""
    A = math.radians(110)
    base = []
    for i in range(121):
        s = i / 120
        a = A * s
        r = 1.0 + 0.03 * math.sin(s * TAU * 1.5)
        base.append(V(math.sin(a) * r, 0.0, math.cos(a) * r))
    rnd = random.Random(7)
    amp = [rnd.uniform(0.6, 1.0) for _ in range(7)]
    def h(s):
        env = (s ** 1.3) * min(1.0, (1 - s) * 7) ** 0.7       # 꼬리 낮게 → 머리 높게, 머리 끝은 둥글게 닫힘
        k = 6
        u = s * k
        return env * (0.06 + 0.5 * amp[min(6, int(u))] * tongues(s, k, 0.0, 1.8))
    flame_sheet(bm, base, h, lean=0.9, rows=7, out_lean=0.12)


def strip(bm, cs, ws, ns, half, thick):
    """띠 하나: 중심 cs · 폭 방향 ws · 두께 방향 ns · 반폭 half(s) — 닫힌 얇은 껍질 (양 끝 막음)"""
    n = len(cs)
    rings = []
    for i in range(n):
        s = i / (n - 1)
        h = half(s)
        c, w, nn = cs[i], ws[i] * h, ns[i] * thick
        rings.append([bm.verts.new(c + w + nn), bm.verts.new(c - w + nn), bm.verts.new(c - w - nn), bm.verts.new(c + w - nn)])
    for i in range(n - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(4):
            bm.faces.new((r0[k], r0[(k + 1) % 4], r1[(k + 1) % 4], r1[k]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])


def m_torus(bm):
    """굵은 빛 고리 (2026-12-07 사용자 참고 영상: 땅에 닿을 때 연주황 도넛 고리가 펑 퍼짐): XY 평면(축 +Z, 프리팹 Flat으로 눕힘) ·
    큰 반지름 1 · 굵기 0.075 · 단면 12각"""
    R, r, N, M = 1.0, 0.075, 96, 12
    vs = []
    for i in range(N):
        a = TAU * i / N
        ca, sa = math.cos(a), math.sin(a)
        row = []
        for j in range(M):
            b = TAU * j / M
            rr = R + r * math.cos(b)
            row.append(bm.verts.new(V(ca * rr, sa * rr, r * math.sin(b))))
        vs.append(row)
    for i in range(N):
        for j in range(M):
            bm.faces.new((vs[i][j], vs[(i + 1) % N][j], vs[(i + 1) % N][(j + 1) % M], vs[i][(j + 1) % M]))


def m_spiralorb(bm):
    """나선 줄무늬 구 (참고 영상: 줄무늬가 감긴 공이 돌며 펑 피었다가 소용돌이로 납작해짐): 반지름 1, 축 +Y,
    꼭대기 가까이(위도 0.1π)에서 적도 조금 아래(0.6π)까지 띠 6줄이 1.1바퀴 감김 · 띠 사이로 빈틈 · 띠는 가운데 넓고 양 끝 가늘게"""
    K = 6
    for k in range(K):
        cs, ws, ns = [], [], []
        for i in range(81):
            s = i / 80
            th = math.pi * (0.1 + 0.5 * s)
            ph = TAU * k / K + TAU * 1.1 * s
            def P(th, ph):
                return V(math.sin(th) * math.sin(ph), math.cos(th), math.sin(th) * math.cos(ph))
            c = P(th, ph)
            t = (P(th + 0.01, ph + 0.01 * TAU * 1.1 / (0.5 * math.pi)) - c).normalized()
            nrm = c.normalized()
            w = nrm.cross(t).normalized()
            cs.append(c); ws.append(w); ns.append(nrm)
        strip(bm, cs, ws, ns, lambda s: 0.07 * math.sin(math.pi * s) ** 0.6 + 0.004, 0.012)


def m_flamecrown(bm):
    """돌며 번지는 불꽃 왕관 (참고 영상: 원을 따라 세운 짙은 연기빛 불꽃 혀들, 밑동만 밝게 빛남 → 밑동은 fx_n_crownbase):
    반지름 1 원 위에 세운 불꽃 막, 혀 13개 높이 제각각(0.35~0.75) · 회전(+Y) 반대쪽으로 휘어 넘어감 · 살짝 바깥으로 벌어짐"""
    N = 260
    base = [V(math.sin(TAU * i / N), 0.0, math.cos(TAU * i / N)) for i in range(N + 1)]
    rnd = random.Random(11)
    k = 13
    amp = [rnd.uniform(0.5, 1.0) for _ in range(k)]
    ph = [rnd.uniform(-0.12, 0.12) for _ in range(k)]
    def h(s):
        u = s * k
        i = min(k - 1, int(u))
        return 0.08 + 0.62 * amp[i] * tongues(s + ph[i] / k * 0.0, k, 0.0, 1.5)
    flame_sheet(bm, base, h, lean=0.55, rows=8, thick=0.004, out_lean=0.22)


def m_crownbase(bm):
    """불꽃 왕관 밑동의 밝은 띠 (참고 영상: 왕관 아래쪽만 하늘빛으로 환함): 반지름 1 원을 따라 낮은 띠(높이 0.1~0.17 물결),
    두께 0.03으로 불꽃 막 밑동을 감쌈"""
    N = 200
    base = [V(math.sin(TAU * i / N), 0.0, math.cos(TAU * i / N)) for i in range(N + 1)]
    flame_sheet(bm, base, lambda s: 0.12 + 0.05 * math.sin(s * TAU * 9), lean=0.0, rows=2, thick=0.03, out_lean=0.1)


def m_shockring(bm):
    """바닥 충격파 고리 (2026-12-07 사용자: 불꽃이 범위까지 퍼지면서 충격파가 따라가는 느낌): 축 +Y, 바닥에 붙은 얇은 물결 —
    단면 = 안쪽은 완만히 솟고(0.90 → 0.975에서 높이 0.06) 바깥은 가파르게 떨어지는 쐐기(바깥으로 밀려가는 파도 앞면)"""
    sec = [(0.90, 0.0), (0.945, 0.03), (0.975, 0.06), (0.99, 0.045), (1.0, 0.0)]   # 2026-12-07 너무 굵음 → 폭 0.1
    N = 128
    rows = []
    for i in range(N):
        a = TAU * i / N
        ca, sa = math.sin(a), math.cos(a)
        rows.append([bm.verts.new(V(ca * r, y, sa * r)) for r, y in sec])
    M = len(sec)
    for i in range(N):
        A, B = rows[i], rows[(i + 1) % N]
        for j in range(M):
            bm.faces.new((A[j], B[j], B[(j + 1) % M], A[(j + 1) % M]))


SHAPES = [
    ("fx_n_flameswirl", m_flameswirl), ("fx_n_torus", m_torus), ("fx_n_flamecrown", m_flamecrown), ("fx_n_crownbase", m_crownbase), ("fx_n_shockring", m_shockring),
    ("fx_n_beam", m_beam), ("fx_n_beamshell", m_beamshell), ("fx_n_frame", m_frame), ("fx_n_prism", m_prism), ("fx_n_halo", m_halo),
    ("fx_n_zodiac", m_zodiac), ("fx_n_glyph", m_glyph), ("fx_n_hand", m_hand), ("fx_n_ray", m_ray), ("fx_n_flametrail", m_flametrail),
] + [("fx_n_rn%d" % (i + 1), numeral(t)) for i, t in enumerate(ROMAN)]
ONLY = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for name, fn in SHAPES:
    if ONLY and name not in ONLY:
        continue
    build(name, fn)
print("DONE newitems", len(SHAPES))
