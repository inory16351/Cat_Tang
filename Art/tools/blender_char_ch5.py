# 5장 졸개 5종 + 강화형 (2026-12-28). 시안 = Art/concepts/remodel/remodel_ch5_base_{a,b}_v1.png (코덱스), 강화형 = 같은 모양에 금 테 · 수정 · 갈라진 금을 더함
#   blender -b --factory-startup -P blender_char_ch5.py -- <gunner|witch|giant|assassin|caster|..._plus> <출력 폴더>
# 좌표 = 옛 뼈대의 기준 자세 (키 2, 앞 = -Y, 캐릭터 왼쪽 = +X). 무기(Weapon_*)는 따로 붙은 옛 모델 → 쥔 주먹은 손 뼈
import sys, os, random; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_ch4 import *
PAL = dict(cloth='5E3C93', cloth2='A585CF', cloth_in='2A1D40', dark='38294F', black='120D18', gold='EFBC5E', gold2='C98F3A', red='5E3C93', red2='3C2566', glass='E6D8FA', glass2='B99AE8', gem='C9A4F2', eye='FF1FB4', leather='4A3568',
           skin='F6E8D6', metal='F6E8D6', metal2='D9C3B4', glove='4C3578', boot='45306B', sole='F0C370', white='FFFFFF', cream='F6E8D6', glow='FF5CC8', lampR='FF1FB4', lampY='FFFFFF', brown='EFBC5E', brown2='C98F3A', pink='D9C6EE', stone='5E3C93', stone2='A585CF', stoned='38294F')
PLUS = dict(PAL, cloth='4B2A86', cloth2='9470C8', dark='2C1E45', red='4B2A86', gold='FFC94F', gold2='D69A2C', boot='3A2560', glove='3F2A6B', stone='4B2A86', stone2='9470C8', stoned='2C1E45')


def nstar(cx, cz, R, r, n=4, rot=0): return [(cx + (R if i % 2 == 0 else r) * math.sin(rot + math.pi * i / n), cz + (R if i % 2 == 0 else r) * math.cos(rot + math.pi * i / n)) for i in range(2 * n)]


def cracks(f, paths, w=.011, mat='gold', bone=H, off=.004):
    """금빛 균열: 겉면 함수 f(u, v) 위를 지나는 꺾인 선 (끝이 가늘어짐)"""
    for P in paths:
        q = []
        for (a, b), (c, d) in zip(P, P[1:]): q += [f(a + (c - a) * t, b + (d - b) * t) for t in (0, .34, .67)]
        q.append(f(*P[-1])); n = len(q); tube(q, [w * (1.0 if 0 < i < n - 1 else .25) * (1.25 if i % 3 == 0 else .85) for i in range(n)], mat, bone, n=6, sub=1, flat=.8)


def cowl(out, op, c, yb, mats=('cloth', 'metal', 'gold'), rimv=(.045, .075), face=True, br=-.38, top=.05):
    """각진 두건 (4장 종지기와 같은 방식): out · op = 바깥 · 얼굴 구멍 (x, z). 돌려주는 값 = 겉면 함수(각도, 0~1)"""
    Ro, Ri = polar(out, c), polar(op, c); ang = lambda p: math.atan2(p[0] - c[0], p[1] - c[1]) % (2 * math.pi); us = sorted(set([round(ang(p), 5) for p in op + out] + [round(2 * math.pi * i / 32, 5) for i in range(32)])); us = [u for i, u in enumerate(us) if i == 0 or u - us[i - 1] > .03]
    def hf(u, v, off=0):
        ro, ri = Ro(u), Ri(u); b = br - top * max(0, math.cos(u))
        if v <= 0: r = ri + v * .10; y = b + .04 - v * .8
        elif v < .15: k = v / .15; r = ri + (ro - ri) * k ** .85; y = b + .03 + .15 * k ** 1.6
        else: k = (v - .15) / .85; r = ro * max(0, math.cos(k * math.pi / 2)) ** .55 if k < .999 else .002; y = b + .18 + (yb - b - .18) * math.sin(k * math.pi / 2) ** 1.05
        return V3(c[0] + (r + off) * math.sin(u), y - off * (1 if v < .3 else 0) + off * max(0, v - .7) * 3, c[1] + (r + off) * math.cos(u) + .05 * math.sin(max(0, v) * math.pi) * max(0, math.cos(u)))
    sheet(hf, us, [-.16, -.08, 0, .05, .10, .15, .28, .42, .56, .70, .84, .95, 1.0], .02, lambda u, v: 'black' if v < -.02 else mats[0], H, closed=True, inner='black', angle=26)
    sheet(lambda u, v: hf(u, -.02 + (rimv[0] + .02) * v, .016), us, [0, .5, 1], .016, lambda u, v: mats[1], H, closed=True, inner=mats[1], angle=40); sheet(lambda u, v: hf(u, rimv[0] + (rimv[1] - rimv[0]) * v, .013), us, [0, 1], .014, lambda u, v: mats[2], H, closed=True, inner=mats[2], angle=40)
    if face: xs, zs = [p[0] for p in op], [p[1] for p in op]; w, h = max(xs) - min(xs), max(zs) - min(zs); ball((c[0], -.02, (max(zs) + min(zs)) / 2), .5, 'black', H, n=20, s=(w * 1.02, .56, h * 1.04))
    return hf


def tri_eye(x, z, y, w, h, side=1, mat='eye'):
    """시안의 세모 눈: 안쪽 아래로 뾰족"""
    plate([(x - side * w * .5, z + h * .30), (x + side * w * .5, z + h * .55), (x + side * w * .12, z - h * .5)], y, .02, mat, H, bevel=.004); plate([(x - side * w * .20, z + h * .20), (x + side * w * .10, z + h * .30), (x, z - h * .10)], y - .006, .02, 'white', H, bevel=.002)


def crystal(c, d, L, w, bone, mat='gem', n=6):
    """양 끝이 뾰족한 각진 수정"""
    c, d = Vector(c), Vector(d).normalized(); a = d.orthogonal().normalized(); b = d.cross(a); V = [c - d * L * .5]; F = []; M = []
    for k, r in ((-.12, 1), (.18, .92)): V += [c + d * L * k + (a * math.cos(2 * math.pi * i / n) + b * math.sin(2 * math.pi * i / n)) * w * r for i in range(n)]
    V.append(c + d * L * .5)
    for i in range(n): j = (i + 1) % n; F += [(0, 1 + j, 1 + i), (1 + i, 1 + j, 1 + n + j, 1 + n + i), (1 + n + i, 1 + n + j, 1 + 2 * n)]; q = ('glass', mat, 'glass2')[i % 3]; M += [mat, q, 'glass' if i % 2 else mat]
    return add(V, F, M, bone, smooth=False)


