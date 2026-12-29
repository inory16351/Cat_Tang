# 4장 졸개 6종 + 강화형 6종 (2026-12-28). 시안 = Art/concepts/remodel/remodel_ch4_{base,plus}_{a,b}_v1.png (코덱스)
#   blender -b --factory-startup -P blender_char_ch4.py -- <soldier|ringer|dancer|assassin|knight|repairman|..._plus|all> <출력 폴더>
# 좌표 = 기본형 뼈대의 기준 자세 (키 2, 앞 = -Y, 캐릭터 왼쪽 = +X). 강화형도 기본형 뼈대를 씀
# 무기는 따로 붙은 옛 모델(Weapon_*)을 그대로 씀 → 무기 쥔 주먹은 '…Hand!' (손 뼈 100%), 자리 · 방향은 VisLab.Weap 로 잰 값
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_ch2 import *
from blender_char_ch3 import hood
PAL = dict(cloth='46464E', cloth2='85858E', cloth_in='26262B', dark='34343A', black='121215', gold='EDE8E2', gold2='A8A6AC', red='CE2A3C', red2='8C1C2A', glass='FFFFFF', glass2='9A9AA2', gem='6E6E78', eye='FF1E1E', leather='4A4A52',
           skin='F3EEEA', metal='EDE8E2', metal2='B4B2B8', glove='EDE8E2', boot='4E4E56', sole='2A2A2F', white='FFFFFF', cream='F4F0EC', glow='FF3030', lampR='FF2020', lampY='FFFFFF', brown='D9A766', brown2='A87A44', pink='B4B2B9')
PLUS = dict(PAL, cloth='36363C', cloth2='74747C', dark='28282D', gold='E2D8CE', gold2='A09A98', metal='E2D8CE', glove='E2D8CE', skin='EFE6DE', red='C0202F', red2='7E1420', boot='3A3A40')
SP1 = S1; FIST = lambda s: B(s, 'Hand') + '!'


def wrap(z, r, sy=.9, drop=.10, h=.075, bone=S2, mat='red', n=22, back=.03):
    """겹쳐 두른 목도리: 앞이 처지는 고리 두 겹 + 접힌 골"""
    for k, (dz, kr, hh, ph) in enumerate(((0, 1.0, 1.0, 0), (h * .95, .90, .82, .5))):
        def fn(u, v): a = math.cos(u); q = 2 * math.pi * v; rr = r * kr + h * hh * .55 * math.cos(q) * (1 + .12 * math.sin(3 * u + ph * 5)); return (rr * math.sin(u), -rr * math.cos(u) * sy, z + dz + back * (1 - a) - drop * (1 - .55 * k) * max(0, a) ** 2 + h * hh * math.sin(q) + .010 * math.sin(4 * u + k * 2))
        sheet(fn, [2 * math.pi * i / n for i in range(n)] + [2 * math.pi], [i / 8 for i in range(9)], .004, lambda u, v: mat, bone, inner=mat, angle=50)


def rag(n, a, b, ph=0): return lambda u: zig(n, a, b, ph)(u) + (b - a) * .22 * math.sin(5 * u + 1.3) + (b - a) * .10 * math.sin(11 * u)


def band(tab, up, lo, mat, k=1.05, n=80, a0=0, a1=2 * math.pi, inner='cloth_in', t=.014, bone=None):
    """천 위의 띠: 위 · 아래 끝이 각도 함수 (톱니 무늬 단)"""
    cl = a1 - a0 > 6.28; us = [a0 + (a1 - a0) * i / n for i in range(n if cl else n + 1)]
    return sheet(lambda a, v: on_coat(tab, a, up(a) + (lo(a) - up(a)) * v, k), us, [0, .35, .7, 1], t, lambda a, v: mat, bone, closed=cl, inner=inner)


def zig(n, a, b, ph=0): return lambda u: a + (b - a) * abs(((u * n / math.pi + ph) % 2) - 1)


def toe(x, y, w, l, h, side, mat='metal'):
    """신발코 덮개"""
    ball((x, y - l * .52, h * .42), 1, mat, B(side, 'Foot'), n=16, s=(w * 1.04, l * .34, h * .62))


def round_eye(sx, fc, x, z, r, mat='eye', ring=None):
    p = [(sx * x + r * math.cos(a), z + r * math.sin(a)) for a in lin(0, 2 * math.pi * 15 / 16, 16)]; plate(p, 0, .02, mat, H, curve=lambda a, b: fc(a, b) - .014, bevel=.004)


def curve_at(P, t):
    """점들을 지나는 매끈한 곡선"""
    n = len(P) - 1; k = min(int(t * n), n - 1); f = t * n - k; a, b, c, d = P[max(k - 1, 0)], P[k], P[k + 1], P[min(k + 2, n)]
    return .5 * ((2 * b) + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3)


def plume(p, d, L, w, white=True, bone=H):
    """깃털 장식: 납작한 몸통 + 가장자리에 불꽃처럼 갈라진 붉은 깃. white = 몸통이 흰색(기사), 아니면 붉은 몸통에 흰 속깃(병정)"""
    p, d = Vector(p), Vector(d); sd = V3(d.x, d.y, 0).normalized(); o = V3(-sd.y, sd.x, 0); up = V3(0, 0, 1); q = lambda a, b: p + sd * a * L + up * b * L
    C = [q(0, 0), q(-.10, .26), q(.02, .56), q(.34, .74), q(.72, .62), q(.96, .28), q(1.02, -.08)]; W = [.08, .20, .30, .33, .30, .22, .03]; m, m2 = ('gold', 'red') if white else ('red', 'gold')
    wd = lambda t: L * (W[min(int(t * 6), 5)] * (1 - (t * 6) % 1) + W[min(int(t * 6), 5) + 1] * ((t * 6) % 1)) if t < 1 else L * W[-1]
    ts = lin(0, 1, 15); tube([curve_at(C, t) for t in ts], [wd(t) for t in ts], m, bone, n=12, flat=.6, up=o)
    if not white:       # 속깃 (양쪽 면)
        for s in (-1, 1): tube([curve_at(C, t) + o * s * wd(t) * .36 - (curve_at(C, min(t + .02, 1)) - curve_at(C, t)).normalized().cross(o) * wd(t) * -.28 for t in lin(.06, .74, 8)], [L * k for k in (.03, .09, .13, .14, .13, .10, .06, .004)], 'gold', bone, n=7, flat=.5, up=o)
    for i, t in enumerate(lin(.20, .97, 10)):      # 불꽃 깃: 바깥쪽 · 안쪽 가장자리
        c = curve_at(C, t); g = (curve_at(C, min(1, t + .02)) - curve_at(C, max(0, t - .02))).normalized(); nm = g.cross(o).normalized(); nm = nm if nm.dot(c - q(.42, .15)) > 0 else -nm
        for e, sz in ((1, 1.0), (-1, .62)):
            l = L * (.30 + .06 * (i % 3)) * sz; b = c + nm * e * wd(t) * .62; tube([b - g * l * .30, b + nm * e * l * .10 + g * l * .20, b + nm * e * l * .34 + g * l * .66, b + nm * e * l * .42 + g * l * 1.05], [L * .035, L * .085 * sz, L * .058 * sz, .003], 'red', bone, n=7, sub=2, flat=.62, up=o)


def epaulet(c, sx, side, w=.13, l=.11, dep=.13):
    """견장: 각진 널판 + 테두리 + 끝이 갈라진 술"""
    a = B(side, 'Arm'); M = Matrix.Translation(c) @ Matrix.Rotation(sx * .16, 4, 'Y'); lathe([(.86, -.030), (1.0, -.022), (1.0, .022), (.90, .034), (.80, .026), (.001, .040)], 'metal', a, sy=dep / w, power=3.2, n=28, M4=M @ Matrix.Diagonal((w, w, 1, 1)), mats=['metal2', 'metal', 'metal', 'metal2', 'metal'])
    ball(M @ V3(-sx * w * .5, 0, .040), .022, 'gold2', a, n=10)
    for i in range(18):
        q = 2 * math.pi * i / 18; co, si = math.cos(q), math.sin(q); x = w * .93 * math.copysign(abs(co) ** .62, co); y = dep * .93 * math.copysign(abs(si) ** .62, si)
        if x * sx < -w * .5: continue
        k = l * (1 if i % 2 else .82); t = V3(co, si, 0); tube([M @ V3(x, y, -.015), M @ (V3(x, y, -k * .6) + t * .012), M @ (V3(x, y, -k) + t * .020)], [.024, .030, .016], 'metal', a, n=6, flat=.6, up=t)


def belt(z, rx, ry, h=.07, mat='metal', bk=True, bone=None):
    lathe([(rx - .02, z - h / 2), (rx, z - h / 2 + .006), (rx, z + h / 2 - .006), (rx - .02, z + h / 2)], mat, bone or SP, sy=ry / rx, n=28)
    if bk: buckle(0, z, h * .85, h * .75, -ry - .035, bone or SP, mat='metal', t=.04); plate([(-h * .5, z - h * .42), (h * .5, z - h * .42), (h * .5, z + h * .42), (-h * .5, z + h * .42)], -ry - .02, .03, 'black', bone or SP, bevel=0)


def wkey(p, d=None, R=.10, L=.17, roll=0): key(p, (.50, .55, .68), R * 1.15, L * 1.7, roll=.35)   # 높은 카메라 · 정면에서도 보이게 비스듬히


def fists(o, r, sides=('Left', 'Right'), mat='glove'):
    for side in sides:
        w, d = o[side]; sx = 1 if side == 'Left' else -1; hand(w + d * .02, d, r, mat, side, fist=True, palm=(sx * .8, .4, .3), thumb=-1 if sx > 0 else 1)


def soldier(plus=False):
    J = dict(Left=((.10, 0, .57), (.15, -.04, .34), (.17, -.03, 0)), Right=((-.10, 0, .57), (-.15, -.04, .34), (-.17, -.03, 0)))
    A = dict(Left=((.21, -.01, .98), (.34, .01, .81), (.46, 0, .72)), Right=((-.21, -.01, .98), (-.34, .01, .81), (-.45, -.01, .71)))
    ball((0, 0, 1.25), .175, 'black', H, n=20, s=(1, .95, 1)); fc = lambda x, z: -.165 * math.sqrt(max(.03, 1 - (x / .178) ** 2 - ((z - 1.25) / .185) ** 2)) - .01
    patch(fc, [(1.20, -.052, .052), (1.16, -.085, .085), (1.11, -.06, .06), (1.085, -.02, .02)], 'metal', off=.02)
    for sx in (-1, 1): moon(fc, sx, .072, 1.285, .095, .070, .12)
    # 샤코 모자
    T = Matrix.Translation((0, 0, 1.40)) @ Matrix.Rotation(-.06, 4, 'X')
    lathe([(.20, -.02), (.215, -.015), (.218, .045), (.208, .055), (.275, .27), (.292, .275), (.292, .315), (.27, .325), (.001, .31)], 'dark', H, sy=.96, n=28, M4=T, mats=['metal', 'metal', 'metal', 'dark', 'metal', 'metal', 'metal', 'dark'])
    def vis(u, w): a = 1.2 * (2 * u - 1); r = .20 + .085 * w * math.cos(a) ** .5; return T @ V3(r * math.sin(a), -r * math.cos(a) * .96, -.012 - .045 * w)
    sheet(vis, lin(0, 1, 19), [0, .4, .75, 1], .02, lambda u, w: 'metal' if w > .7 else 'cloth2', H, inner='black')
    M = T @ Matrix.Rotation(-.30, 4, 'X'); gem([(0, .22), (.055, .145), (0, .07), (-.055, .145)], -.235, .03, 'metal', H, M4=T @ Matrix.Rotation(.26, 4, 'X')); gem([(0, .185), (.028, .145), (0, .105), (-.028, .145)], -.262, .02, 'gem', H, M4=T @ Matrix.Rotation(.26, 4, 'X'))
    for a in (-1.0, 1.0): tube([T @ V3(.228 * math.sin(a * .95), -.222 * math.cos(a * .95), .06), T @ V3(.292 * math.sin(a), -.285 * math.cos(a), .27)], [.016, .016], 'cloth2', H, n=6)
    tube([T @ V3(0, -.26, .30), T @ V3(0, -.24, .37)], [.04, .028], 'metal', H, n=12); plume(T @ V3(0, -.20, .33), (.8, .35, 0), .34 if not plus else .42, 0, white=False)
    # 몸 · 코트
    lathe([(.09, 1.12), (.14, 1.10), (.20, 1.04), (.215, .97), (.185, .84), (.20, .70)][::-1], 'cloth', None, sy=.82, n=26); lathe([(.10, 1.07), (.125, 1.08), (.12, 1.13), (.095, 1.135)], 'metal', S2, sy=.9, n=20)
    tab = [(.84, .19, .16, 0), (.76, .215, .185, 0), (.58, .30, .255, .01), (.42, .37, .31, .02)]
    if not plus:
        coat(tab, lambda a: .47 - .05 * abs(math.sin(a)), 10, .42, 2 * math.pi - .42, trim=.10, trimw=.09, mat='cloth', edge='metal', n=50)
    else:
        coat([(z, x * .97, y * .97, c) for z, x, y, c in tab], zig(11, .47, .36), 9, .55, 2 * math.pi - .55, trim=.0, trimw=.01, mat='red', edge='red', inner='red2', n=70)
        coat(tab, zig(9, .60, .44), 10, .40, 2 * math.pi - .40, trim=.0, trimw=.01, mat='cloth', edge='metal', n=70); band(tab, zig(9, .66, .56), zig(9, .59, .43), 'metal', 1.05, a0=.42, a1=2 * math.pi - .42)
    belt(.80, .205, .175)
    for sx in (-1, 1):
        for i in range(2): ball((sx * .065, -.172 - .004 * i, 1.0 - .085 * i), .020, 'metal', S2, n=8, s=(1, .6, 1))
    q = lambda t: V3(-.17 + .33 * t, -.165 - .035 * math.sin(math.pi * t), .80 + .25 * t); sheet(lambda u, v: q(u) + V3(-.028, 0, .030) * (2 * v - 1), lin(0, 1, 7), [0, 1], .018, lambda u, v: 'metal', None, inner='gold2'); buckle(.02, .945, .042, .042, -.225, S2, mat='metal')
    if plus:
        plate([(.085, 1.0), (.145, 1.0), (.145, .94), (.085, .94)], -.20, .02, 'red', S2, bevel=.004); gem(star(.115, .90, .045, .02), -.21, .02, 'metal', S2)
        for i in range(2): tube([(-.19, -.10, 1.02 - i * .03), (-.13, -.19, .93 - i * .04), (-.05, -.19, .99 - i * .02)], [.009] * 3, 'brown', S2, n=5)
        gear(T @ V3(.27, -.06, .20), .085, (1, -.3, .1), H, mat='metal'); tail(T @ V3(-.27, -.02, .16), (-.35, .1, -1), .30, .13, bone=H, wav=.02); [gear((sx * .27, .06, .74), .075, (sx, .1, 0), HIP, mat='brown') for sx in (-1, 1)]
        for sx, side in SIDES: torus((sx * .30, 0, 1.12), .05, .02, 'metal', B(side, 'Arm'), n=12, m=6)
    # 견장 · 팔
    for sx, side in SIDES: epaulet((sx * .285, 0, 1.060), sx, side, .125 if not plus else .145)
    o = arms(A, [.078, .070, .062], ())
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; d = w - e; u = d.normalized(); cuff(e - u * .055, e + u * .025, .090, .086, 'red', B(side, 'ForeArm')); cuff(e + d * .28, e + d * .92, .092, .112, 'metal', B(side, 'ForeArm'), t=.03)
        if plus: cuff(e + d * .10, e + d * .30, .112, .106, 'metal', B(side, 'ForeArm'), 6, t=.03)
    fists(o, .088, ('Left',)); grip((-.50, -.02, .66), (-.85, .52, .13), (-.75, 0, -.62), .086, 'Right', bone=FIST('Right'))
    # 북
    c = V3(.12, -.31, .60); R = Matrix.Translation(c) @ Matrix.Rotation(.08, 4, 'Y'); lathe([(.001, .118), (.150, .118), (.168, .112), (.168, .075), (.155, .07), (.155, -.07), (.168, -.075), (.168, -.112), (.15, -.118), (.001, -.118)], 'metal', HIP, n=28, M4=R, mats=['white', 'metal2', 'metal', 'metal2', 'cloth2', 'metal2', 'metal', 'metal2', 'metal2'])
    band_ = lambda a, v: R @ V3(.160 * math.sin(a), -.160 * math.cos(a), .072 - (.144 * abs(((a * 8 / math.pi) % 2) - 1)) * v); sheet(band_, [2 * math.pi * i / 64 for i in range(64)], [0, .5, 1], .008, lambda a, v: 'white', HIP, closed=True, inner='white')
    tube([(-.02, -.17, .80), (.0, -.24, .72)], [.022, .022], 'metal', HIP, n=6); tube([(.21, -.15, .80), (.23, -.24, .71)], [.022, .022], 'metal', HIP, n=6)
    legs(J, .052, .2, .115, .30, boot_top=.18, foot=.13, plain=True, mat='dark')
    for sx, side in SIDES:
        x = sx * .16; ball((sx * .15, -.055, .36), .066, 'metal', B(side, 'Leg'), n=14); lathe([(.075, .15), (.095, .16), (.084, .27), (.07, .33)], 'metal', B(side, 'Leg'), (x, -.035, 0), n=18); toe(sx * .17, -.05, .115, .30, .13, side); cuff((sx * .17, -.045, .13), (sx * .17, -.045, .19), .098, .092, 'metal', B(side, 'Foot'))
        if plus: [ball((x + .10 * math.sin(q), -.035 - .10 * math.cos(q), .20), .016, 'gold2', B(side, 'Leg'), n=6) for q in (-.9, 0, .9)]
    wkey((0, .16, .97), R=.075, L=.13, roll=math.pi / 2 if not plus else 0)