def rock(c, s, mat, bone, seed=1, n=10, cut=.12):
    """각진 바위: 위도 · 경도를 흐트러뜨린 다면체 (면이 납작하게 보임)"""
    R = random.Random(seed); c = Vector(c); V = [c + V3(0, 0, -s[2])]; rings = (-.62, .05, .66)
    for k, q in enumerate(rings):
        r = math.sqrt(1 - q * q) * (1.08 if k == 1 else 1.02)
        for i in range(n): a = 2 * math.pi * (i + .5 * (k % 2)) / n + R.uniform(-.12, .12); g = 1 + R.uniform(-cut, cut * .6); V.append(c + V3(s[0] * r * g * math.cos(a), s[1] * r * g * math.sin(a), s[2] * (q + R.uniform(-.10, .10))))
    V.append(c + V3(0, 0, s[2] * .96)); F = []; t = len(V) - 1
    for i in range(n):
        j = (i + 1) % n; F.append((0, 1 + j, 1 + i)); F.append((t, 1 + 2 * n + i, 1 + 2 * n + j))
        for k in range(2):
            a, b, d, e = 1 + k * n + i, 1 + k * n + j, 1 + (k + 1) * n + i, 1 + (k + 1) * n + j
            F += [(a, b, d), (b, e, d)] if k % 2 == 0 else [(a, b, e), (a, e, d)]
    return add(V, F, [mat] * len(F), bone, smooth=False)


def rock_crack(c, s, a0, pts, bone, w=.013):
    """바위 겉을 타는 금빛 균열: pts = (각도, 높이 -1~1)"""
    f = lambda a, q: Vector(c) + V3(s[0] * 1.03 * math.sqrt(max(.02, 1 - q * q)) * math.sin(a + a0), -s[1] * 1.03 * math.sqrt(max(.02, 1 - q * q)) * math.cos(a + a0), s[2] * q); cracks(f, pts, w, 'gold', bone)


def wgrip(pos, axis, d, r, side, mat='glove'):
    """무기 쥔 주먹. 자루가 팔뚝을 거슬러 붙은 무기는 직각으로 쥠 (WeaponGrip과 같은 규칙)"""
    a, d = Vector(axis).normalized(), Vector(d).normalized()
    if math.degrees(a.angle(d)) > 100: d = (d - a * a.dot(d)).normalized()
    return grip(pos, a, d, r, side, mat=mat, bone=FIST(side))


def star_on(M, R, r=None, mat='gold', bone=None, n=4, t=.02): gem(nstar(0, 0, R, r or R * .32, n), -.006, t, mat, bone, M4=M)


def tab_(x, w, z0, z1, f, mat, bone, edge='gold', tip=.10, k=.72, star_=True):
    """앞에 늘어진 띠: 테두리판 + 속판 + 별. f(z) = 앞면 y"""
    p = [(x - w * .7, z0), (x + w * .7, z0), (x + w, z1 + tip), (x, z1), (x - w, z1 + tip)]; plate(p, 0, .025, edge, bone, curve=lambda a, b: f(b) + abs(a - x) * .18, bevel=.006); c = (z0 + z1) / 2
    plate([(x + (a - x) * k, c + (b - c) * (.90 if b > c else .84)) for a, b in p], 0, .018, mat, bone, curve=lambda a, b: f(b) - .014 + abs(a - x) * .18, bevel=.003)
    if star_: star_on(look((x, f(c) - .022, c - .02), (0, -1, (f(c + .02) - f(c - .02)) / .04)), w * .55, w * .16, 'gold', bone, 4, .026)


def gunner(plus=False):
    J = dict(Left=((.13, 0, .77), (.23, 0, .36), (.28, -.01, 0)), Right=((-.13, 0, .77), (-.23, 0, .36), (-.28, -.01, 0))); A = dict(Left=((.30, .02, 1.12), (.48, -.02, .96), (.56, -.09, .82)), Right=((-.30, .02, 1.12), (-.48, -.02, .96), (-.55, -.08, .83)))
    hf = cowl([(0, 2.0), (-.14, 1.90), (-.33, 1.66), (-.50, 1.38), (-.40, 1.24), (-.20, 1.14), (.18, 1.14), (.36, 1.24), (.46, 1.40), (.40, 1.62), (.30, 1.84), (.12, 1.97)], [(-.03, 1.62), (-.25, 1.49), (-.40, 1.36), (-.27, 1.22), (-.08, 1.17), (.14, 1.20), (.33, 1.37), (.16, 1.52)], (-.03, 1.38), .36)
    tube([(.05, .05, 1.80), (.18, .14, 1.90), (.30, .22, 1.86), (.36, .26, 1.74), (.30, .26, 1.70)], [.22, .17, .10, .055, .006], 'cloth', H, n=8, sub=2)
    cracks(lambda u, v: hf(u, v, .010), [[(.15, .16), (-.10, .30), (.12, .45), (-.05, .62)], [(-.10, .30), (-.55, .34), (-.85, .24)], [(.12, .45), (.65, .46), (1.0, .32), (1.35, .36)], [(.65, .46), (.75, .62)], [(-.55, .34), (-.75, .52), (-1.1, .56)]], .013)
    gem([(-.17, 1.55), (-.05, 1.46), (-.06, 1.30), (-.17, 1.19), (-.28, 1.30), (-.29, 1.46)], -.300, .085, 'glass', H); tube([(-.17, -.385, 1.38), (-.17, -.30, 1.55)], [.005, .004], 'gem', H, n=4); [tube([(-.17, -.386, 1.38), (x, -.302, z)], [.006, .004], 'glass2', H, n=4) for x, z in ((-.05, 1.46), (-.06, 1.30), (-.28, 1.30), (-.29, 1.46), (-.17, 1.19))]
    tri_eye(.09, 1.39, -.305, .15, .15)
    wrap(1.10, .25, sy=.9, drop=.05, h=.050, mat='cloth2')
    # 몸 · 어깨 망토 · 코트
    lathe([(.17, .74), (.17, .90), (.21, 1.05), (.18, 1.14), (.10, 1.18)], 'dark', None, sy=.82, n=24)
    tab = [(1.10, .22, .20, .01), (1.00, .40, .31, .01), (.84, .50, .38, .02)]; vh = lambda a: .92 - .13 * max(0, math.cos(a)) ** 6 - .10 * max(0, -math.cos(a)) ** 4 - .05 * abs(math.sin(a)) ** 6; coat(tab, lambda a: vh(a) + .035 * abs(((a * 7 / math.pi) % 2) - 1), 8, trim=0, mat='cloth', n=60); band(tab, lambda a: vh(a) + .075 + .035 * abs(((a * 7 / math.pi) % 2) - 1), lambda a: vh(a) - .005 + .035 * abs(((a * 7 / math.pi) % 2) - 1), 'gold', 1.05, n=60, bone=S2)
    gem(diamond(0, 1.03, .060, .085), -.335, .04, 'gold', S2); gem(diamond(0, 1.03, .032, .050), -.365, .03, 'gem', S2)
    t2 = [(.90, .185, .16, 0), (.74, .30, .25, .01), (.52, .44, .37, .03), (.26, .58, .50, .06)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], rag(8, .42, .26), 10, .40, 2 * math.pi - .40, trim=0, trimw=.01, mat='cloth2', edge='cloth2', n=80); coat(t2, rag(7, .58, .42, .5), 10, .34, 2 * math.pi - .34, trim=0, trimw=.055, mat='cloth', edge='gold', n=80)
    cracks(lambda a, z: on_coat(t2, a, z, 1.045), [[(.75, .86), (.95, .74), (.80, .64), (1.0, .55)], [(.95, .74), (1.5, .70), (1.8, .60)], [(-.75, .84), (-1.0, .72), (-.85, .62)], [(-1.0, .72), (-1.6, .68), (-2.0, .74)], [(3.0, .82), (3.3, .68), (3.0, .58)]], .011, bone=None)
    fr = lambda z: -.17 - (.92 - z) * .28; tab_(0, .115, .92, .40, fr, 'metal', HIP, 'gold', .13)
    for sx in (-1, 1): plate([(sx * .10, .90), (sx * .19, .90), (sx * .33, .52), (sx * .25, .36), (sx * .17, .52)], 0, .02, 'metal', HIP, curve=lambda x, z: fr(z) + .02 + abs(x) * .28, bevel=.006)
    belt(.91, .19, .165, .055, 'gold', bk=False)
    # 등의 수정 통
    p0, d0 = V3(.36, .22, 1.12), V3(.52, .08, .85).normalized(); tube([p0 - d0 * .25, p0 + d0 * .12], [.085, .105], 'cloth', S2, n=12); cuff(p0 + d0 * .05, p0 + d0 * .13, .118, .122, 'gold', S2, 5, t=.025)
    for dx, dy, l in ((0, 0, .46), (-.06, -.03, .38), (.06, .02, .40)) + (((.02, -.08, .34), (-.03, .08, .36)) if plus else ()): crystal(p0 + d0 * .32 + V3(dx * .9, dy, -dx * .5), d0 + V3(dx * 2, dy * 2, -dx), l, .052, S2)
    o = arms(A, [.090, .084, .080], ())
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; d = w - e; cuff(e + d * -.05, e + d * .80, .112, .128, 'metal', B(side, 'ForeArm'), t=.035); q = e + d * .35 + V3(sx * .02, -.125, .03); gem(diamond(0, 0, .030, .045), -.004, .02, 'gold', B(side, 'ForeArm'), M4=look(q, (sx * .3, -1, .25)))
    fists(o, .095, ('Left',)); wgrip((-.58, -.08, .76), (-.91, .41, -.01), (-.09, -.08, -.16), .095, 'Right')
    legs(J, .080, .25, .125, .32, boot_top=.20, foot=.14, plain=True, mat='dark')
    for sx, side in SIDES:
        x = sx * .26; cuff((sx * .185, 0, .50), (sx * .20, 0, .55), .098, .100, 'metal', B(side, 'UpLeg'), t=.02); cuff((x, .0, .20), (x, .0, .27), .112, .116, 'gold', B(side, 'Leg'), t=.025); toe(sx * .28, -.01, .125, .32, .14, side, 'gold'); lathe([(.135, 0), (.142, .012), (.138, .035)], 'gold', B(side, 'Foot'), (sx * .28, -.045, 0), sy=1.32, n=20)
    if plus: star_on(look(hf(.05, .17, .03), (0, -1, .5)), .075, bone=H); [crystal((sx * .43, .04, 1.08), (sx * .7, 0, 1), .26, .045, B(side, 'Arm')) for sx, side in SIDES]


def witch(plus=False):
    J = dict(Left=((.16, 0, .45), (.23, 0, .22), (.24, -.01, 0)), Right=((-.16, 0, .45), (-.23, 0, .22), (-.24, -.01, 0))); A = dict(Left=((.24, .04, .94), (.41, 0, .85), (.52, -.05, .77)), Right=((-.24, .04, .94), (-.41, -.02, .85), (-.50, -.15, .78)))
    ball((0, -.01, 1.26), .225, 'black', H, n=20, s=(1, .95, .98)); tri_eye(.045, 1.255, -.242, .20, .17)
    # 머리카락: 굽이치는 다발
    for i, a in enumerate((-2.9, -2.45, -2.0, -1.55, -1.15, -.80, -.55, .85, 1.12, 1.35, 1.75, 2.2, 2.6, 3.05)):
        s, c = math.sin(a), -math.cos(a); L = .10 + .03 * (i % 3); front = abs(a) < .7; tube([(s * .16, c * .16, 1.46), (s * .25, c * .24, 1.36), (s * .30, c * .285, 1.23 if not front else 1.26), (s * .335, c * .30, 1.12 if not front else 1.20), (s * (.335 + L), c * (.30 + L * .6), 1.09 if not front else 1.17), (s * (.35 + L), c * (.32 + L * .6), 1.15 if not front else 1.21)], [.08, .100, .100, .080, .045, .008], ('cloth2', 'pink')[i % 2], H, n=8, sub=2, flat=.75, up=(s, c, 0))
    # 모자: 비스듬한 넓은 챙 + 꺾인 고깔
    T = Matrix.Translation((-.03, 0, 1.43)) @ Matrix.Rotation(.10, 4, 'Y') @ Matrix.Rotation(-.10, 4, 'X'); wv = lambda a: .035 * math.cos(2 * a + .4)
    brim = lambda u, v: T @ V3((.20 + .46 * v) * math.sin(u), -(.20 + (.40 - .13 * max(0, math.cos(u)) ** 2) * v) * math.cos(u), wv(u) * v + .05 * max(0, math.cos(u)) ** 3 * v * v + .03 * (1 - v) + .025 * v * v); U = [2 * math.pi * i / 40 for i in range(40)]
    sheet(brim, U, [0, .3, .6, .86], .030, lambda u, v: 'cloth', H, closed=True, inner='cloth_in'); sheet(lambda u, v: brim(u, .84 + .17 * v), U, [0, .5, 1], .040, lambda u, v: 'gold', H, closed=True, inner='gold', angle=60)
    C = [T @ V3(*q) for q in ((0, 0, -.02), (.0, .01, .10), (.02, .03, .27), (.07, .07, .42), (.17, .12, .50), (.29, .15, .47), (.36, .16, .38))]; R_ = [.275, .262, .205, .145, .100, .060, .012]; tube(C, R_, 'cloth', H, n=16, sub=2, up=(0, 1, 0)); cuff(T @ V3(0, 0, .02), T @ V3(0, .008, .11), .285, .272, 'metal', H, t=.02)
    cone = lambda a, v: T @ V3(.02 * v + (.272 - .21 * v ** .9) * math.sin(a), .03 * v - (.272 - .21 * v ** .9) * math.cos(a), .10 + .38 * v); cracks(cone, [[(-1.0, .10), (-.70, .30), (-.95, .50), (-.5, .66)], [(-.70, .30), (-.15, .42), (.1, .62)], [(1.3, .12), (1.7, .35), (1.4, .55)], [(3.0, .1), (2.6, .32), (3.1, .55)]], .012); [ball(cone(a, v), .020, 'gold', H, n=8) for a, v in ((-.70, .30), (-.15, .42), (1.7, .35), (2.6, .32))]
    q = C[-1]; ball(q, .042, 'gold', H, n=12); tube([q, q - V3(0, 0, .07)], [.010, .010], 'gold', H, n=6); gem(nstar(q.x, q.z - .16, .105, .035), q.y - .01, .035, 'gold', H, back=1)
    star_on(look(T @ V3(.05, -.33, .19), (.05, -1, .30)), .205, .098, 'gold', H, 8, .055); star_on(look(T @ V3(.05, -.380, .205), (.05, -1, .30)), .105, .042, 'metal', H, 8, .02)
    # 어깨 망토 · 겹치마
    lathe([(.18, .42), (.19, .62), (.17, .78), (.20, .92), (.12, 1.02)], 'dark', None, sy=.85, n=22); lathe([(.13, .98), (.21, 1.01), (.235, 1.09), (.215, 1.10), (.12, 1.05)], 'cloth', S2, sy=.92, n=24, mats=['cloth', 'gold', 'gold', 'cloth_in'])
    dress = [(.90, .20, .17, 0), (.70, .37, .32, .01), (.50, .54, .47, .03), (.22, .70, .62, .05)]
    coat([(z, x * .92, y * .92, c) for z, x, y, c in dress], rag(9, .32, .22), 9, trim=0, mat='metal', inner='cloth_in', n=72); coat([(z, x * .96, y * .96, c) for z, x, y, c in dress], rag(10, .42, .31, .5), 9, trim=0, mat='cloth2', inner='cloth_in', n=80); h_ = rag(8, .54, .42, .3); coat(dress, h_, 9, .30, 2 * math.pi - .30, trim=0, trimw=.05, mat='cloth', edge='gold', n=80); band(dress, lambda a: h_(a) + .045, lambda a: h_(a) - .005, 'gold', 1.035, a0=.32, a1=2 * math.pi - .32)
    P_ = lambda a, z: on_coat(dress, a, z, 1.04); cracks(P_, [[(.55, .78), (.75, .68), (1.05, .72), (1.3, .60)], [(.75, .68), (.85, .56)], [(-.6, .76), (-.9, .66), (-.7, .56)], [(-.9, .66), (-1.4, .70), (-1.7, .60)], [(2.8, .78), (3.15, .66), (2.8, .56)], [(3.15, .66), (3.6, .62)]], .008, bone=None); [ball(P_(a, z), .017, 'gold', None, n=8) for a, z in ((.75, .68), (1.05, .72), (-.9, .66), (-1.4, .70), (3.15, .66))]
    cp = [(1.00, .19, .17, .01), (.90, .40, .31, .01), (.74, .56, .42, .02)]; hv = lambda a: .815 - .05 * abs(((a * 5 / math.pi) % 2) - 1) - .02 * abs(math.sin(a)); coat(cp, hv, 7, .16, 2 * math.pi - .16, trim=0, trimw=.05, mat='cloth', edge='gold', n=60, bone=None); band(cp, lambda a: hv(a) + .04, lambda a: hv(a) - .005, 'gold', 1.04, a0=.18, a1=2 * math.pi - .18, n=60)
    tab_(0, .10, .86, .34, lambda z: -.185 - (.90 - z) * .58, 'metal', None, 'gold', .10); star_on(look((0, -.27, 1.0), (0, -1, .15)), .125, .060, 'gold', S2, 8, .05)
    o = arms(A, [.092, .088, .080], ())
    for sx, side in SIDES: a, e, w = [Vector(q) for q in A[side]]; d = w - e; cuff(e + d * .05, e + d * .82, .112, .130, 'metal', B(side, 'ForeArm'), t=.035); cuff(e + d * .80, e + d * .92, .134, .134, 'gold', B(side, 'ForeArm'), t=.02)
    fists(o, .092, ('Left',)); wgrip((-.51, -.19, .75), (-.36, .75, .56), (-.10, -.19, -.10), .092, 'Right')
    legs(J, .080, .2, .125, .31, boot_top=.18, foot=.13, plain=True, mat='dark')
    for sx, side in SIDES: x = sx * .24; cuff((x, .0, .185), (x, .0, .235), .112, .114, 'gold', B(side, 'Leg'), t=.022); toe(x, -.01, .125, .31, .13, side, 'gold'); star_on(look((x, -.13, .135), (0, -1, .6)), .035, bone=B(side, 'Foot'))
    if plus: [star_on(look(T @ V3(.66 * math.sin(a), -.60 * math.cos(a), .03), (math.sin(a), -math.cos(a), .2)), .07, .024, 'gold', H, 4, .03) for a in (-1.2, 1.1, 2.4, -2.4)]; [crystal((sx * .52, .10, 1.02), (sx * .5, .2, 1), .24, .04, S2) for sx in (-1, 1)]