def ringer(plus=False):
    J = dict(Left=((.18, 0, .66), (.27, -.02, .39), (.31, -.02, 0)), Right=((-.18, 0, .66), (-.27, -.02, .39), (-.31, -.02, 0)))
    A = dict(Left=((.40, 0, 1.10), (.56, -.02, .94), (.68, -.12, .72)), Right=((-.40, 0, 1.10), (-.57, -.04, .94), (-.65, -.14, .67)))
    # 두건: 각지고 비스듬한 외곽, 찢어진 얼굴 구멍, 꿰맨 밝은 헝겊, 뒤로 꺾인 끝 (시안 좌표)
    out = [(.03, 1.97), (-.13, 1.87), (-.30, 1.70), (-.46, 1.48), (-.40, 1.30), (-.27, 1.14), (0, 1.10), (.26, 1.14), (.40, 1.32), (.45, 1.50), (.39, 1.70), (.24, 1.88)]
    op = [(-.375, 1.475), (-.27, 1.555), (-.185, 1.60), (-.165, 1.575), (-.075, 1.675), (-.065, 1.575), (.07, 1.52), (.20, 1.41), (.27, 1.30), (.21, 1.19), (0, 1.15), (-.22, 1.18), (-.285, 1.29)]
    c = (-.03, 1.38); Ro, Ri = polar(out, c), polar(op, c); ang = lambda p: math.atan2(p[0] - c[0], p[1] - c[1]) % (2 * math.pi); us = sorted(set([round(ang(p), 5) for p in op + out] + [round(2 * math.pi * i / 30, 5) for i in range(30)])); us = [u for i, u in enumerate(us) if i == 0 or u - us[i - 1] > .03]
    def hf(u, v, off=0):
        ro, ri = Ro(u), Ri(u); br = -.40 - .05 * max(0, math.cos(u))       # 챙: 위쪽이 앞으로 나옴
        if v <= 0: r = ri + v * .10; y = br + .04 - v * .8
        elif v < .15: k = v / .15; r = ri + (ro - ri) * k ** .85; y = br + .03 + .17 * k ** 1.6
        else: k = (v - .15) / .85; r = ro * max(0, math.cos(k * math.pi / 2)) ** .55 if k < .999 else .002; y = br + .20 + (.36 - br - .20) * math.sin(k * math.pi / 2) ** 1.05
        return V3(c[0] + (r + off) * math.sin(u), y - off * (1 if v < .3 else 0), c[1] + (r + off) * math.cos(u) + .06 * math.sin(max(0, v) * math.pi) * max(0, math.cos(u)))
    vs = [-.16, -.08, 0, .05, .11, .15, .28, .42, .56, .70, .84, .95, 1.0]; sheet(hf, us, vs, .02, lambda u, v: 'black' if v < -.02 else 'metal' if v < .05 else 'cloth', H, closed=True, inner='black', angle=24)
    # 밝은 헝겊: 캐릭터 오른쪽 전부 + 이마, 끝은 톱니
    U = lin(-2.75, 1.75, 46); JG = (0, .055, -.02, .07, .01, -.045, .05); vm = lambda u: (.50 if u < -.30 else .50 - (u + .30) * .92 if u < .12 else .105) + (.40 * JG[int((u + 3) * 4.6) % 7] if u > .12 else .3 * JG[int((u + 3) * 3) % 7])
    sheet(lambda u, v: hf(u, .02 + (vm(u) - .02) * v, .014), U, [0, .15, .3, .5, .75, 1], .012, lambda u, v: 'metal', H, inner='metal', angle=24)
    on = lambda u, v, o=.028: hf(u, v, o)
    for u, v in ((-.12, .30), (.03, .165)):       # 꿰맨 자리
        q = on(u, v); nn = (q - V3(c[0], .0, c[1])).normalized(); plate([(-.055, -.020), (.055, -.020), (.055, .020), (-.055, .020)], -.012, .022, 'white', H, M4=look(q, nn) @ Matrix.Rotation(.15, 4, 'Y'), bevel=.006)
    for a, b, w_ in (((-.95, .22), (-.35, .30), .010), ((-.72, .33), (-.60, .20), .008), ((-1.15, .16), (-.90, .19), .007)): tube([on(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + .03 * math.sin(math.pi * t), .015) for t in lin(0, 1, 6)], [.002, w_, w_, w_, w_, .002], 'black', H, n=5)
    q = on(1.18, .11, .02); gem(diamond(0, 0, .022, .040), -.01, .012, 'dark', H, M4=look(q, (.35, -1, .1)))
    tube([(.08, .06, 1.76), (.26, .12, 1.86), (.45, .18, 1.86), (.60, .22, 1.76), (.64, .23, 1.62), (.57, .22, 1.56)], [.25, .19, .125, .085, .050, .008], 'cloth', H, n=8, sub=2)       # 꺾인 끝
    ball((-.02, -.02, 1.38), .33, 'black', H, n=20, s=(1, .80, .82)); fc = lambda x, z: -.02 - .264 * math.sqrt(max(.03, 1 - ((x + .02) / .335) ** 2 - ((z - 1.38) / .275) ** 2)) - .02
    for x in (-.135, .085): round_eye(1, fc, x, 1.375, .056)
    # 붉은 목도리
    wrap(1.12, .34, sy=.88, drop=.09, h=.085); plate([(-.20, 1.09), (.20, 1.09), (.08, .97), (0, .93), (-.08, .97)], 0, .035, 'red', S2, curve=lambda x, z: -.345 - .02 * (1 - abs(x) / .24) + .10 * (1.09 - z), bevel=.01)
    # 누더기 망토 (3겹)
    lathe([(.20, .42), (.27, .55), (.30, .80), (.33, 1.0), (.28, 1.12), (.14, 1.18)], 'dark', None, sy=.80, n=26)
    tab = [(1.10, .33, .27, 0), (.95, .40, .34, 0), (.72, .46, .40, .01), (.45, .56, .48, .02), (.22, .62, .53, .03)]
    coat([(z, x * .96, y * .96, c) for z, x, y, c in tab], rag(9, .37, .20), 9, trim=0, mat='red', inner='red2', n=72)
    coat(tab, rag(11, .50, .33, .4), 12, .12, 2 * math.pi - .12, trim=0, trimw=.01, mat='cloth', edge='cloth', n=88); band(tab, rag(11, .66, .52, .2), rag(11, .49, .32, .4), 'metal', 1.05, n=88, a0=.14, a1=2 * math.pi - .14)
    for sx, side in SIDES:
        CB, PB = S2 + '+' + B(side, 'Arm'), B(side, 'Shoulder') + '+' + B(side, 'Arm')      # 위팔에만 묶으면 팔을 들 때 날개처럼 솟음 → 가슴 · 어깨와 반반 (2026-12-29)
        if not plus:
            def cape(u, v): a = sx * (.45 + 1.75 * u); r = .34 + .22 * v; j = abs(((u * 6) % 1) * 2 - 1); return V3(r * math.sin(a) * 1.05, -r * math.cos(a) * .80, 1.12 - (.26 + .13 * j) * v ** 1.2)
            sheet(cape, lin(0, 1, 37), [0, .3, .6, .8, 1], .022, lambda u, v: 'cloth', CB, inner='cloth_in'); zu = lambda u: .42 + .22 * abs(((u * 6 + .5) % 1) * 2 - 1); sheet(lambda u, v: cape(u, zu(u) + (1 - zu(u)) * v) + V3(math.sin(sx * (.45 + 1.75 * u)), -math.cos(sx * (.45 + 1.75 * u)), .2) * .014, lin(0, 1, 37), [0, .5, 1], .014, lambda u, v: 'metal', CB)
        else:   # 종 모양 어깨 갑옷
            M = Matrix.Translation((sx * .47, 0, 1.05)) @ Matrix.Rotation(sx * .45, 4, 'Y'); lathe([(.23, -.13), (.25, -.125), (.215, -.05), (.20, .06), (.13, .15), (.001, .175)], 'metal', PB, M4=M, n=24, mats=['metal', 'metal2', 'metal', 'metal', 'metal'])
            for q in (-.7, 0, .7): gem([(x * .5, z) for x, z in diamond(0, 0, .07, .055)], -.215, .02, 'black', PB, M4=M @ Matrix.Rotation(q + sx * .8, 4, 'Z') @ Matrix.Translation((0, 0, .02)))
            gear((sx * .38, .16, 1.18), .10, (sx * .3, 1, .4), S2, mat='brown')
    if not plus:
        M = look((0, -.44, .82), (-.1, -1, .15)) @ Matrix.Rotation(-.45, 4, 'Y'); plate([(-.12, -.085), (.12, -.085), (.12, .085), (-.12, .085)], -.02, .05, 'metal2', S1, M4=M, bevel=.015); [ball(M @ V3(x, -.03, z), .018, 'white', S1, n=8) for x, z in ((-.08, .045), (.08, -.045))]
        plate([(-.035, -.05), (.035, -.05), (.035, .05), (-.035, .05)], 0, .015, 'gold', None, M4=look((.24, -.40, .63), (.6, -1, .1))); q = V3(.44, -.12, 1.08); [plate(z_, -.02, .02, 'white', S2 + '+' + B('Left', 'Arm'), M4=look(q, (.8, -.8, .7)) @ Matrix.Rotation(.5, 4, 'Y'), bevel=.005) for z_ in ([(-.05, -.016), (.05, -.016), (.05, .016), (-.05, .016)], [(-.016, -.05), (.016, -.05), (.016, .05), (-.016, .05)])]
    else:       # 가슴 종 · 등에 진 종탑
        def bell(c, s, bone, mat='metal'): lathe([(.001, .16), (.05, .15), (.075, .10), (.085, .02), (.105, -.05), (.14, -.09), (.14, -.11), (.11, -.10), (.001, -.08)], mat, bone, n=22, M4=Matrix.Translation(Vector(c)) @ Matrix.Scale(s, 4), mats=[mat] * 5 + ['gold2', 'black', 'black']); ball(Vector(c) + V3(0, 0, -.12 * s), .035 * s, 'brown', bone, n=10); torus(Vector(c) + V3(0, 0, .18 * s), .035 * s, .013 * s, mat, bone, n=12, m=6)
        bell((0, -.47, .80), 1.0, S1, 'pink'); gear((0, -.40, .97), .09, (0, -1, .2), S2, mat='metal')
        for sx in (-1, 1): sheet(lambda u, v: V3(sx * .30, -.27, 1.08).lerp(V3(sx * .05, -.44, .92), u) + V3(0, 0, .03) * (2 * v - 1), lin(0, 1, 5), [0, 1], .02, lambda u, v: 'metal', S2); plate([(-.055, .11), (.055, .11), (.055, -.10), (0, -.16), (-.055, -.10)], 0, .02, 'metal', None, M4=look((sx * .27, -.40, .60), (sx * .6, -1, .25))); gem(diamond(0, .02, .035, .07), -.012, .02, 'red', None, M4=look((sx * .27, -.405, .60), (sx * .6, -1, .25)))
        for x, y in ((-.10, .30), (.10, .30), (-.10, .46), (.10, .46)): tube([(x, y, 1.45), (x, y, 1.98)], [.025, .025], 'metal', S2, n=8)
        plate([(-.16, 1.98), (.16, 1.98), (.10, 2.07), (-.10, 2.07)], .24, .28, 'cloth', S2, bevel=.012); lathe([(.10, 2.07), (.05, 2.12), (.025, 2.14), (.06, 2.20), (.001, 2.30)], 'metal', S2, (0, .38, 0), n=8); plate([(-.15, 1.40), (.15, 1.40), (.13, 1.50), (-.13, 1.50)], .25, .26, 'metal', S2, bevel=.012); bell((0, .38, 1.82), .75, S2)
        for sx in (-1, 1): tube([(sx * .10, .38, 1.80), (sx * .24, .38, 1.90), (sx * .36, .36, 1.98), (sx * .43, .35, 1.94)], [.028, .028, .028, .022], 'metal', S2, n=8); bell((sx * .43, .35, 1.75), 1.0, S2); tail((sx * .30, .38, 1.90), (sx * .25, 0, -1), .40, .15, wav=.02)
    o = arms(A, [.135, .120, .100], (), mat='cloth')
    for sx, side in SIDES:
        w, d = o[side]; cuff(w - d * .20, w - d * .07, .120, .130, 'cloth2' if not plus else 'metal', B(side, 'ForeArm'), 0 if not plus else 6, t=.03)
        if plus: cuff(w - d * .06, w - d * .01, .118, .118, 'red', B(side, 'ForeArm'))
    grip((.70, -.15, .67), (.04, .88, .47), (.277, .304, -.598), .115, 'Left', bone=FIST('Left')); grip((-.67, -.17, .62), (-.16, .54, .83), (-.346, .142, -.153), .115, 'Right', bone=FIST('Right'))
    legs(J, .11, .3, .165, .36, boot_top=.24, foot=.17, plain=True, mat='dark')
    for sx, side in SIDES:
        cuff((sx * .31, -.04, .165), (sx * .31, -.04, .25), .145, .140, 'metal', B(side, 'Foot'), 8, t=.03)
        if plus: toe(sx * .31, -.04, .165, .36, .17, side)
    wkey((0, .34, .95), (0, 1, .12), .12, .20, roll=0)