def giant(plus=False):
    J = dict(Left=((.19, 0, 1.02), (.28, 0, .59), (.35, 0, 0)), Right=((-.19, 0, 1.02), (-.28, 0, .59), (-.35, 0, 0))); A = dict(Left=((.40, .02, 1.50), (.57, .04, 1.22), (.79, -.07, .92)), Right=((-.40, .02, 1.50), (-.57, .04, 1.22), (-.76, -.08, .93)))
    # 머리: 층진 돌 + 크림색 굴뚝
    rock((0, 0, 1.70), (.215, .20, .10), 'stone2', H, 3); rock((0, -.01, 1.80), (.185, .175, .13), 'stone2', H, 5, 8); plate([(-.155, 1.80), (.155, 1.80), (.125, 1.70), (-.125, 1.70)], -.185, .04, 'black', H, bevel=.01); lathe([(.085, 1.86), (.09, 1.93), (.075, 1.99), (.001, 2.0)], 'metal', H, n=8)
    for sx in (-1, 1): plate([(sx * .025, 1.735), (sx * .115, 1.79), (sx * .105, 1.735), (sx * .05, 1.71)], -.215, .02, 'eye', H, bevel=.003); plate([(0, 1.80), (sx * .19, 1.86), (sx * .19, 1.80), (sx * .03, 1.745)], -.205, .05, 'stone2', H, bevel=.01)
    # 몸통
    TC, TS = (0, 0, 1.40), (.43, .34, .33); rock(TC, TS, 'stone', S2, 11, 12, .07); rock((0, 0, 1.13), (.31, .25, .14), 'stoned', SP, 12, 10); rock_crack(TC, TS, 0, [[(.35, .92), (.15, .62), (.42, .30), (.05, .02), (-.25, -.30), (-.1, -.62)], [(.15, .62), (-.45, .66)], [(.42, .30), (.95, .42)], [(.05, .02), (-.05, .28)], [(3.0, .7), (3.3, .3), (3.0, -.1), (3.4, -.5)], [(3.3, .3), (2.6, .2)]], S2)
    for sx, side in SIDES:
        b = B(side, 'Arm'); b2 = b + '+' + B(side, 'Shoulder'); C1 = (sx * .54, .02, 1.46); rock(C1, (.255, .25, .24), 'stone', b2, 21 + sx, 10, .09); rock((sx * .47, .03, 1.62), (.17, .17, .13), 'stone2', b2, 23 + sx, 8, .10); rock((sx * .30, -.23, 1.50), (.09, .08, .10), 'stone2', S2, 25 + sx, 7); rock((sx * .70, .0, 1.38), (.13, .15, .14), 'stone2', b2, 27 + sx, 8); rock_crack(C1, (.265, .26, .25), sx * .5, [[(-.6, .5), (-.1, .30), (.3, .45), (.8, .25)], [(-.1, .30), (0, -.15), (.3, -.45)]], b2, .012)
        if plus: crystal((sx * .52, .04, 1.80), (sx * .35, .1, 1), .34, .06, b2); crystal((sx * .66, .03, 1.70), (sx * .8, .1, 1), .26, .05, b2)
        a, e, w = [Vector(q) for q in A[side]]; d = (w - e); f = e - a; tube([a, e], [.13, .125], 'stone2', b, n=8); fb = B(side, 'ForeArm')
        rock(e + d * .20, (.175, .17, .15), 'stone2', fb, 31 + sx, 9, .07); cuff(e + d * .18, e + d * .30, .185, .190, 'metal', fb, t=.04); tube([e + d * .25, e + d * .80], [.165, .180], 'stone', fb, n=9); cuff(e + d * .68, e + d * .90, .195, .200, 'metal', fb, 0 if not plus else 6, t=.045)
        u = d.normalized(); s_ = u.cross(V3(0, 1, 0)).normalized(); y_ = u.cross(s_); fa = lambda a_, t: e + d * t + (s_ * math.sin(a_) + y_ * math.cos(a_)) * .186; k = 0 if y_.y < 0 else math.pi; cracks(fa, [[(k - .5, .28), (k + .2, .42), (k - .2, .55), (k + .4, .68)], [(k + .2, .42), (k + .9, .38)]], .012, bone=fb)
        if side == 'Left': q = w + u * .02; hand(q, u, .155, 'stone2', side, fist=True, palm=(.8, .4, .3), thumb=-1)
    wgrip((-.77, -.11, .84), (-.67, 0, -.74), (-.23, -.12, -.32), .150, 'Right', 'stone2')
    # 허리 · 치마판
    belt(1.05, .315, .255, .075, 'gold', bk=False, bone=HIP); gem(diamond(0, 1.05, .085, .10), -.265, .05, 'gold', HIP); gem(diamond(0, 1.05, .050, .062), -.300, .04, 'gem', HIP)
    t2 = [(1.03, .30, .25, 0), (.80, .38, .33, .01), (.55, .46, .41, .02)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], rag(8, .72, .58, .5), 7, .3, 2 * math.pi - .3, trim=0, trimw=.01, mat='dark', edge='dark', n=70); coat(t2, rag(7, .80, .66), 7, .45, 2 * math.pi - .45, trim=0, trimw=.01, mat='cloth', edge='cloth', n=70); band(t2, rag(7, .86, .76, .1), rag(7, .795, .655), 'cloth2', 1.05, a0=.5, a1=2 * math.pi - .5)
    fr = lambda z: -.265 - (1.03 - z) * .20; tab_(0, .115, 1.01, .52, fr, 'metal', HIP, 'gold', .13)
    for sx in (-1, 1): plate([(sx * .11, 1.01), (sx * .33, 1.01), (sx * .36, .80), (sx * .24, .70), (sx * .13, .82)], 0, .03, 'cloth2', HIP, curve=lambda x, z: fr(z) + .01 + abs(x) * .32, bevel=.008); plate([(sx * .13, .80), (sx * .24, .74), (sx * .28, .62), (sx * .19, .68)], 0, .02, 'gold', HIP, curve=lambda x, z: fr(z) + .02 + abs(x) * .32, bevel=.005)
    for sx, side in SIDES:
        h_, k_, f_ = [Vector(q) for q in J[side]]; tube([h_, k_], [.165, .165], 'stoned', '~leg', n=10); K = (sx * .29, -.02, .53); rock(K, (.175, .175, .13), 'stone2', B(side, 'Leg'), 41 + sx, 9, .07); C2 = (sx * .315, .0, .34); rock(C2, (.195, .19, .21), 'stone', B(side, 'Leg'), 43 + sx, 9, .06); rock_crack(C2, (.20, .195, .215), 0, [[(-.7, .7), (-.1, .35), (.2, -.1), (-.2, -.5)], [(-.1, .35), (.6, .5)]], B(side, 'Leg'), .012)
        x = sx * .36; Y = [(-.21, 0), (-.225, .055), (-.17, .17), (-.13, .215), (.13, .215), (.17, .17), (.225, .055), (.21, 0)]; b = B(side, 'Foot'); V = [V3(x + p, y, z * q) for y, q, wd in ((-.34, .70, .86), (-.18, 1, 1), (.20, 1, 1)) for p, z in [(p * wd, z) for p, z in Y]]; n = len(Y); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(2) for j in range(n)] + [tuple(range(n))[::-1], tuple(range(2 * n, 3 * n))]; add(V, F, ['stone2'] * len(F), b, smooth=False)
        plate([(x - .20, .0), (x + .20, 0), (x + .20, .035), (x - .20, .035)], -.352, .05, 'stone', b, bevel=.008)


def assassin(plus=False):
    J = dict(Left=((.13, 0, 1.03), (.23, .02, .60), (.34, .04, 0)), Right=((-.13, 0, 1.03), (-.23, .02, .60), (-.34, .04, 0))); A = dict(Left=((.20, .03, 1.45), (.27, .05, 1.20), (.39, .03, 1.03)), Right=((-.20, .03, 1.45), (-.27, .05, 1.20), (-.37, .03, 1.03)))
    # 새 부리 가면
    ball((0, .05, 1.68), .138, 'black', H, n=18, s=(1, .95, 1.05)); F_ = lambda x, z: -.215 + abs(x) * 1.05 + max(0, z - 1.78) * .75 + max(0, 1.62 - z) * .35
    for sx in (-1, 1):
        P = lambda x, z, o=0: V3(sx * x, F_(x, z) - o, z); V = [P(0, 2.0), P(.115, 1.93), P(.20, 1.90), P(.165, 1.74), P(.115, 1.60), P(.035, 1.52), P(0, 1.46), P(0, 1.64), P(0, 1.82), P(.10, 1.80), V3(sx * .165, .10, 1.93), V3(sx * .175, .10, 1.74), V3(0, .16, 1.99), V3(0, .235, 1.76), V3(sx * .13, .12, 1.56), V3(0, .18, 1.55)]
        fs = [(0, 1, 9, 8), (1, 2, 3, 9), (8, 9, 7), (9, 3, 4), (9, 4, 7), (7, 4, 5), (7, 5, 6), (2, 10, 11, 3), (0, 12, 10, 1), (1, 10, 2), (10, 12, 13, 11), (11, 13, 15, 14), (3, 11, 14, 4)]; add(V, fs if sx > 0 else [f[::-1] for f in fs], ['metal', 'metal', 'metal', 'metal2', 'metal', 'metal', 'metal2', 'metal2', 'metal', 'metal', 'metal', 'metal2', 'metal2'], H, smooth=False)
        plate([(sx * .022, 1.625), (sx * .105, 1.695), (sx * .125, 1.668), (sx * .088, 1.618), (sx * .04, 1.60)], 0, .02, 'black', H, curve=lambda x, z: F_(abs(x), z) - .014, bevel=.002); plate([(sx * .035, 1.624), (sx * .098, 1.676), (sx * .108, 1.660), (sx * .078, 1.622)], 0, .02, 'eye', H, curve=lambda x, z: F_(abs(x), z) - .026, bevel=.002)
    cracks(lambda x, z: V3(x, F_(abs(x), z) - .006, z), [[(.01, 1.97), (-.03, 1.88), (.035, 1.83), (.0, 1.75), (.03, 1.69)], [(.035, 1.83), (.10, 1.85)]], .010)
    wrap(1.485, .165, sy=.95, drop=.05, h=.062, mat='cloth')
    tail((.14, .10, 1.50), (1, .15, -.22), .42, .22, wav=.03); tail((.13, .13, 1.46), (.9, .35, -.50), .34, .17, wav=.03)
    for p, l in (((.62, .20, 1.53), .13), ((.74, .20, 1.44), .16), ((.60, .22, 1.30), .13)) + ((((.72, .24, 1.62), .14), ((.84, .22, 1.55), .12)) if plus else ()): crystal(p, (1, .1, .55), l, .032, S2)
    # 몸
    lathe([(.13, 1.02), (.125, 1.12), (.16, 1.28), (.185, 1.40), (.10, 1.48)], 'dark', None, sy=.78, n=24); [plate([(sx * .02, 1.42), (sx * .13, 1.40), (sx * .12, 1.24), (sx * .015, 1.18)], 0, .015, 'cloth', S2, curve=lambda x, z: -.140 * math.sqrt(max(.1, 1 - (x / .19) ** 2)) - .010, bevel=.004) for sx in (-1, 1)]; cracks(lambda x, z: V3(x, -.165 * math.sqrt(max(.1, 1 - (x / .19) ** 2)), z), [[(.09, 1.38), (.04, 1.32), (.08, 1.26), (.03, 1.20)]], .008, bone=S2)
    belt(1.075, .145, .122, .05, 'gold')
    t2 = [(1.07, .14, .115, 0), (.92, .22, .185, .01), (.72, .30, .26, .03), (.55, .36, .31, .05)]; coat([(z, x * .94, y * .94, c) for z, x, y, c in t2], rag(7, .70, .56, .5), 8, .5, 2 * math.pi - .5, trim=0, trimw=.01, mat='dark', edge='dark', n=70)
    for a, w, L, m in ((0, .085, .44, 'dark'), (.62, .085, .40, 'cloth'), (-.62, .085, .40, 'cloth'), (1.25, .09, .42, 'cloth'), (-1.25, .09, .42, 'cloth'), (1.95, .10, .46, 'cloth'), (-1.95, .10, .46, 'cloth'), (2.65, .10, .50, 'cloth'), (-2.65, .10, .50, 'cloth')):
        M = Matrix.Rotation(a, 4, 'Z'); g = lambda x, z, k=0: -.130 - (1.07 - z) * .40 + abs(x) * .3 - k; p = [(-w * .62, 1.065), (w * .62, 1.065), (w, 1.07 - L * .66), (0, 1.07 - L), (-w, 1.07 - L * .66)]; plate(p, 0, .022, 'metal', HIP, M4=M, curve=lambda x, z: g(x, z), bevel=.006); c = 1.07 - L * .46; plate([(x * .62, c + (z - c) * .80) for x, z in p], 0, .015, m, HIP, M4=M, curve=lambda x, z: g(x, z, .012), bevel=.003)
    gem(diamond(0, .88, .032, .055), -.235, .025, 'gem', HIP)
    o = arms(A, [.066, .062, .058], (), mat='dark')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; d = w - e; M = look(a + V3(sx * .055, -.01, .0), (sx * .9, -.55, .35)); b = B(side, 'Arm'); gem([(0, .11), (.085, .03), (.06, -.09), (0, -.13), (-.06, -.09), (-.085, .03)], -.035, .05, 'metal', b, M4=M, back=1); gem(diamond(0, 0, .030, .045), -.075, .02, 'gem', b, M4=M)
        cuff(e + d * .10, e + d * .85, .078, .092, 'metal', B(side, 'ForeArm'), t=.025); gem([(0, .11), (.045, .0), (0, -.08), (-.045, .0)], -.02, .03, 'metal', B(side, 'ForeArm'), M4=look(e + d * .35 + V3(sx * .075, -.05, .0), (sx, -.5, .1))); cuff(e + d * .82, e + d * .92, .094, .094, 'gold', B(side, 'ForeArm'), t=.014)
    wgrip((-.38, .02, .97), (-.98, .04, -.17), (-.13, -.02, -.19), .078, 'Right'); wgrip((.40, .03, .96), (.26, .07, -.96), (.13, -.02, -.19), .078, 'Left')
    for sx, side in SIDES:
        h_, k_, f_ = [Vector(q) for q in J[side]]; tube([h_, k_ + V3(0, 0, .02)], [.095, .070], 'dark', '~leg', n=14); tube([k_, V3(sx * .285, .03, .36), V3(sx * .32, .04, .18)], [.070, .076, .062], 'dark', '~leg', n=14); gem([(0, .115), (.072, 0), (0, -.115), (-.072, 0)], -.055, .045, 'metal', B(side, 'Leg'), M4=look((sx * .235, -.03, .60), (sx * .15, -1, .05)), back=1); gem(diamond(0, 0, .030, .048), -.092, .02, 'gem', B(side, 'Leg'), M4=look((sx * .235, -.03, .60), (sx * .15, -1, .05)))
        x = sx * .345; boot(x, .15, .24, .115, .33, mat='boot', side=side, cuff=None, y0=.02); cuff((sx * .325, .035, .215), (sx * .325, .035, .285), .098, .108, 'gold', B(side, 'Foot'), t=.025); toe(x, .02, .115, .33, .14, side, 'metal'); star_on(look((x, -.09, .165), (0, -1, .7)), .04, bone=B(side, 'Foot'))
    if plus: [spike((sx * .10, .04, 1.90), (sx * .55, .35, 1), .035, .17, H, 'gold', n=5) for sx in (-1, 1)]