def dancer(plus=False):
    J = dict(Left=((.13, .01, .85), (.18, -.02, .52), (.20, -.02, 0)), Right=((-.13, .01, .85), (-.18, -.02, .52), (-.20, -.02, 0)))
    A = dict(Left=((.15, .01, 1.24), (.36, .01, 1.07), (.55, 0, .94)), Right=((-.15, .01, 1.24), (-.36, .01, 1.07), (-.55, 0, .94)))
    M_ = 'metal'
    # 얼굴 · 머리
    ball((0, -.01, 1.50), .185, 'white', H, n=22, s=(1, .95, 1.0)); fc = lambda x, z: -.01 - .176 * math.sqrt(max(.03, 1 - (x / .187) ** 2 - ((z - 1.50) / .187) ** 2)) - .006
    for sx in (-1, 1):
        round_eye(sx, fc, .078, 1.500, .040); tube([(sx * .115, fc(sx * .115, 1.525) - .01, 1.525), (sx * .145, fc(sx * .145, 1.535) - .005, 1.54)], [.008, .003], 'black', H, n=5); tube([(sx * .045, fc(sx * .045, 1.55) - .012, 1.552), (sx * .085, fc(sx * .085, 1.56) - .012, 1.560), (sx * .12, fc(sx * .12, 1.545) - .012, 1.545)], [.004, .008, .003], 'black', H, n=5)
    lathe([(.10, 1.40), (.215, 1.46), (.245, 1.56), (.235, 1.67), (.16, 1.77), (.001, 1.80)], M_, H, (0, .055, 0), sy=.86, n=26)
    for sx in (-1, 1):   # 앞머리 · 옆 말림
        def bang(u, v): a = 1.45 * u; z = 1.785 - .02 * u - (.115 + .19 * u ** 1.3) * v; r = .222 * math.sqrt(max(.02, 1 - ((z - 1.55) / .27) ** 2)) + .012; return (sx * r * math.sin(a), .025 - r * math.cos(a) * .98, z)
        sheet(bang, lin(0, 1, 11), [0, .3, .6, .82, 1], .026, lambda u, v: 'pink' if v > .82 else M_, H, inner='metal2')
        torus((sx * .225, -.06, 1.455), .050, .032, M_, H, n=16, m=8); ball((sx * .225, -.07, 1.455), .026, 'pink', H, n=10)
    ball((0, .06, 1.86), .125, M_, H, n=20, s=(1, 1, .92)); torus((0, .05, 1.775), .10, .028, 'cloth2', H, axis='Z' if False else 'Y', n=4, m=4, M4=Matrix.Scale(.001, 4)) if False else lathe([(.115, 1.755), (.13, 1.765), (.13, 1.79), (.11, 1.80)], 'cloth2', H, (0, .055, 0), n=22)
    for a in lin(0, 2 * math.pi * 7 / 8, 8): tube([(.10 * math.sin(a), .06 - .10 * math.cos(a), 1.795), (.128 * math.sin(a), .06 - .128 * math.cos(a), 1.86), (.06 * math.sin(a), .06 - .06 * math.cos(a), 1.965)], [.007, .008, .006], 'metal2', H, n=5)
    ball((0, .06, 1.985), .035, M_, H, n=10); gem([(0, 1.90), (.05, 1.83), (.0, 1.77), (-.05, 1.83)], -.125, .04, 'metal', H); gem(diamond(0, 1.835, .022, .035), -.160, .025, 'gem' if not plus else 'red', H); [spike((sx * .075, -.09, 1.78), (sx * .35, -.35, 1), .030, .085, H, 'metal') for sx in (-1, 1)]
    # 몸통 · 퍼프 소매
    lathe([(.045, 1.26), (.045, 1.34)], 'white', H, n=12); lathe([(.15, .90), (.12, 1.00), (.125, 1.06), (.165, 1.15), (.155, 1.24), (.08, 1.285), (.045, 1.30)], M_, None, sy=.80, n=22)
    plate([(-.13, 1.20), (-.06, 1.235), (0, 1.20), (.06, 1.235), (.13, 1.20), (.08, 1.04), (0, .93), (-.08, 1.04)], 0, .02, 'pink' if not plus else 'cloth2', S2, curve=lambda x, z: -.135 * math.sqrt(max(.1, 1 - (x / .175) ** 2)) - .012 + .06 * max(0, 1.15 - z) * 1.2, bevel=.005); gem(diamond(0, 1.13, .032, .055), -.165, .025, 'gem' if not plus else 'red', S2); gem(diamond(0, .98, .020, .034), -.125, .02, 'gem', S1)
    for sx, side in SIDES: ball((sx * .175, .01, 1.225), .083, M_, B(side, 'Arm'), n=16, s=(1, 1, .92))
    # 발레 치마: 겹겹의 각진 꽃잎판
    rows = ((.985, .46, .16, 10, 0, M_), (.965, .52, .24, 10, .5, 'pink')) if not plus else ((1.01, .40, .13, 10, 0, M_), (.985, .50, .21, 10, .5, M_), (.965, .58, .31, 11, .2, 'red'))
    for z0, R, dz, n, ph, mt in rows[::-1]:
        for i in range(n):
            a = 2 * math.pi * (i + ph) / n; M = Matrix.Rotation(a, 4, 'Z'); w = 2.35 * R / n
            def pet(u, v): x = (2 * u - 1) * w * (.42 + .75 * v - (0 if v < .7 else (v - .7) * 2.6)); r = .10 + (R - .10) * v ** .8; return M @ V3(x, -r + abs(x) * .22, z0 - dz * v ** 1.5 - .02 * abs(2 * u - 1))
            sheet(pet, [0, .5, 1], [0, .4, .7, 1], .018, lambda u, v: mt, HIP, inner='cloth2' if mt != 'red' else 'red2', angle=20)
            if i % 2 == 0 and mt == M_ and R > .44: q = pet(.5, .72); gem(diamond(0, 0, .024, .042), -.02, .02, 'gem' if not plus else 'red', HIP, M4=look(q, (math.sin(a), -math.cos(a), .75)))
    o = arms(A, [.052, .050, .046], (), mat=M_)
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; ball(e, .066, M_, B(side, 'ForeArm'), n=14); d = o[side][1]; ball(w, .055, M_, B(side, 'ForeArm'), n=12); cuff(e + d * .02, e + d * .035, .062, .062, 'cloth2', B(side, 'ForeArm'), t=.01)
        if plus: cuff(w - d * .10, w - d * .03, .070, .078, M_, B(side, 'ForeArm'), 5)
        hand(w + d * .02, d, .066, 'glove', side, palm=(0, .5, .8), thumb=-sx, spread=.3, bend=.3)
    # 다리 · 토슈즈
    for sx, side in SIDES:
        a, k, f = [Vector(p) for p in J[side]]; tube([a, k + V3(0, 0, .06)], [.085, .070], M_, '~leg', n=14); tube([k - V3(0, 0, .05), V3(sx * .198, -.02, .28), V3(sx * .20, -.02, .14)], [.062, .074, .055], M_, '~leg', n=14); ball(k, .070, M_, B(side, 'Leg'), n=14); lathe([(.060, .56), (.066, .575), (.060, .59)], 'cloth2', B(side, 'UpLeg'), (sx * .178, -.015, 0), n=14)
        b = B(side, 'Foot'); x = sx * .20; tube([(x, .0, .165), (x, -.025, .10), (x, -.045, .05), (x, -.05, 0)], [.066, .088, .095, .090], M_, b, n=16, flat=.95); lathe([(.092, 0), (.098, .012), (.095, .05)], 'pink' if not plus else 'metal2', b, (x, -.05, 0), n=16); gem(diamond(x, .085, .028, .045), -.150, .02, 'gem', b)
        for s in (-1, 1): tube([(x - s * .062, -.05, .13), (x, -.095, .175), (x + s * .062, -.04, .215)], [.010] * 3, 'cloth2', b if False else B(side, 'Leg'), n=5)
        cuff((x, -.02, .225), (x, -.02, .25), .074, .074, 'cloth2', B(side, 'Leg'), t=.012)
        if plus: cuff((x, -.03, .145), (x, -.03, .215), .100, .094, M_, b, 6, t=.03)
    if plus:   # 등의 오르골 통
        R = Matrix.Translation((0, .27, 1.16)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'); lathe([(.001, -.50), (.13, -.49), (.155, -.47), (.155, -.41), (.135, -.40), (.135, .40), (.155, .41), (.155, .47), (.13, .49), (.001, .50)], 'dark', S2, n=26, M4=R, mats=['red', 'metal', 'metal', 'metal', 'cloth', 'metal', 'metal', 'metal', 'red'])
        for x in (-.30, .30): lathe([(.137, x - .025), (.142, x), (.137, x + .025)], 'red', S2, n=26, M4=R); 
        for sx in (-1, 1): spike((sx * .49, .27, 1.16), (sx, 0, 0), .035, .13, S2, 'metal'); gear((sx * .25, .30, 1.33), .10, (0, -1, .2), S2, mat='brown'); gear((sx * .20, .22, .99), .09, (0, -1, 0), S2, mat='brown')
        gem(diamond(0, 1.16, .10, .10), .39, .03, 'metal', S2, M4=None, back=1); gem(diamond(0, 1.16, .05, .05), .41, .04, 'red', S2, back=1); key((.05, .30, 1.27), (.62, .25, .80), .115, .24, roll=math.pi / 2)
    else: wkey((0, .12, 1.14), R=.095, L=.13, roll=0)


def assassin(plus=False):
    J = dict(Left=((.11, .01, .82), (.20, -.01, .50), (.26, .03, 0)), Right=((-.11, .01, .82), (-.20, -.01, .50), (-.26, .03, 0)))
    A = dict(Left=((.13, .03, 1.21), (.28, .03, 1.03), (.46, 0, .87)), Right=((-.13, .03, 1.21), (-.28, .03, 1.03), (-.44, 0, .86)))
    ball((0, .0, 1.44), .150, 'black', H, n=20, s=(1, 1, 1.0)); lathe([(.07, 1.24), (.08, 1.36)], 'black', H, n=12); fc = lambda x, z: -.148 * math.sqrt(max(.03, 1 - (x / .155) ** 2 - ((z - 1.44) / .165) ** 2)) - .008
    for sx in (-1, 1): moon(fc, sx, .070, 1.455, .100, .062, .50); R = Matrix.Translation((sx * .155, .01, 1.45)) @ Matrix.Rotation(sx * math.pi / 2, 4, 'Y'); lathe([(.05, -.02), (.056, .01), (.045, .032), (.001, .034)], 'metal', H, n=16, M4=R, mats=['metal2', 'metal', 'white'])
    # 칼날 투구: 앞은 이마 아래로 뾰족, 뒤 위로 길게 휘어 뻗음
    E = V3(.36, .40, 1.99) if not plus else V3(.38, .43, 2.04)
    ringp = lambda c, rx, ry, rz: [V3(c[0] + rx * math.sin(a), c[1] - ry * math.cos(a), c[2] + rz * math.cos(a)) for a in lin(0, 2 * math.pi * 11 / 12, 12)]
    R_ = [ringp((0, .0, 1.545), .185, .185, -.045), ringp((0, .01, 1.62), .205, .20, .01), ringp((0, .05, 1.71), .175, .175, .05), ringp((.055, .12, 1.79), .115, .115, .06), ringp((.155, .22, 1.87), .060, .06, .045)]; R_[0][0] += V3(0, -.012, -.075); n = 12
    V = [v for r in R_ for v in r] + [E]; F = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(4) for k in range(n)] + [(4 * n + k, 4 * n + (k + 1) % n, 5 * n) for k in range(n)] + [tuple(range(n))[::-1]]
    fm = lambda k: 'metal' if k in (0, 1, 2, 9, 10, 11) else 'cloth'; add(V, F, [fm(k) for i in range(4) for k in range(n)] + [fm(k) if k != 2 else 'cloth' for k in range(n)] + ['black'], H, smooth=False)
    spike((-.10, -.04, 1.66), (-.42, .05, 1), .060, .20, H, 'metal', n=5); gem(diamond(0, 1.60, .022, .045), -.215, .02, 'gem', H)
    # 목도리 · 어깨 망토 · 시계
    wrap(1.275, .150, sy=.95, drop=.05, h=.050); plate([(-.12, 1.31), (.12, 1.31), (.06, 1.22), (0, 1.19), (-.06, 1.22)], 0, .03, 'red', S2, curve=lambda x, z: -.150 - .02 * (1 - abs(x) / .12), bevel=.008)
    lathe([(.12, .84), (.135, .90), (.125, .98), (.17, 1.12), (.165, 1.22), (.08, 1.28)], 'dark', None, sy=.78, n=24)
    for sx, side in SIDES:
        lay = ((.30, .20, 0),) if not plus else ((.42, .32, 1), (.36, .24, 0))
        for L, D, rd in lay:
            def cap_(u, v): a = sx * (.50 + 2.0 * u); j = abs(((u * (2 if not plus else 4)) % 1) * 2 - 1); r = .11 + (L - .11) * v; return (r * math.sin(a) * 1.08, .02 - r * math.cos(a) * .78, 1.27 - (D * .45 + D * .75 * (j if plus else 1 - abs(2 * u - 1) * .4)) * v ** 1.2)
            sheet(cap_, lin(0, 1, 25), [0, .4, .74, .76, 1], .018, lambda u, v: 'red' if rd else 'metal' if v > .75 else 'cloth', B(side, 'Arm'), inner='red2')
        if plus:
            c = V3(sx * .30, .12, 1.36); gear((sx * .30, .17, 1.25), .10, (sx * .3, 1, .2), S2, mat='brown'); torus(c, .050, .022, 'metal', S2, n=16, m=8); M = Matrix.Translation(c) @ Matrix.Rotation(sx * .35, 4, 'Y'); tube([M @ V3(0, 0, .05), M @ V3(0, 0, .17)], [.018, .018], 'metal', S2, n=8); gem([(0, .30), (.05, .17), (0, .19), (-.05, .17)], -.015, .03, 'metal', S2, M4=M)
    clock((0, -.165, 1.10), .078, (0, -1, .12), S2, hm=(0, 0), t=.035)
    belt(.915, .145, .12, .055)
    # 갈라진 자락
    tab = [(.90, .13, .105, .01), (.80, .19, .16, .02), (.62, .27, .23, .04), (.44, .34, .30, .07)]
    coat([(z, x * .97, y * .97, c) for z, x, y, c in tab], zig(7, .62, .40), 9, .75, 2 * math.pi - .75, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=72)
    back = lambda a: zig(6, .60, .42)(a) - .06 * max(0, -math.cos(a)); coat(tab, back, 10, .62, 2 * math.pi - .62, trim=0, trimw=.10, mat='cloth', edge='metal', inner='red2', n=72)
    if plus: band(tab, zig(6, .72, .62), lambda a: back(a) + .005, 'metal', 1.05, a0=.75, a1=2 * math.pi - .75, n=72)
    for dx, w, zb, m in ((0, .075, .52, 'metal'), (-.13, .06, .62, 'metal'), (.13, .06, .62, 'metal')):
        f = lambda x, z: -.125 - (.90 - z) * .22 + abs(x) * .25; plate([(dx * .6 - w * .6, .89), (dx * .6 + w * .6, .89), (dx * 1.2 + w, zb + .14), (dx * 1.35, zb), (dx * 1.2 - w, zb + .14)], 0, .02, m, HIP, curve=lambda x, z: f(x, z) - .012, bevel=.005)
        plate([(dx * .6 - w * .32, .87), (dx * .6 + w * .32, .87), (dx * 1.2 + w * .55, zb + .15), (dx * 1.32, zb + .06), (dx * 1.2 - w * .55, zb + .15)], 0, .012, 'dark', HIP, curve=lambda x, z: f(x, z) - .022, bevel=.002)
    gem(diamond(0, .67, .024, .045), -.20, .02, 'metal', HIP)
    if plus:      # 뒤로 뻗는 깃 자락
        for sx in (-1, 1):
            for i, (l, dn) in enumerate(((.52, -.62), (.60, -.85), (.55, -1.15))): p = V3(sx * (.12 + .04 * i), .12 + .03 * i, .86); d = V3(sx * (.75 - .18 * i), .55 + .08 * i, dn).normalized(); s = V3(sx * .3, -.8, .3); sheet(lambda u, v: p + d * l * v + s.normalized() * (2 * u - 1) * .075 * math.sin(math.pi * min(1, .25 + v * .75)) ** .8, [0, .5, 1], [0, .3, .62, .64, 1], .02, lambda u, v: 'metal' if v > .63 else ('red' if i == 1 else 'cloth'), HIP, inner='red2')
    o = arms(A, [.052, .050, .046], (), mat='metal' if not plus else 'dark')
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; d = o[side][1]; ball(e, .062, 'metal', B(side, 'ForeArm'), n=14); cuff(w - d * .075, w - d * .005, .070, .078, 'metal', B(side, 'ForeArm'), 5)
        if plus: cuff(w - d * .17, w - d * .10, .072, .072, 'metal', B(side, 'ForeArm'), 5)
    fists(o, .072, ('Left',)); grip((-.48, -.01, .82), (-.60, .74, -.31), (-.70, -.1, -.70), .072, 'Right', bone=FIST('Right'))
    for sx, side in SIDES:
        a, k, f = [Vector(p) for p in J[side]]; tube([a, k + V3(0, 0, .05)], [.085, .066], 'metal' if not plus else 'dark', '~leg', n=14); tube([k - V3(0, 0, .04), V3(sx * .235, .02, .28), V3(sx * .255, .03, .16)], [.058, .068, .055], 'metal', '~leg', n=14); ball(k, .068, 'metal', B(side, 'Leg'), n=14)
        plate([(k.x - .055, .44), (k.x, .60), (k.x + .055, .44), (k.x, .36)], -.10, .03, 'metal', B(side, 'Leg'), bevel=.01); boot(sx * .26, .13, .22, .10, .27, mat='boot', side=side, cuff=None, y0=.02); toe(sx * .26, .02, .10, .27, .12, side); cuff((sx * .26, .03, .185), (sx * .26, .03, .235), .092, .100, 'metal', B(side, 'Foot'))
        if plus: cuff((sx * .24, .02, .255), (sx * .235, .02, .305), .092, .092, 'metal', B(side, 'Leg'), 6)
    if not plus: wkey((0, .14, 1.12), R=.09, L=.13, roll=0)