def caster(plus=False):
    J = dict(Left=((.11, 0, .88), (.18, 0, .50), (.25, .02, 0)), Right=((-.11, 0, .88), (-.18, 0, .50), (-.25, .02, 0))); A = dict(Left=((.25, .05, 1.38), (.40, .02, 1.21), (.44, -.06, 1.01)), Right=((-.25, .05, 1.38), (-.40, .02, 1.21), (-.39, -.17, 1.11)))
    hf = cowl([(0, 2.0), (-.13, 1.93), (-.20, 1.80), (-.30, 1.62), (-.42, 1.44), (-.32, 1.34), (0, 1.30), (.32, 1.34), (.42, 1.44), (.30, 1.62), (.20, 1.80), (.12, 1.94)], [(0, 1.76), (-.11, 1.68), (-.19, 1.55), (-.235, 1.43), (-.13, 1.35), (0, 1.33), (.13, 1.35), (.235, 1.43), (.19, 1.55), (.11, 1.68)], (0, 1.52), .32, rimv=(.045, .085))
    tube([(-.06, .05, 1.82), (-.16, .12, 1.90), (-.25, .17, 1.87), (-.30, .20, 1.80)], [.17, .12, .06, .006], 'cloth', H, n=7, sub=2)
    cracks(lambda x, z: V3(x, -.02 - .27 * math.sqrt(max(.05, 1 - (x / .25) ** 2 - ((z - 1.545) / .24) ** 2)) - .006, z), [[(0, 1.36), (.0, 1.45), (-.05, 1.52), (-.03, 1.58), (-.09, 1.63)], [(0, 1.45), (.06, 1.53), (.045, 1.60), (.09, 1.65)], [(-.05, 1.52), (-.13, 1.53), (-.16, 1.49)], [(.06, 1.53), (.13, 1.51)], [(-.03, 1.58), (.01, 1.66)]], .011)
    G = lambda u, v: hf(u, v, .010); cracks(G, [[(.5, .17), (.35, .30), (.0, .34), (-.4, .28), (-.55, .17)], [(.0, .34), (.0, .50), (.3, .62)], [(1.1, .16), (1.4, .32), (1.2, .48)], [(-1.1, .16), (-1.45, .30), (-1.2, .46), (-1.6, .56)], [(1.4, .32), (1.8, .30)], [(0, .50), (-.4, .62), (-.3, .78)]], .012); [star_on(look(hf(u, .13, .02), (math.sin(u), -1, .2)), .045, bone=H) for u in (-1.45, 1.45)]
    gem(diamond(0, 0, .055, .080), -.01, .04, 'gold', H, M4=look(hf(0, .06, .02), (0, -1, .3))); gem(diamond(0, 0, .034, .052), -.045, .03, 'glass', H, M4=look(hf(0, .06, .02), (0, -1, .3)))
    # 겹 깃 · 어깨 망토
    for k, (tb, hh, nn) in enumerate((([(1.36, .20, .18, .02), (1.26, .40, .32, .02), (1.10, .52, .40, .03)], 1.16, 6), ([(1.40, .19, .17, .02), (1.32, .34, .29, .02), (1.20, .42, .35, .02)], 1.27, 5))):
        hv = lambda a, hh=hh, nn=nn: hh - .05 * abs(((a * nn / math.pi) % 2) - 1) - .05 * max(0, math.cos(a)) ** 6; coat(tb, hv, 7, trim=0, mat='cloth', n=60, bone=S2 if k else None); band(tb, lambda a: hv(a) + .042, lambda a: hv(a) - .005, 'gold' if k == 0 else 'metal', 1.045, n=60, bone=S2 if k else None)
    gem(diamond(0, 1.235, .060, .080), -.385, .04, 'gold', S2); gem(diamond(0, 1.235, .034, .050), -.418, .03, 'gem', S2)
    lathe([(.16, .84), (.165, 1.0), (.20, 1.20), (.16, 1.34), (.09, 1.40)], 'dark', None, sy=.82, n=24)
    robe = [(1.02, .165, .14, 0), (.84, .27, .23, .01), (.58, .42, .36, .03), (.24, .58, .50, .05)]; coat([(z, x * .94, y * .94, c) for z, x, y, c in robe], rag(8, .36, .22, .5), 9, .30, 2 * math.pi - .30, trim=0, trimw=.01, mat='dark', edge='dark', n=72); hv = rag(8, .42, .28); coat(robe, hv, 10, .26, 2 * math.pi - .26, trim=0, trimw=.05, mat='cloth', edge='metal', n=80); band(robe, lambda a: hv(a) + .11 + .05 * math.sin(5 * a), lambda a: hv(a) - .005, 'metal', 1.045, a0=.28, a1=2 * math.pi - .28)
    cracks(lambda a, z: on_coat(robe, a, z, 1.03), [[(.7, .95), (.9, .84), (.7, .74), (1.0, .64), (.8, .56)], [(.9, .84), (1.4, .80), (1.6, .68), (1.4, .58)], [(-.7, .95), (-.95, .82), (-.75, .72), (-1.0, .62)], [(-.95, .82), (-1.5, .78), (-1.7, .66)], [(2.8, .95), (3.1, .82), (2.7, .72), (3.1, .60)], [(3.1, .82), (3.6, .76), (3.8, .64)]], .012, bone=None)
    belt(1.03, .185, .16, .05, 'gold', bk=False); fr = lambda z: -.150 - (1.03 - z) * .50; tab_(0, .10, 1.09, .44, fr, 'cloth', HIP, 'metal', .12)
    for sx in (-1, 1): M = look((sx * .235, -.285, .77), (sx * .55, -1, .35)); plate([(-.062, -.095), (.062, -.095), (.062, .095), (-.062, .095)], -.02, .03, 'metal', HIP, M4=M, bevel=.008); plate([(-.044, -.075), (.044, -.075), (.044, .075), (-.044, .075)], -.032, .02, 'cloth', HIP, M4=M, bevel=.004); star_on(M @ Matrix.Translation((0, -.04, 0)), .042, bone=HIP); tube([M @ V3(0, 0, .09), (sx * .16, -.13, 1.02)], [.012, .012], 'gold', HIP, n=6)
    o = arms(A, [.090, .092, .088], ())
    for sx, side in SIDES: a, e, w = [Vector(q) for q in A[side]]; d = w - e; cuff(e - d * .10, e + d * .72, .118, .150, 'metal', B(side, 'ForeArm'), t=.045); cuff(e + d * .70, e + d * .80, .155, .155, 'gold', B(side, 'ForeArm'), t=.02); gem(diamond(0, 0, .034, .050), -.006, .02, 'gold', B(side, 'ForeArm'), M4=look(e + d * .30 + V3(sx * .06, -.128, .03), (sx * .5, -1, .2)))
    fists(o, .100, ('Left',)); wgrip((-.39, -.19, 1.10), (-.19, -.98, -.11), (.01, -.21, -.11), .100, 'Right')
    legs(J, .085, .25, .125, .32, boot_top=.21, foot=.14, plain=True, mat='dark')
    for sx, side in SIDES: x = sx * .25; cuff((sx * .235, .015, .21), (sx * .235, .015, .275), .115, .118, 'gold', B(side, 'Leg'), t=.025); star_on(look((sx * .235, -.115, .245), (0, -1, .1)), .045, mat='metal', bone=B(side, 'Leg')); toe(x, .02, .125, .32, .14, side, 'metal')
    if plus: [crystal((sx * .30, .22, 1.50), (sx * .55, .25, 1), .36, .055, S2) for sx in (-1, 1)]; [crystal((sx * .42, .20, 1.34), (sx * .9, .25, .7), .28, .045, S2) for sx in (-1, 1)]


def phantom(plus=False):
    """거울 허상: 뼈 없이 네 조각(Body · Hand_L · Hand_R · Orbit)이 떠다님. 손 · 궤도는 제 자리 그대로 만들고 유니티에서 따로 움직임"""
    b = 'Body'; out, op = [(0, 1.88), (-.40, 1.52), (0, 1.30), (.40, 1.52)], [(0, 1.74), (-.25, 1.53), (0, 1.38), (.25, 1.53)]
    n0 = len(parts); hf = cowl(out, op, (0, 1.55), .34, rimv=(.0, .10), mats=('cloth', 'gold', 'metal'), br=-.34, top=.03)
    crystal((0, -.23, 1.56), (0, 0, 1), .36, .155, H, 'glass', 8); tri_eye(.095, 1.545, -.40, .13, .13)
    for o in parts[n0:]: o['bone'] = b
    star_on(look((0, .36, 1.56), (0, 1, .1)), .20, .055, 'gold', b)
    tube([(0, -.32, 1.32), (0, -.33, 1.22)], [.014, .014], 'gold', b, n=6); star_on(look((0, -.335, 1.16), (0, -1, .1)), .125, .042, 'gold', b, 4, .045)
    wrap(1.255, .19, sy=.95, drop=.05, h=.055, mat='cloth2')
    # 몸: 속은 어두운 옷, 앞은 밝은 유리 판, 깃털처럼 갈라진 망토 조각
    lathe([(.02, .62), (.13, .80), (.17, 1.0), (.18, 1.14), (.10, 1.26)], 'dark', b, sy=.85, n=22)
    fr = lambda x, z: -.205 - (1.14 - z) * .10 + abs(x) * .45; p = [(-.07, 1.13), (.07, 1.13), (.15, .86), (0, .52), (-.15, .86)]; plate(p, 0, .03, 'metal', b, curve=fr, bevel=.008); plate([(x * .78, .86 + (z - .86) * .82) for x, z in p], 0, .02, 'glass', b, curve=lambda x, z: fr(x, z) - .018, bevel=.004); star_on(look((0, -.262, .90), (0, -1, .1)), .085, bone=b)
    for i, a in enumerate((.62, 1.05, 1.5, 1.95, 2.4, 2.85)):
        for sx in (-1, 1):
            M = Matrix.Rotation(sx * a, 4, 'Z'); L = .60 + .08 * (i % 2); w = .150; y = lambda x, z, k=0: -.165 - (1.12 - z) * .56 + abs(x) * .28 - k; q = [(-w * .6, 1.12), (w * .6, 1.12), (w, 1.12 - L * .62), (w * .35, 1.12 - L * .72), (0, 1.12 - L), (-w * .35, 1.12 - L * .72), (-w, 1.12 - L * .62)]
            plate(q, 0, .025, 'cloth2' if i % 2 else 'cloth', b, M4=M, curve=lambda x, z: y(x, z), bevel=.006); plate([(-w * .8, 1.12 - L * .60), (w * .8, 1.12 - L * .60), (w * .82, 1.12 - L * .63), (w * .30, 1.12 - L * .72), (0, 1.12 - L * .95), (-w * .30, 1.12 - L * .72), (-w * .82, 1.12 - L * .63)], 0, .02, 'pink', b, M4=M, curve=lambda x, z: y(x, z, .014), bevel=.003)
    cp = [(1.24, .15, .14, 0), (1.16, .30, .24, .01), (1.00, .45, .34, .02)]; hv = lambda a: 1.03 - .07 * abs(((a * 4 / math.pi) % 2) - 1) + .04 * max(0, math.cos(a)) ** 6; coat(cp, hv, 7, .2, 2 * math.pi - .2, trim=0, mat='cloth', n=56, bone=b); band(cp, lambda a: hv(a) + .06, lambda a: hv(a) - .005, 'metal', 1.045, a0=.22, a1=2 * math.pi - .22, n=56, bone=b); band(cp, lambda a: hv(a) + .075, lambda a: hv(a) + .055, 'gold', 1.055, a0=.22, a1=2 * math.pi - .22, n=56, bone=b); cracks(lambda a, z: on_coat(cp, a, z, 1.06), [[(sx * .5, 1.16), (sx * .8, 1.12), (sx * .7, 1.08)] for sx in (-1, 1)], .010, bone=b); star_on(look((0, .365, 1.03), (0, 1, .3)), .10, bone=b)
    for sx in (-1, 1): tube([(sx * .20, 0, 1.10), (sx * .36, -.06, 1.04), (sx * .47, -.11, 1.03)], [.075, .065, .050], 'dark', b, n=12)
    for c, L, w in (((0, -.02, .28), .34, .062), ((-.17, 0, .42), .26, .050), ((.16, .02, .44), .22, .045)): crystal(c, (0, 0, 1), L, w, b)
    # 흰 장갑: 손바닥을 위로
    for sx, bn in ((1, 'Hand_L'), (-1, 'Hand_R')):
        W = V3(sx * .50, -.12, 1.03); cuff(W - V3(sx * .03, 0, 0), W + V3(sx * .035, -.01, .005), .060, .066, 'gold', bn, t=.016); ball(W + V3(sx * .13, -.03, .01), .10, 'metal', bn, n=14, s=(1.05, .85, .62), M4=None)
        for k, (dy, l) in enumerate(((-.085, .15), (-.03, .18), (.025, .17), (.075, .13))): q = W + V3(sx * .18, dy - .01, .02); tube([q, q + V3(sx * l * .5, dy * .35, .005), q + V3(sx * l * .85, dy * .5, .055), q + V3(sx * l, dy * .55, .105)], [.040, .038, .035, .024], 'metal', bn, n=9, sub=2)
        tube([W + V3(sx * .07, -.08, .03), W + V3(sx * .08, -.14, .07), W + V3(sx * .07, -.165, .135)], [.040, .037, .024], 'metal', bn, n=9)
    # 궤도: 끊긴 금 고리 + 수정 · 별
    T = Matrix.Translation((0, .02, 1.56)) @ Matrix.Rotation(.30, 4, 'Y') @ Matrix.Rotation(-.18, 4, 'X'); f = lambda a, r=.62: T @ V3(r * math.sin(a), -r * math.cos(a), 0)
    for a, e in ((.55, 2.45), (2.75, 4.2), (4.5, 5.75)): n = 14; tube([f(a + (e - a) * i / n) for i in range(n + 1)], [.004 + .018 * math.sin(math.pi * i / n) ** .6 for i in range(n + 1)], 'gold', 'Orbit', n=7, sub=1)
    for a in (1.45, 3.4, 5.1): q = f(a); star_on(look(q, (math.sin(a), -math.cos(a), .2)), .075, .024, 'gold', 'Orbit', 4, .03)
    for a, r, h, l in ((.35, .66, .05, .24), (2.6, .64, .10, .26), (4.35, .66, .02, .22)) + (((5.95, .70, .0, .20), (1.9, .74, -.10, .22), (3.7, .74, -.12, .22)) if plus else ()): crystal(f(a, r) + V3(0, 0, h), (.25, .1, 1), l, .050, 'Orbit')


ALL = {}; GAZE = dict(gunner=(16, 0, 1.16), witch=(24, 0, 1.05), giant=(8, 0, 1.66), assassin=(14, 0, 1.52), caster=(16, 0, 1.36), phantom=(0, 0, 1))
for n, f in (('gunner', gunner), ('witch', witch), ('giant', giant), ('assassin', assassin), ('caster', caster), ('phantom', phantom)):
    C = 'Ch5_' + n.capitalize(); ALL[n] = (C, f, PAL); ALL[n + '_plus'] = (C + '_Plus', lambda f=f: f(True), PLUS)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f(); gaze(*GAZE[k.split('_')[0]]); out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
        finish(n, f'{out}/{n}_basecolor.png', pal)['raw'] = 1; bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend')