def knight(plus=False):
    J = dict(Left=((.14, 0, .84), (.27, 0, .46), (.35, .03, 0)), Right=((-.14, 0, .84), (-.27, 0, .46), (-.35, .03, 0)))
    A = dict(Left=((.32, .03, 1.27), (.51, .02, 1.05), (.68, -.07, .87)), Right=((-.32, .03, 1.27), (-.51, .02, 1.05), (-.67, -.07, .87)))
    # 투구
    ball((0, -.03, 1.53), .165, 'black', H, n=20, s=(1, .95, 1.05)); fc = lambda x, z: -.03 - .165 * math.sqrt(max(.03, 1 - (x / .172) ** 2)) - .008
    lathe([(.17, 1.40), (.185, 1.41), (.18, 1.50), (.178, 1.60)], 'cloth2', H, (0, 0, 0), sy=.98, n=26); patch(fc, [(1.62, -.15, .15), (1.575, -.15, .15), (1.54, -.13, .13), (1.50, -.05, .05), (1.42, -.05, .05)], 'black', off=.035)
    for sx in (-1, 1): moon(lambda x, z: fc(x, z) - .03, sx, .075, 1.575, .105, .052, .18)
    lathe([(.195, 1.585), (.205, 1.59), (.205, 1.65), (.192, 1.655), (.185, 1.69), (.14, 1.77), (.06, 1.81), (.001, 1.815)], 'metal', H, (0, -.005, 0), n=28, mats=['metal2', 'metal', 'metal2', 'metal', 'metal', 'metal', 'metal'])
    plate([(-.022, 1.80), (.022, 1.80), (.034, 1.60), (0, 1.53), (-.034, 1.60)], 0, .03, 'metal', H, curve=lambda x, z: -.225 + .9 * max(0, z - 1.66) ** 1.35, bevel=.008); [ball((.205 * math.sin(q), -.005 - .205 * math.cos(q), 1.62), .015, 'gold2', H, n=8) for q in (-1.2, -.8, -.4, .4, .8, 1.2)]
    lathe([(.045, 1.80), (.055, 1.81), (.045, 1.86), (.055, 1.875)], 'metal', H, (0, .01, 0), n=14); plume((0, .02, 1.84), (-.45, .8, 0) if not plus else (-.75, .6, 0), .40 if not plus else .48, 0)
    # 갑옷 몸통
    lathe([(.20, .88), (.225, .95), (.24, 1.04), (.31, 1.18), (.315, 1.28), (.26, 1.37), (.14, 1.42)], 'dark', None, sy=.78, power=2.3, n=30); lathe([(.17, 1.36), (.23, 1.37), (.235, 1.41), (.20, 1.445), (.17, 1.44)], 'metal', S2, sy=.90, n=24)
    bf = lambda x, z: -.245 * math.sqrt(max(.06, 1 - (x / .36) ** 2)) - .012 + .30 * max(0, 1.18 - z) * .6; plate([(-.24, 1.375), (.24, 1.375), (.265, 1.29), (.13, 1.22), (.05, 1.24), (0, 1.20), (-.05, 1.24), (-.13, 1.22), (-.265, 1.29)], 0, .03, 'metal', S2, curve=bf, bevel=.008)
    for sx in (-1, 1): plate([(sx * .03, 1.19), (sx * .24, 1.23), (sx * .20, 1.06), (sx * .03, 1.0)], 0, .02, 'cloth2', S2, curve=lambda x, z: bf(x, z) + .012, bevel=.006); torus((sx * .15, bf(.15, 1.31) - .008, 1.305), .032, .010, 'gold2', S2, n=12, m=5)
    pm = 'metal' if not plus else 'brown'; ball((0, -.285, 1.325), .032, 'metal', S2, n=10); tube([(0, -.29, 1.31), (0, -.30, 1.15)], [.013, .013], 'metal', S2, n=8); ball((0, -.305, 1.12), .055 if not plus else .065, pm, S2, n=16, s=(1, .7, 1))
    belt(.92, .245, .20, .085, bone=HIP)
    # 허리 갑옷판 + 붉은 천
    tab = [(.92, .21, .18, 0), (.80, .30, .26, .01), (.60, .40, .35, .03), (.36, .50, .44, .06)]
    if not plus:
        coat([(z, x * .97, y * .97, c) for z, x, y, c in tab], zig(8, .52, .32, .5), 9, .65, 2 * math.pi - .65, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=80)
        coat(tab, zig(8, .56, .38), 10, .60, 2 * math.pi - .60, trim=0, trimw=.01, mat='dark', edge='dark', n=80)
    else:        # 붉은 긴 망토 + 톱니 단
        def cp(u, v): a = 1.15 + (2 * math.pi - 2.3) * u; r = .24 + .36 * v ** .9; return (r * math.sin(a) * 1.08, .06 - r * math.cos(a) * .95 + .035 * math.cos(u * 34) * v, 1.36 - 1.20 * v)
        us = lin(0, 1, 97); sheet(cp, us, [0, .25, .5, .7, .86, .93], .025, lambda u, v: 'red', S2, inner='red2'); sheet(lambda u, v: cp(u, .92 + .075 * v * (1 if int(u * 34) % 2 else .45)), us, [0, .5, 1], .035, lambda u, v: 'brown', S2, inner='brown2')
    for a, w, L in ((0, .10, .42), (.75, .12, .26), (-.75, .12, .26), (1.6, .13, .26), (-1.6, .13, .26)) + (((2.4, .12, .28), (-2.4, .12, .28), (math.pi, .11, .36)) if not plus else ()):
        M = Matrix.Rotation(a, 4, 'Z'); g = lambda x, z, k=0: -.235 - (.90 - z) * .42 + abs(x) * .3 - k; pl = [(-w * .7, .905), (w * .7, .905), (w, .90 - L * .62), (0, .90 - L), (-w, .90 - L * .62)]; plate(pl, 0, .03, 'metal', HIP, M4=M, curve=lambda x, z: g(x, z), bevel=.008)
        c_ = .90 - L * .5; plate([(x * .60, c_ + (z - c_) * .74) for x, z in pl], 0, .02, 'cloth', HIP, M4=M, curve=lambda x, z: g(x, z, .014), bevel=.004)
    gem(diamond(0, .66, .028, .05), -.375, .03, 'metal', HIP)
    # 어깨 갑옷: 어깨를 덮는 둥근 판 + 목 쪽 두꺼운 테 + 못 박은 아래 테 + 밑에 겹친 판
    for sx, side in SIDES:
        b = B(side, 'Arm') + '+' + B(side, 'Shoulder'); s = 1 if not plus else 1.12; M = Matrix.Translation((sx * .385, .02, 1.255)) @ Matrix.Rotation(sx * .42, 4, 'Y') @ Matrix.Scale(s, 4); X, Y, Z = .275, .250, .235
        dome = lambda a, h, o=0: M @ V3((X + o) * math.cos(h) * math.cos(a), (Y + o) * math.cos(h) * math.sin(a), (Z + o) * math.sin(h) - .02)
        A_ = [2 * math.pi * i / 32 for i in range(32)]; hs = [-.12, .10, .28, .50, .75, 1.0, 1.25, 1.45, math.pi / 2 - .001]
        sheet(lambda a, v: dome(a, v), A_, hs, .02, lambda a, v: 'cloth2', b, closed=True, inner='black', angle=60)
        sheet(lambda a, v: dome(a, -.16 + .36 * v, .012 + .016 * math.sin(math.pi * min(1, max(0, v)))), A_, [0, .12, .5, .88, 1], .018, lambda a, v: 'metal', b, closed=True, inner='metal2', angle=40)       # 아래 테
        for q in lin(0, 2 * math.pi * 11 / 12, 12): ball(dome(q, .02, .032), .016, 'gold2', b, n=8)
        th = [(-sx * .135 / X), ]; r_ = math.sqrt(1 - th[0] ** 2); arc = [M @ V3(-sx * .135, (Y + .010) * r_ * math.sin(q), (Z + .010) * r_ * math.cos(q) - .02) for q in lin(-1.38, 1.38, 13)]; tube(arc, [.020] + [.040] * 11 + [.020], 'metal', b, n=9)      # 목 쪽 테
        lathe([(.88, -.150), (.97, -.145), (.99, -.06), (.92, -.03)], 'cloth2', B(side, 'Arm'), n=28, M4=M @ Matrix.Diagonal((X * .92, Y * .92, 1, 1)), mats=['metal', 'metal2', 'cloth2'])       # 겹친 판
        if plus: gem(diamond(0, 0, .050, .075), -.02, .035, 'metal', b, M4=look(dome(-math.pi / 2 + sx * .55, .62, .010), (sx * .45, -1, .55))); gem(diamond(0, 0, .026, .042), -.045, .03, 'red', b, M4=look(dome(-math.pi / 2 + sx * .55, .62, .010), (sx * .45, -1, .55))); gear((sx * .33, .22, 1.46), .13, (sx * .2, -1, .1), S2, teeth=10, mat='brown')
    o = arms(A, [.105, .118, .100], (), mat='dark')
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; d = w - e; f = e - a; cuff(a + f * .62, a + f * .90, .132, .136, 'cloth2', b := B(side, 'Arm'), t=.03); cuff(e + d * .08, e + d * .36, .142, .148, 'metal', B(side, 'ForeArm'), 8, t=.035); cuff(e + d * .62, e + d * .94, .130, .142, 'metal', B(side, 'ForeArm'), 8, t=.035); cuff(e + d * .37, e + d * .61, .128, .126, 'cloth2', B(side, 'ForeArm'), t=.02)
    fists(o, .118, ('Left',), 'glove'); grip((-.73, -.09, .78), (-1.0, -.02, -.09), (-.62, -.30, -.72), .118, 'Right', bone=FIST('Right'))
    legs(J, .125, .34, .18, .38, boot_top=.22, foot=.16, plain=True, mat='dark')
    for sx, side in SIDES:
        k = Vector(J[side][1]); x = sx * .335; b = B(side, 'Leg'); lathe([(.125, .20), (.15, .22), (.145, .34), (.12, .42)], 'metal', b, (x - sx * .02, .015, 0), n=20); M = look((k.x, -.13, .50), (sx * .15, -1, .1)); gem([(0, .13), (.12, .02), (.075, -.10), (-.075, -.10), (-.12, .02)], -.03, .06, 'metal', b, M4=M, back=.7); gem([(0, .06), (.055, .0), (.035, -.055), (-.035, -.055), (-.055, 0)], -.07, .03, 'cloth2', b, M4=M, back=.5)
        cuff((sx * .35, .01, .165), (sx * .35, .01, .235), .158, .165, 'metal', B(side, 'Foot'), 8, t=.03); toe(sx * .35, .01, .18, .38, .16, side)
    if not plus: wkey((0, .24, 1.17), (0, 1, .10), .125, .22, roll=0)
    else:        # 등의 큰 시계추
        torus((.24, .33, 1.78), .20, .040, 'metal', S2, n=26, m=8); [plate([(-.03, .20), (.03, .20), (.024, .27), (-.024, .27)], -.03, .06, 'metal', S2, M4=Matrix.Translation((.24, .33, 1.78)) @ Matrix.Rotation(q, 4, 'Y'), bevel=.006) for q in lin(.2, 2.9, 7)]
        tube([(.10, .28, 1.30), (.16, .33, 1.60)], [.045, .045], 'metal', S2, n=10); tube([(.24, .32, 1.95), (.24, .32, 1.76)], [.014, .014], 'brown', S2, n=8); ball((.24, .32, 1.73), .072, 'brown', S2, n=18); gear((0, .27, 1.20), .13, (0, 1, 0), S2, teeth=8, mat='brown', t=.06)


def repairman(plus=False):
    J = dict(Left=((.17, -.01, .72), (.28, -.04, .40), (.32, -.02, 0)), Right=((-.17, -.01, .72), (-.28, -.04, .40), (-.32, -.02, 0)))
    A = dict(Left=((.31, .02, 1.20), (.52, 0, 1.05), (.67, -.05, .92)), Right=((-.31, .02, 1.20), (-.52, 0, 1.05), (-.65, -.05, .94)))
    ball((0, -.02, 1.54), .275, 'black', H, n=22, s=(1, .92, .85)); fc = lambda x, z: -.02 - .255 * math.sqrt(max(.03, 1 - (x / .285) ** 2 - ((z - 1.54) / .25) ** 2)) - .01
    for sx in (-1, 1):      # 고글
        M = look((sx * .125, -.270, 1.53), (sx * .22, -1, .22)) @ Matrix.Rotation(math.pi / 2, 4, 'X'); lathe([(.095, -.05), (.122, -.045), (.125, .02), (.112, .04), (.092, .035), (.088, .012), (.001, .012)], 'metal', H, n=26, M4=M, mats=['metal2', 'metal', 'metal', 'metal', 'black', 'black']); lathe([(.062, .010), (.058, .026), (.001, .040)], 'eye', H, n=20, M4=M); ball(M @ V3(-.035, .040, .034), .018, 'white', H, n=8)
        R = Matrix.Translation((sx * .275, .03, 1.52)) @ Matrix.Rotation(sx * math.pi / 2, 4, 'Y'); lathe([(.075, -.03), (.085, .0), (.07, .04), (.001, .05)], 'metal', H, n=18, M4=R)
        if plus and sx > 0: [tube([M @ V3(0, 0, .042), M @ V3(.05 * math.cos(q), .05 * math.sin(q), .030)], [.007, .004], 'white', H, n=5) for q in (.4, 1.9, 3.4, 4.9)]
    lathe([(.278, 1.51), (.284, 1.52), (.284, 1.55), (.278, 1.56)], 'metal2', H, (0, .0, 0), sy=.92, n=30)
    # 납작 모자
    T = Matrix.Translation((0, -.01, 1.68)) @ Matrix.Rotation(-.12, 4, 'X'); lathe([(.255, -.03), (.27, -.02), (.272, .035), (.33, .10), (.345, .15), (.30, .215), (.17, .26), (.001, .275)], 'cloth2', H, sy=.96, n=30, M4=T, mats=['cloth', 'cloth', 'cloth2', 'cloth2', 'cloth2', 'cloth2', 'cloth2'])
    for q in lin(0, 2 * math.pi * 7 / 8, 8): tube([T @ V3(.333 * math.sin(q), -.320 * math.cos(q), .10), T @ V3(.348 * math.sin(q), -.334 * math.cos(q), .150), T @ V3(.305 * math.sin(q), -.293 * math.cos(q), .215), T @ V3(.172 * math.sin(q), -.165 * math.cos(q), .262)], [.010] * 4, 'cloth', H, n=5)
    def vis(u, w): a = 1.05 * (2 * u - 1); r = .262 + .10 * w * math.cos(a) ** .5; return T @ V3(r * math.sin(a), -r * math.cos(a) * .96, -.005 - .02 * w)
    sheet(vis, lin(0, 1, 19), [0, .5, 1], .024, lambda u, w: 'cloth' if not plus else 'metal', H, inner='black')
    if not plus: R = T @ look((0, -.335, .115), (0, -1, .25)) @ Matrix.Rotation(math.pi / 2, 4, 'X'); lathe([(.062, -.03), (.066, .012), (.054, .028), (.001, .036)], 'metal', H, n=20, M4=R)
    else: gear(T @ V3(0, -.335, .11), .085, (0, -1, .3), H, mat='brown')
    # 목수건
    wrap(1.29, .255, sy=.88, drop=.06, h=.062); plate([(-.26, 1.32), (.26, 1.32), (.14, 1.17), (0, 1.07), (-.14, 1.17)], 0, .035, 'red', S2, curve=lambda x, z: -.262 - .05 * (1 - abs(x) / .26) + .05 * (1.32 - z), bevel=.01)
    if plus: [tail((sx * .22, -.12, 1.33), (sx * .8, -.1, .35), .24, .15, wav=.02) for sx in (-1, 1)]
    # 몸통 · 조끼
    lathe([(.18, .64), (.30, .68), (.325, .80), (.30, 1.0), (.29, 1.15), (.23, 1.28), (.12, 1.33)], 'metal', None, sy=.80, n=28, power=2.2)
    tab = [(1.24, .27, .215, 0), (1.10, .325, .262, 0), (.95, .335, .275, 0), (.84, .345, .285, 0)]; coat(tab, lambda a: .85, 7, .36, 2 * math.pi - .36, trim=.06, trimw=.05, mat='cloth', edge='dark', n=44)
    for sx in (-1, 1):
        M = look((sx * .185, -.255, 1.02), (sx * .5, -1, 0)); plate([(-.062, -.065), (.062, -.065), (.062, .055), (-.062, .055)], -.025, .045, 'cloth2', S1, M4=M, bevel=.010); plate([(-.068, .025), (.068, .025), (.068, .07), (-.068, .07)], -.036, .045, 'cloth', S1, M4=M, bevel=.008); ball(M @ V3(0, -.042, .035), .014, 'metal', S1, n=8)
        M = look((sx * .315, -.17, .76), (sx * 1.1, -1, 0)) @ Matrix.Rotation(-sx * .1, 4, 'Y'); plate([(-.085, -.11), (.085, -.11), (.085, .075), (-.085, .075)], -.045, .08, 'metal2', HIP, M4=M, bevel=.015); plate([(-.092, .0), (0, -.03), (.092, .0), (.092, .085), (-.092, .085)], -.058, .09, 'metal', HIP, M4=M, bevel=.010); ball(M @ V3(0, -.064, .015), .016, 'gold2', HIP, n=8)
    for i in range(2): ball((0, -.262 + .0 * i, 1.03 - .10 * i), .017, 'cloth2', S1, n=8)
    belt(.835, .335, .275, .08, 'leather', bk=False, bone=HIP); gear((0, -.31, .82), .115, (0, -1, 0), HIP, teeth=8, t=.05, mat='metal'); gear((.155, -.315, .745), .065, (.2, -1, 0), HIP, teeth=7, t=.035, mat='metal' if not plus else 'brown')
    lathe([(.18, .54), (.30, .58), (.325, .68), (.33, .80)], 'dark', HIP, sy=.80, n=26, power=2.2)
    if plus: t2 = [(.80, .33, .27, 0), (.55, .44, .37, .02), (.35, .50, .42, .03)]; coat([(z, x * .97, y * .97, c) for z, x, y, c in t2], zig(9, .52, .38, .5), 7, trim=0, mat='red', inner='red2', n=72); coat(t2, zig(8, .60, .45), 7, trim=0, mat='cloth', n=72); band(t2, zig(8, .64, .56), zig(8, .59, .44), 'metal', 1.05, n=72)
    o = arms(A, [.120, .118, .105], (), mat='metal' if not plus else 'dark')
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; f = e - a; d = w - e; cuff(a + f * .55, a + f * .85, .135, .138, 'metal' if not plus else 'metal2', B(side, 'Arm'), t=.02); cuff(e + d * .25, e + d * .92, .128, .142, 'cloth2' if not plus else 'metal', B(side, 'ForeArm'), 6, t=.03); cuff(e + d * .26, e + d * .40, .140, .140, 'metal', B(side, 'ForeArm'), t=.03)
        if plus: [torus((0, 0, 0), .145, .018, 'brown', B(side, 'ForeArm'), n=22, m=6, M4=Matrix.Translation(e + d * t) @ d.to_track_quat('Y', 'Z').to_matrix().to_4x4()) for t in (-.12, .08)]
    gl = 'cloth2' if not plus else 'glove'; fists(o, .105, ('Left',), gl); grip((-.72, -.06, .88), (-.97, .17, -.16), (-.75, -.25, -.60), .105, 'Right', mat=gl, bone=FIST('Right'))
    legs(J, .125, .3, .18, .38, boot_top=.24, foot=.17, plain=True, mat='dark')
    for sx, side in SIDES:
        cuff((sx * .315, -.04, .235), (sx * .31, -.04, .325), .158, .160, 'metal', B(side, 'Leg'), 0 if not plus else 8, t=.03); M = look((sx * .285, -.175, .44), (sx * .1, -1, .1)); plate([(-.10, -.075), (.10, -.075), (.105, .07), (-.105, .07)], -.02, .05, 'metal', B(side, 'Leg'), M4=M, bevel=.018); [ball(M @ V3(x, -.022, z), .014, 'gold2', B(side, 'Leg'), n=8) for x in (-.07, .07) for z in (-.045, .04)]
        toe(sx * .32, -.04, .18, .38, .17, side, 'cloth2' if not plus else 'metal')
    # 등짐
    s = 1 if not plus else 1.12; plate([(-.29 * s, .84), (.29 * s, .84), (.29 * s, 1.36), (-.29 * s, 1.36)], .22, .24 * s, 'cloth', S2, bevel=.03, seg=2)
    for sx in (-1, 1):
        for z in (.86, 1.27): plate([(sx * .31 * s, z), (sx * .17, z), (sx * .17, z + .11), (sx * .31 * s, z + .11)], .205, .27 * s, 'metal2', S2, bevel=.012); ball((sx * .235, .22 + .255 * s, z + .055), .018, 'white', S2, n=8)
    if not plus: wkey((0, .44, 1.13), R=.115, L=.17, roll=0)
    else:
        gear((0, .52, 1.08), .13, (0, 1, 0), S2, teeth=8, t=.05, mat='brown'); gear((-.27, .34, 1.50), .19, (-.1, -1, .1), S2, teeth=11, t=.05, mat='brown'); gear((-.43, .33, 1.36), .11, (-.1, -1, .1), S2, teeth=9, t=.045, mat='brown')
        R = Matrix.Translation((.26, .34, 1.56)) @ Matrix.Rotation(math.pi / 2, 4, 'Y'); lathe([(.001, -.17), (.135, -.17), (.135, -.13), (.095, -.125), (.095, .125), (.135, .13), (.135, .17), (.001, .17)], 'brown', S2, n=24, M4=R, mats=['metal', 'metal', 'metal', 'brown', 'metal', 'metal', 'metal']); [lathe([(.094, x - .014), (.104, x), (.094, x + .014)], 'brown', S2, n=20, M4=R) for x in lin(-.10, .10, 6)]
        tube([(.43, .34, 1.56), (.50, .34, 1.56), (.50, .34, 1.45), (.57, .34, 1.45)], [.022] * 4, 'brown', S2, n=8, sub=2); tube([(.55, .34, 1.45), (.62, .34, 1.45)], [.032, .032], 'red', S2, n=10); key((0, .34, 1.36), (0, 0, 1), .13, .50, roll=0)


ALL = {}; GAZE = dict(soldier=(14, 0, 1.12), ringer=(16, 0, 1.18), dancer=(10, 0, 1.33), assassin=(14, .02, 1.30), knight=(12, 0, 1.40), repairman=(14, 0, 1.33))
for n, f in (('soldier', soldier), ('ringer', ringer), ('dancer', dancer), ('assassin', assassin), ('knight', knight), ('repairman', repairman)):
    C = 'Ch4_' + n.capitalize(); ALL[n] = (C, f, PAL); ALL[n + '_plus'] = (C + '_Plus', lambda f=f: f(True), PLUS)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f(); gaze(*GAZE[k.split('_')[0]]); out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
        finish(n, f'{out}/{n}_basecolor.png', pal)['raw'] = 1; bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend')
