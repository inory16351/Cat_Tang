# 3장 적 다시 만들기 (2026-12-28). 정면 = 원화(Art/tripo_input/ch3/*_main.png) 좌표 그대로, 옆 · 뒤 · 위 = 기존 모델 여섯 방향 사진 참고
#   blender -b -P Art/tools/blender_char_ch3.py -- <이름|all> <출력 폴더>
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_lib import *
import blender_char_lib as L

PAL = dict(cloth='6B4E93', cloth2='54407D', cloth_in='4A2140', dark='3C3A5C', black='0F0D1B', gold='E0B040', gold2='B98A32', red='A8264A', red2='7E1E3E', glass='9DEBF0', glass2='2F6E8E', gem='C22A50',
           eye='FFE23C', leather='2E2B48', skin='C9A08C', metal='6B6C93', glove='46456D', boot='3A3859', sole='26243C', pink='F0A0D8', white='E8F4FF', cream='E8D9B0')


def view(cx, base, scale):
    s = 2 / scale; return (lambda x, y: ((x - cx) * s, (base - y) * s)), s


def hood(P, outer, opening, yf, yb, rim=.045, tip=None, mat='cloth', edge='gold'):
    """두건: 바깥 외곽선 · 얼굴 구멍(둘 다 원화 좌표) + 앞뒤 깊이"""
    out = [P(*p) for p in outer]; op = [P(*p) for p in opening]; c = (sum(p[0] for p in op) / len(op), sum(p[1] for p in op) / len(op))
    Ro, Ri = polar(smooth_poly(out, 5), c), polar(op, c); us = [2 * math.pi * i / 40 for i in range(40)]
    vs = [-.16, -.1, 0, .06, .14, .26, .4, .55, .7, .84, .95, 1.0]; zc = c[1]
    def fn(u, v):
        ro, ri = Ro(u), Ri(u)
        if v <= 0: r = ri - (-v) * .12; y = yf + .05 + (-v) * .9                      # 구멍 안쪽으로 말려 들어감
        elif v < .15: k = v / .14; r = ri + (ro - ri) * k ** .8; y = yf + .05 * (1 - math.sin(k * math.pi)) + .1 * k * k
        else:
            k = (v - .14) / .86; r = ro * (max(math.cos(k * math.pi / 2), 0) ** .62 if k < .999 else .002); y = yf + .1 + (yb - yf - .1) * math.sin(k * math.pi / 2) ** 1.15
        z = c[1] + r * math.cos(u)
        if tip and v > .15: z += tip * math.sin((v - .14) / .86 * math.pi) * .5
        return (c[0] + r * math.sin(u), y, z)
    sheet(fn, us, vs, .02, lambda u, v: 'black' if v < -.12 else edge if v < .06 else mat(u, v) if callable(mat) else mat, 'mixamorig:Head', closed=True, inner='black')
    return c, Ri


def coat(tab, hem, vs_n=12, a0=None, a1=None, trim=.05, thick=.02, mat='cloth', edge='gold', inner='red2', power=2.2, n=48, trimw=.07, bone=None, open_fn=None, hem_mat=None):
    """코트 · 치마: tab = (높이, 가로 반지름, 세로 반지름, y중심) 위→아래, hem(각도) = 밑단 높이. 각도 0 = 앞, a0~a1 만 덮음(앞이 트임)"""
    zt = tab[0][0]; tb = [(-z, *r) for z, *r in tab]; closed = a0 is None
    us = [2 * math.pi * i / n for i in range(n)] if closed else sorted(set([a0, a0 + trimw] + lin(a0 + trimw * 1.8, a1 - trimw * 1.8, n - 4) + [a1 - trimw, a1])); vs = lin(0, 1 - trim * 2.2, vs_n - 3) + [1 - trim, 1 - trim * .5, 1]
    def fn(u, v):
        z = zt + (hem(u) - zt) * v; rx, ry, yc = interp(tb, -z); w = u
        if open_fn: w = open_fn(u, z)
        e = 2 / power; s, c = math.sin(w), -math.cos(w)
        return (rx * math.copysign(abs(s) ** e, s), yc + ry * math.copysign(abs(c) ** e, c), z)
    return sheet(fn, us, vs, thick, lambda u, v: edge if not closed and (u < a0 + trimw or u > a1 - trimw) else (hem_mat or edge) if v > 1 - trim else mat, bone, closed=closed, inner=inner)


def limb(pts, rad, mat, bones=None, **k):
    """팔 · 다리: 점 3개를 위 · 아래 두 뼈로. 가중치는 원래 모델에서 옮겨 받음"""
    return tube(pts, rad, mat, '~arm', **k)


def cuff(a, b, r0, r1, mat, bone, rivet=0, t=.022):
    a, b = Vector(a), Vector(b); d = b - a; M = Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); l = d.length
    lathe([(r0 - t, 0), (r0, .006), (r0 + .004, l * .5), (r1, l - .006), (r1 - t, l), (r1 - t * 1.6, l * .7)], mat, bone, n=20, M4=M)
    for i in range(rivet):
        q = 2 * math.pi * i / rivet; ball(M @ Vector(((r0 + r1) / 2 * math.cos(q), (r0 + r1) / 2 * math.sin(q), l * .5)), .016, 'gold2', bone, n=8)


def face(c, rx, rz, y, mat='black'):
    ball((c[0], y + .12, c[1]), 1, mat, 'mixamorig:Head', n=24, s=(rx, .14, rz))


H, S2, HIP = 'mixamorig:Head', 'mixamorig:Spine2', 'mixamorig:Hips'


def shooter():
    P, s = view(212, 540, 530)
    # 두건 + 거울 얼굴
    outer = [(212, 30), (258, 48), (288, 92), (302, 135), (318, 168), (292, 196), (212, 212), (132, 196), (106, 168), (122, 135), (136, 92), (166, 48)]
    op = [(212 + 63 * math.sin(2 * math.pi * i / 32), 130 - 84 * math.cos(2 * math.pi * i / 32)) for i in range(32)]
    c, Ri = hood(P, outer, op, -.36, .40, tip=.05)
    face(c, .22, .30, -.33)
    fy = lambda x, z: -.33 + .12 - .14 * math.sqrt(max(0, 1 - ((x - c[0]) / .225) ** 2 * .8 - ((z - c[1]) / .305) ** 2 * .8)) - .012
    for poly, lines in (([(172, 92), (186, 72), (240, 76), (250, 88), (222, 104), (206, 118), (176, 142), (156, 140)], [(P(200, 60), P(214, 130))]), ([(226, 200), (222, 178), (240, 166), (262, 162), (256, 184), (240, 200)], [])):
        cracked([P(*p) for p in poly], lines, 0, .012, H, curve=fy)
    for sx in (-1, 1): eye(*P(212 + sx * 27, 154), .062, .037, 0, sx, curve=lambda x, z: fy(x, z) - .004)
    # 이마 · 턱 장식
    x, z = P(212, 40)
    gem([P(*p) for p in [(212, 8), (229, 38), (212, 66), (195, 38)]], -.40, .05, 'gold', H); gem([P(*p) for p in [(212, 20), (221, 39), (212, 56), (203, 39)]], -.43, .045, 'gem', H)
    for sx in (-1, 1): tube([P3(P, 212 + sx * 10, 58, -.39), P3(P, 212 + sx * 26, 48, -.40), P3(P, 212 + sx * 38, 40, -.39), P3(P, 212 + sx * 34, 32, -.385)], [.018, .026, .024, .014], 'gold', H, n=8)
    ball(P3(P, 212, 216, -.37), .05, 'gold', H, n=12, s=(1.1, .7, .9)); [ball(P3(P, 212 + q * 13, 212, -.375), .032, 'gold', H, n=10) for q in (-1, 1)]
    # 몸 · 코트
    top = P(0, 196)[1]; Z = lambda y: P(0, y)[1]
    lathe([(.15, Z(212)), (.2, Z(232)), (.225, Z(262)), (.215, Z(300)), (.2, Z(335)), (.22, Z(365)), (.2, Z(420)), (.1, Z(440))], 'dark', None, (0, 0, 0), 1, .82, 28)
    tab = [(Z(214), .17, .15, 0), (Z(232), .235, .19, 0), (Z(265), .245, .205, 0), (Z(300), .235, .20, 0), (Z(335), .225, .195, 0), (Z(360), .27, .22, .01), (Z(400), .36, .30, .03), (Z(440), .45, .37, .05), (Z(478), .52, .43, .06)]
    hem = lambda a: Z(462) + .035 * math.cos(a * 6) + .02 * math.cos(a)
    op_a = lambda u, z: math.pi + (u - math.pi) * (1 if z > Z(372) else 1 - .16 * min(1, (Z(372) - z) / .3))
    coat(tab, hem, 16, .045, 2 * math.pi - .045, trim=.055, trimw=.055, open_fn=op_a, inner='red', edge='gold')
    # 허리띠 둘
    for y, w in ((298, .25), (345, .245)):
        lathe([(w - .012, Z(y) - .036), (w + .012, Z(y) - .032), (w + .012, Z(y) + .032), (w - .012, Z(y) + .036)], 'leather', 'mixamorig:Spine', sy=.86, power=2.2)
        buckle(0, Z(y), .075, .062, -.262, 'mixamorig:Spine')
    # 목도리
    lathe([(.15, Z(222)), (.215, Z(232)), (.225, Z(222)), (.19, Z(206)), (.12, Z(200))], 'red', S2, sy=.92, n=24)
    plate([P(*p) for p in [(172, 222), (252, 222), (236, 246), (212, 280), (188, 246)]], 0, .025, 'red', S2, curve=lambda x, z: -.225 - .02 * (1 - abs(x) / .2), bevel=.006)
    # 어깨 유리 조각
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        for (a, b, t) in (((250, 212), (300, 262), 0), ((262, 216), (316, 250), .05), ((250, 224), (284, 282), -.05)):
            p0, p1 = P(*a), P(*b); d = Vector((p1[0] - p0[0], p1[1] - p0[1])); n = Vector((-d.y, d.x)).normalized() * .055
            poly = [(sx * q[0], q[1]) for q in (p0, (p0[0] + d.x * .5 + n.x, p0[1] + d.y * .5 + n.y), p1, (p0[0] + d.x * .6 - n.x * 1.1, p0[1] + d.y * .6 - n.y * 1.1))]
            gem(poly, -.03 + t * 1.6, .05, 'glass', f'mixamorig:{side}Shoulder', back=.9)
        lathe([(.02, .07), (.085, .045), (.115, 0), (.105, -.03)], 'cloth2', f'mixamorig:{side}Arm', (sx * .262, 0, Z(236)), n=16)
    # 팔 (그림 오른쪽 = 왼팔, 벌림)
    Lw = P3(P, 330, 326, -.05); limb([P3(P, 262, 232, 0), P3(P, 300, 282, .03), Lw], [.085, .078, .07], 'dark', None, up=(0, 1, 0))
    cuff(P3(P, 316, 308, -.03), P3(P, 344, 344, -.07), .092, .118, 'gold', 'mixamorig:LeftForeArm', 0)
    hand(Lw + Vector((.03, -.01, -.045)), (.62, -.12, -.75), .078, 'glove', 'Left', palm=(.5, .8, .3), thumb=-1, bend=.25)
    Rw = P3(P, 98, 330, -.10); limb([P3(P, 162, 232, 0), P3(P, 124, 284, .02), Rw], [.085, .078, .07], 'dark', None)
    cuff(P3(P, 112, 312, -.06), P3(P, 84, 340, -.13), .09, .112, 'gold', 'mixamorig:RightForeArm', 0)
    # 손거울 (자루를 감아 쥠)
    RH = 'mixamorig:RightHand'; r = .088; d = Vector((-.55, -.45, -.5)).normalized(); q = Rw + d * 1.95 * r; grip(q, (-.05, -.12, 1), d, r, 'Right')
    lathe([(.012, -.17), (.036, -.155), (.036, -.125), (.022, -.11), (.024, .10), (.042, .13), (.034, .17), (.03, .20)], 'gold', RH, q, n=12)
    mark('Muzzle', q + Vector((0, -.03, .36)), RH); n0 = len(parts); m = q + Vector((0, 0, .36)); torus(m, .135, .026, 'gold', RH, sx=1, sz=1.2, n=24)
    lathe([(.13, -.012), (.13, .012)], 'gold2', RH, n=24, M4=Matrix.Translation(m) @ Matrix.Rotation(math.pi / 2, 4, 'X') @ Matrix.Diagonal((1, 1.2, 1, 1)))
    ring = [(m.x + .118 * math.sin(2 * math.pi * i / 18), m.z + .142 * math.cos(2 * math.pi * i / 18)) for i in range(18)]
    cracked(ring, [((m.x - .1, m.z - .05), (m.x + .1, m.z + .09)), ((m.x - .06, m.z + .12), (m.x + .03, m.z - .12))], m.y - .024, .014, RH)
    MB = Matrix.Translation(m) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Translation(-m); cracked(ring, [((m.x - .1, m.z + .02), (m.x + .1, m.z - .1)), ((m.x + .04, m.z + .12), (m.x + .0, m.z - .12))], m.y - .024, .014, RH, M4=MB)   # 뒷면도 거울
    gem([(m.x, m.z + .27), (m.x + .042, m.z + .2), (m.x, m.z + .145), (m.x - .042, m.z + .2)], m.y - .01, .035, 'gem', RH, back=.8)
    for o in parts[n0:]: tf(o, Matrix.Translation(q) @ Matrix.Rotation(math.radians(-40), 4, 'Z') @ Matrix.Translation(-q))   # 던지는 동작에서 거울 면이 앞을 보게
    # 다리 · 장화
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        x = sx * .245; tube([(sx * .15, .03, Z(430)), (x * .95, .03, Z(470)), (x, .03, Z(500))], [.1, .095, .09], 'dark', f'mixamorig:{side}Leg', n=16)
        boot(x, .15, .27, .135, .26, side=side, cuff=None); lathe([(.098, .2), (.118, .205), (.118, .27), (.098, .275)], 'leather', f'mixamorig:{side}Foot', (x, .02, 0), n=18)
        buckle(x, .238, .05, .042, -.115, f'mixamorig:{side}Foot', t=.022)
    key((.02, .20, Z(262)), (.62, .55, .42), .088, .27, roll=.5)


def P3(P, x, y, d): a = P(x, y); return Vector((a[0], d, a[1]))


def legs(P, Z, x, hip, top, w=.135, l=.26, foot=.15, r=.095, mat='dark', cuff_=None, y0=.02, boot_top=.25):
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        tube([(sx * x * .72, .02, hip), (sx * x * .95, .02, (hip + top) / 2), (sx * x, y0, top)], [r * 1.15, r * 1.02, r], mat, '~leg', n=16)
        boot(sx * x, foot, boot_top, w, l, side=side, cuff=None, y0=y0)
        if cuff_: cuff_(sx * x, side)


def diamond(cx, cz, w, h): return [(cx, cz + h), (cx + w, cz), (cx, cz - h), (cx - w, cz)]


def blade():
    P, s = view(783, 532, 512); Z = lambda y: P(0, y)[1]; SW = 'mixamorig:RightHand'
    outer = [(783, 22), (838, 62), (892, 136), (872, 162), (806, 212), (783, 218), (760, 212), (694, 162), (668, 136), (728, 62)]
    op = [(783, 48), (864, 130), (783, 202), (702, 130)]
    op2 = [P(*p) for p in op]
    c, Ri = hood(P, [(a, b) for a, b in outer], [(783 + 82 * math.copysign(abs(math.sin(t)) ** 1.5, math.sin(t)), 128 - 78 * math.copysign(abs(math.cos(t)) ** 1.5, math.cos(t))) for t in [2 * math.pi * i / 32 for i in range(32)]], -.36, .44, tip=.06)
    face(c, .27, .27, -.33)
    fy = lambda x, z: -.33 + .12 - .14 * math.sqrt(max(0, 1 - ((x - c[0]) / .285) ** 2 * .8 - ((z - c[1]) / .285) ** 2 * .8)) - .012
    cracked([P(*p) for p in [(760, 88), (783, 78), (812, 92), (806, 112), (794, 134), (784, 150), (772, 132), (756, 112)]], [(P(800, 78), P(766, 140))], 0, .012, H, curve=fy)
    cracked([P(*p) for p in [(748, 166), (768, 172), (786, 160), (806, 170), (822, 160), (810, 184), (783, 200), (758, 186)]], [(P(783, 150), P(790, 205))], 0, .012, H, curve=fy)
    for sx in (-1, 1): eye(*P(783 + sx * 30, 140), .072, .038, 0, sx, curve=lambda x, z: fy(x, z) - .004)
    gem([P(*p) for p in star2(783, 40, 32, 17)], -.40, .05, 'gold', H); gem([P(*p) for p in [(783, 18), (795, 40), (783, 62), (771, 40)]], -.43, .045, 'gem', H)
    for sx in (-1, 1):   # 두건 뿔 장식
        q = P3(P, 783 + sx * 56, 72, -.16); lathe([(.05, 0), (.03, .06), (.004, .13)], 'gold', H, n=8, M4=Matrix.Translation(q) @ Vector((sx * .6, -.25, .75)).to_track_quat('Z', 'Y').to_matrix().to_4x4())
    # 몸
    lathe([(.14, Z(214)), (.22, Z(236)), (.235, Z(262)), (.21, Z(300)), (.215, Z(325)), (.2, Z(400))], 'dark', None, sy=.8)
    tab = [(Z(292), .225, .19, 0), (Z(325), .25, .21, 0), (Z(360), .33, .27, .01), (Z(400), .41, .32, .02), (Z(425), .45, .34, .02)]
    zig = lambda a: Z(405) + .05 * abs(math.sin(a * 2.5)) - .03
    coat(tab, zig, 12, .28, 2 * math.pi - .28, trim=.1, trimw=.12, mat='dark', inner='cloth_in')
    coat([(Z(292), .215, .18, 0), (Z(360), .28, .23, .01), (Z(430), .36, .28, .02)], lambda a: Z(432) - .035 * (1 if round(a / math.pi * 12) % 2 else -1), 10, edge='cloth2', mat='cloth', n=24, inner='cloth_in')
    for y in (283, 306):
        lathe([(.225, Z(y) - .03), (.24, Z(y) - .026), (.24, Z(y) + .026), (.225, Z(y) + .03)], 'leather', 'mixamorig:Spine', sy=.84); buckle(0, Z(y), .075, .045, -.24, 'mixamorig:Spine')
    # 망토: 왼 어깨에서 넓게 휘날림
    def cape(u, v):
        a = -.95 + 2.3 * u; r = .26 + .10 * v + .42 * v * v * max(0, u) ** 1.2; z = Z(212) - (Z(212) - Z(470 - 70 * u)) * v + (.05 * math.sin(u * 40) if v > .93 else 0)
        return (r * math.sin(a) + .03, .05 + (.20 + .22 * v) * math.cos(a) + .03 * math.sin(u * 14) * v, z)
    sheet(cape, lin(0, 1, 34), lin(0, .92, 9) + [1], .022, lambda u, v: 'cloth2', None, inner='cloth', out=None)
    def shawl(u, v):   # 붉은 어깨 숄
        a = math.pi + (-1.15 + 3.5 * u); r = .20 + .15 * v + .07 * math.sin(u * math.pi) * v
        return (r * math.sin(a) * 1.05, r * math.cos(a) * .92 * 1, Z(204) - (.17 + .16 * math.sin(u * math.pi)) * v)
    sheet(shawl, lin(0, 1, 26), lin(0, 1, 6), .03, lambda u, v: 'red', S2, inner='red2')
    b = P3(P, 798, 240, -.27); lathe([(.085, -.02), (.095, 0), (.085, .02), (.06, .03)], 'gold', S2, n=20, M4=Matrix.Translation(b) @ Matrix.Rotation(math.pi / 2, 4, 'X')); ball(b + Vector((0, -.025, 0)), .058, 'glass', S2, n=14, s=(1, .5, 1))
    for i in range(8): a = i * math.pi / 4; gem([(b.x + .09 * math.sin(a - .15), b.z + .09 * math.cos(a - .15)), (b.x + .135 * math.sin(a), b.z + .135 * math.cos(a)), (b.x + .09 * math.sin(a + .15), b.z + .09 * math.cos(a + .15))], b.y, .02, 'gold', S2, back=.8)
    # 오른 어깨 유리 비늘
    for i, (a, b_) in enumerate((((722, 182), (668, 196)), ((716, 196), (658, 216)), ((714, 210), (654, 236)), ((722, 176), (690, 170)))):
        for d in (-.10, .02, .12):
            p0, p1 = P(*a), P(*b_); D = Vector((p1[0] - p0[0], p1[1] - p0[1])); n = Vector((-D.y, D.x)).normalized() * .05
            gem([p0, (p0[0] + D.x * .5 + n.x, p0[1] + D.y * .5 + n.y), (p1[0] + d * .1, p1[1]), (p0[0] + D.x * .5 - n.x, p0[1] + D.y * .5 - n.y)], d, .035, 'glass', 'mixamorig:RightArm', back=.9)
    # 팔 + 검
    Rw = P3(P, 640, 318, -.10); limb([P3(P, 716, 224, 0), P3(P, 672, 268, .02), Rw], [.09, .085, .075], 'dark', None)
    cuff(P3(P, 684, 252, .01), P3(P, 664, 278, .01), .105, .108, 'gold', 'mixamorig:RightArm', 6); cuff(P3(P, 660, 284, -.03), P3(P, 644, 312, -.09), .10, .098, 'gold', 'mixamorig:RightForeArm', 6)
    r = .092; d = Vector((-.35, -.35, -.87)).normalized(); G = Rw + d * 1.95 * r; D = Vector((-.34, -.74, -.58)).normalized(); LN = (P3(P, 582, 528, -.24) - P3(P, 632, 336, -.17)).length * 1.25   # 거울 검객 칼날은 판정에 맞춰 원화보다 길게
    grip(G, D, d, r, 'Right'); g0 = G + D * .125; M = Matrix.Translation(g0) @ D.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    lathe([(.012, -.29), (.048, -.27), (.044, -.235), (.024, -.215), (.024, -.01)], 'gold', SW, n=10, M4=M)
    ZM = -D; XM = (Vector((1, 0, 0)) - ZM * ZM.x).normalized(); YM = ZM.cross(XM); M2 = Matrix.Translation(g0) @ Matrix((XM, YM, ZM)).transposed().to_4x4()   # 칼날 넓은 면이 옆에서도 보이게
    plate([(-.15, .03), (-.10, -.02), (0, .015), (.10, -.02), (.15, .03), (.12, -.07), (.04, -.09), (-.04, -.09), (-.12, -.07)], -.035, .07, 'gold', SW, M4=M2, bevel=.012); gem(diamond(0, -.035, .035, .05), -.04, .03, 'gem', SW, M4=M2)
    bl = [(-.062, -.08), (.062, -.08), (.075, -LN * .55), (.07, -LN * .8), (0, -LN), (-.07, -LN * .8), (-.075, -LN * .55)]
    cracked(bl, [((-.1, -.25), (.1, -.33)), ((-.1, -.52), (.1, -.40)), ((-.1, -.62), (.1, -.70))], -.02, .04, SW, M4=M2, under='glass2')
    Lw = P3(P, 866, 322, .02); limb([P3(P, 846, 226, 0), P3(P, 868, 276, .04), Lw], [.09, .08, .072], 'dark', None); cuff(P3(P, 866, 290, .035), P3(P, 867, 316, .02), .095, .10, 'gold', 'mixamorig:LeftForeArm', 6)
    hand(Lw + Vector((.005, 0, -.02)), (.1, -.1, -1), .075, 'glove', 'Left', palm=(.9, .3, 0), thumb=-1, bend=.4)
    legs(P, Z, .245, Z(405), .24, cuff_=lambda x, side: cuff((x, .02, .26), (x, .02, .34), .125, .13, 'gold', f'mixamorig:{side}Foot', 4), boot_top=.28)
    for q in ((860, 306, .30), (912, 318, .34), (974, 316, .36), (1000, 372, .36), (986, 416, .34), (966, 460, .30), (674, 432, .2)): p = P(*q[:2]); gem(diamond(p[0] * .92, p[1], .03, .045), q[2], .025, 'glass', HIP, back=1)
    key((.03, .24, Z(262)), (.58, .55, .5), .09, .27, roll=.5)


def star2(cx, cy, R, r): return [(x, y) for x, y in star(cx, cy, R, r)]


def knight():
    P, s = view(1362, 530, 518); Z = lambda y: P(0, y)[1]
    # 투구
    lathe([(.24, Z(160)), (.27, Z(150)), (.275, Z(108)), (.285, Z(100)), (.285, Z(90)), (.26, Z(84)), (.262, Z(66)), (.22, Z(48)), (.12, Z(36)), (.001, Z(33))], 'cloth2', H, (0, -.01, 0), 1, .98, 30, mats=['dark', 'dark', 'gold', 'gold', 'gold', 'cloth', 'cloth', 'cloth', 'cloth'])
    vis = lambda x, z: -.01 - .29 * math.sqrt(max(.02, 1 - (x / .30) ** 2))
    plate([P(*p) for p in [(1310, 116), (1414, 116), (1410, 146), (1388, 152), (1336, 152), (1314, 146)]], 0, .02, 'black', H, curve=lambda x, z: vis(x, z) + .0, bevel=0)
    for sx in (-1, 1):
        plate([P(1362 + sx * a, b) for a, b in [(4, 124), (22, 150), (24, 172), (4, 172)]], 0, .03, 'gold', H, curve=lambda x, z: vis(x, z) - .03, bevel=.006)
        eye(*P(1362 + sx * 28, 134), .062, .03, 0, sx, curve=lambda x, z: vis(x, z) - .012)
        plate([P(1362 + sx * a, b) for a, b in [(26, 156), (58, 148), (60, 172), (26, 178)]], 0, .03, 'metal', H, curve=lambda x, z: vis(x, z) - .012, bevel=.006)
    plate([P(*p) for p in [(1356, 98), (1368, 98), (1372, 128), (1362, 140), (1352, 128)]], 0, .03, 'gold', H, curve=lambda x, z: vis(x, z) - .04, bevel=.006)
    for sx in (-1, 1): cracked([P(1362 + sx * a, b) for a, b in [(14, 82), (62, 88), (66, 54), (40, 38), (16, 44)]], [(P(1362 + sx * 10, 58), P(1362 + sx * 68, 72))], 0, .025, H, curve=lambda x, z: -.03 - (.27 - 1.1 * max(0, z - Z(66)) ** 1.25) * math.sqrt(max(.02, 1 - (x / .30) ** 2)), under=None)
    gem([P(*p) for p in star2(1362, 44, 36, 17)], -.27, .05, 'gold', H); gem([P(*p) for p in diamond(1362, 44, 12, 21)], -.30, .045, 'gem', H)
    # 몸통 갑옷
    lathe([(.18, Z(330)), (.27, Z(322)), (.285, Z(296)), (.36, Z(250)), (.375, Z(214)), (.33, Z(186)), (.2, Z(168))], 'dark', None, sy=.78, power=2.4, n=30)
    lathe([(.24, Z(196)), (.31, Z(188)), (.31, Z(176)), (.27, Z(162)), (.2, Z(158))], 'red', S2, sy=.92, n=26)
    bf = lambda x, z: -.34 * math.sqrt(max(.05, 1 - (x / .46) ** 2)) + .06 * max(0, (Z(220) - z) / .3)
    plate([P(*p) for p in [(1290, 172), (1434, 172), (1420, 206), (1386, 232), (1362, 240), (1338, 232), (1304, 206)]], 0, .03, 'red', S2, curve=lambda x, z: bf(x, z) - .0, bevel=.008)
    gem([P(*p) for p in star2(1362, 230, 38, 17)], -.35, .055, 'gold', S2); gem([P(*p) for p in star2(1362, 230, 18, 8)], -.385, .04, 'glass', S2)
    lathe([(.285, Z(318)), (.305, Z(314)), (.305, Z(290)), (.285, Z(286))], 'leather', 'mixamorig:Spine', sy=.82, power=2.4); buckle(0, Z(303), .10, .082, -.285, 'mixamorig:Spine', t=.04)
    # 허리 갑옷치마 4장 + 붉은 천
    for a in (.62, 1.5, 2.45, -.62, -1.5, -2.45):
        M = Matrix.Rotation(a, 4, 'Z')
        def tas(u, v): x = (u - .5) * (.26 + .14 * v); return M @ Vector((x, -.245 - .16 * v + .25 * x * x * 2, Z(312) - (.33 - .10 * abs(u - .5) * 2) * v))
        sheet(tas, [0, .1, .3, .5, .7, .9, 1], [0, .3, .6, .82, 1], .035, lambda u, v: 'gold' if v > .8 or u < .1 or u > .9 else 'cloth', HIP, inner='dark', out=-1)
        q = M @ Vector((0, -.375, 0)); gem([(x, z) for x, z in diamond(0, Z(358), .06, .055)], -.36, .03, 'glass', HIP, M4=M)
    sheet(lambda u, v: ((u - .5) * (.17 + .05 * v), -.27 - .10 * v, Z(318) - (.45 if abs(u - .5) < .1 else .37) * v), [0, .25, .5, .75, 1], [0, .5, 1], .02, lambda u, v: 'red', HIP, inner='red2', out=None)
    sheet(lambda u, v: ((u - .5) * (.3 + .1 * v), .23 + .09 * v, Z(318) - .37 * v), [0, .25, .5, .75, 1], [0, .5, 1], .02, lambda u, v: 'red', HIP, inner='red2')
    # 어깨 갑옷
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        B = f'mixamorig:{side}Arm'; M = Matrix.Translation((sx * .47, 0, Z(212))) @ Matrix.Rotation(sx * .62, 4, 'Y')
        lathe([(.265, -.135), (.285, -.13), (.285, -.06), (.27, -.05), (.26, .03), (.21, .12), (.12, .175), (.001, .19)], 'cloth', B, sy=.98, n=26, mats=['gold', 'gold', 'gold', 'cloth', 'cloth', 'cloth', 'cloth'], M4=M)
        def rim(u, v): a = -1.25 + 2.5 * u; r = .30; return Vector((sx * (.235 + .03 * v), r * math.sin(a) * .88, Z(212) + .0 + r * math.cos(a) * .95 - .03 + (.05 * v)))
        tube([rim(u, 0) for u in lin(0, 1, 7)], [.034] * 7, 'gold', B, n=8, sub=3)
        for yy, r_ in ((-.262, 0), (.262, math.pi)): gem([(x, z) for x, z in diamond(0, 0, .055, .085)], -.262, .03, 'glass', B, M4=M @ Matrix.Rotation(r_, 4, 'Z') @ Matrix.Translation((0, 0, .035)))
    # 팔 (굵게)
    for sx, side, pts in ((-1, 'Right', [(1246, 226), (1186, 290), (1176, 366)]), (1, 'Left', [(1478, 226), (1520, 290), (1524, 356)])):
        p = [P3(P, *pts[0], 0), P3(P, *pts[1], .02), P3(P, *pts[2], -.08)]; limb(p, [.13, .15, .13], 'dark', None, n=18)
        A = f'mixamorig:{side}ForeArm'; q = lambda t: p[1].lerp(p[2], t) if t >= 0 else p[1].lerp(p[0], -t)
        cuff(q(-.18), q(.12), .172, .182, 'gold', A, 6); cuff(q(.18), q(.68), .172, .172, 'cloth2', A); cuff(q(.72), q(1.0), .172, .182, 'gold', A)
        if sx < 0: hand(p[2] + Vector((0, -.01, -.03)), (sx * .05, -.15, -1), .125, 'glove', side, fist=True, palm=(sx * .9, .3, 0), thumb=-sx)
    # 다리
    legs(P, Z, .30, Z(390), .30, w=.21, l=.34, foot=.18, r=.15, boot_top=.26)
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        x = sx * .30; B = f'mixamorig:{side}Leg'; cuff((x, .02, .24), (x, .02, .31), .19, .195, 'gold', f'mixamorig:{side}Foot'); lathe([(.17, .31), (.18, .32), (.185, .44), (.16, .47)], 'cloth2', B, (x, .02, 0), n=18)
        plate([(x - .13, .47), (x, .54), (x + .13, .47), (x + .1, .37), (x, .33), (x - .1, .37)], -.19, .05, 'cloth', B, bevel=.014)
        pass
    key((.02, .25, Z(230)), (.42, .55, .72), .10, .40, roll=.5)


def knight_mirror():
    """거울 방패 (손잡이 막대 가운데가 원점, 앞 = -Y). 게임에서 KnightShield가 늘 세워 둠"""
    # 거울 방패
    LA = None; M = Matrix.Translation((0, -.17, 0))
    fr = [(-.23, .40), (-.18, .46), (.18, .46), (.23, .40), (.23, -.40), (.18, -.46), (-.18, -.46), (-.23, -.40)]
    plate(fr, .0, .09, 'gold2', LA, M4=M, bevel=.02)
    gl = [(-.15, .34), (-.11, .37), (.11, .37), (.15, .34), (.15, -.34), (.11, -.37), (-.11, -.37), (-.15, -.34)]
    n = 8; V = [Vector((x, -.05, z)) for x, z in fr] + [Vector((x, -.05, z)) for x, z in gl] + [Vector((x, .02, z)) for x, z in fr] + [Vector((x, .02, z)) for x, z in gl]
    F = [f for i in range(n) for j in [(i + 1) % n] for f in ((i, j, n + j, n + i), (2 * n + j, 2 * n + i, 3 * n + i, 3 * n + j), (j, i, 2 * n + i, 2 * n + j), (n + i, n + j, 3 * n + j, 3 * n + i))]
    add([M @ v for v in V], F, 'gold', LA, bevel=.012)
    cracked(gl, [((-.2, .1), (.2, .32)), ((-.2, -.05), (.2, -.22)), ((-.08, .4), (.12, -.4))], -.025, .02, LA, M4=M)
    for x in (-.18, .18):
        for z in (-.38, .38): ball(M @ Vector((x, -.055, z)), .03, 'gold2', LA, n=8, s=(1, .6, 1))
    for z in (.47, -.47): gem(star(0, z, .11, .05), -.03, .04, 'gold', LA, M4=M, back=1.2); gem(diamond(0, z, .042, .07), -.06, .035, 'gem', LA, M4=M)
    plate([(x * .86, z * .9) for x, z in fr], .085, .03, 'cloth', LA, M4=M, bevel=.01)
    tube([(-.21, 0, 0), (.21, 0, 0)], [.03, .03], 'gold', LA, n=10)
    for x in (-.2, .2): tube([(x, .0, 0), (x, -.09, 0)], [.045, .055], 'gold', LA, n=10)


def knight_fist():
    """막대를 쥔 왼손. 막대 = X축, 손목 = +Y (뒤)"""
    grip((0, 0, 0), (-1, 0, 0), (0, -1, 0), .125, 'Left', bone=None)


def mage():
    P, s = view(1887, 534, 526); Z = lambda y: P(0, y)[1]
    # 모자: 챙 + 휘어진 고깔
    def brim(u, v): r = .16 + .29 * v; return (r * math.sin(u) * 1.12, .02 - r * math.cos(u), Z(176) + .07 * (1 - v) - .03 * v * v + .02 * math.cos(2 * u) * v)
    sheet(brim, [2 * math.pi * i / 36 for i in range(36)], [0, .3, .6, .88, 1], .03, lambda u, v: 'gold' if v > .87 else 'cloth', H, closed=True, inner='cloth2', out=None)
    tube([P3(P, 1887, 178, .02), P3(P, 1887, 140, .02), P3(P, 1893, 100, .03), P3(P, 1902, 60, .05), P3(P, 1912, 28, .08), P3(P, 1936, 22, .11), P3(P, 1962, 44, .12), P3(P, 1980, 74, .12), ], [.29, .245, .19, .14, .10, .08, .055, .012], 'cloth', H, n=22, sub=4, caps=False)
    for y0, r in ((60, .16),): lathe([(r - .02, 0), (r + .005, .01), (r - .0, .025)], 'cloth2', H, P3(P, 1902, 62, .05), n=20)
    lathe([(.285, Z(170)), (.30, Z(166)), (.27, Z(134)), (.25, Z(130))], 'red', H, (0, .02, 0), n=26)
    gem([P(*p) for p in star2(1884, 124, 37, 15)], -.27, .05, 'gold', H); gem([P(*p) for p in diamond(1884, 124, 12, 21)], -.305, .04, 'gem', H)
    # 챙 둘레에 떠 있는 유리판
    for i in range(11):
        a = 2 * math.pi * (i + .5) / 11; M = Matrix.Translation((math.sin(a) * .60, .02 - math.cos(a) * .56, Z(184) + .035 * math.cos(3 * a) + .03)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Rotation(-1.0, 4, 'X')
        plate([(-.075, -.05), (.07, -.055), (.085, .05), (-.06, .06)], -.01, .022, 'glass', H, M4=M, bevel=.006)
    # 얼굴 · 두건
    lathe([(.17, Z(262)), (.25, Z(250)), (.275, Z(220)), (.265, Z(190)), (.2, Z(170))], 'cloth', H, (0, .02, 0), 1, .95, 26)
    fy = lambda x, z: .02 - .262 * math.sqrt(max(.03, 1 - (x / .30) ** 2)) - .02
    plate([P(*p) for p in [(1826, 192), (1948, 192), (1942, 222), (1914, 236), (1887, 240), (1860, 236), (1832, 222)]], 0, .03, 'black', H, curve=lambda x, z: fy(x, z), bevel=.004)
    for sx in (-1, 1): eye(*P(1887 + sx * 27, 222), .068, .038, 0, sx, curve=lambda x, z: fy(x, z) - .014)
    lathe([(.22, Z(286)), (.29, Z(272)), (.285, Z(256)), (.22, Z(244))], 'cloth2', S2, (0, .01, 0), 1, .9, 26)
    # 로브
    lathe([(.17, Z(262)), (.26, Z(290)), (.27, Z(330)), (.26, Z(420)), (.2, Z(460))], 'dark', None, sy=.85)
    tab = [(Z(266), .22, .19, 0), (Z(290), .29, .235, 0), (Z(340), .315, .26, 0), (Z(400), .40, .33, .01), (Z(450), .52, .42, .03), (Z(500), .62, .50, .05)]
    hem = lambda a: Z(478) - .035 + .075 * abs(math.sin(a * 5.5 + .3)) ** .7
    coat(tab, hem, 14, .19, 2 * math.pi - .19, trim=.0, trimw=.09, edge='gold', n=66, inner='cloth_in')
    sheet(lambda u, v: ((u - .5) * (.09 + .10 * v), -.245 - .14 * v, Z(330) - (.50 if abs(u - .5) < .1 else .41) * v), [0, .25, .5, .75, 1], [0, .35, .7, 1], .02, lambda u, v: 'red', None, inner='red2')
    for i in range(12):
        a = .55 + i * (2 * math.pi - 1.1) / 11; z = Z(446 if i % 2 else 460); rx, ry, yc = interp([(-t[0], *t[1:]) for t in tab], -z); M = Matrix.Translation((rx * math.sin(a), yc - ry * math.cos(a), z)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Rotation(-.35, 4, 'X')
        gem(star(0, 0, .055 if i % 2 else .04, .018), -.012, .02, 'glass', None, M4=M, back=.8)
    # 가슴 보석
    b = P3(P, 1890, 316, -.29); R = Matrix.Translation(b) @ Matrix.Rotation(math.pi / 2, 4, 'X'); lathe([(.12, -.03), (.145, 0), (.13, .03), (.10, .035)], 'gold', S2, n=26, M4=R); ball(b + Vector((0, -.03, 0)), .098, 'glass', S2, n=20, s=(1, .5, 1))
    for i in range(8): a = i * math.pi / 4; gem([(b.x + .13 * math.sin(a - .16), b.z + .13 * math.cos(a - .16)), (b.x + .195 * math.sin(a), b.z + .195 * math.cos(a)), (b.x + .13 * math.sin(a + .16), b.z + .13 * math.cos(a + .16))], b.y, .025, 'gold', S2, back=1)
    # 소매 · 손
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        p = [P3(P, 1887 + sx * 62, 286, 0), P3(P, 1887 + sx * 108, 324, .02), P3(P, 1887 + sx * 148, 372, -.05)]; limb(p, [.10, .12, .13], 'cloth', None, n=18)
        cuff(p[1].lerp(p[2], .55), p[1].lerp(p[2], 1.12), .145, .165, 'gold', f'mixamorig:{side}ForeArm', 7)
        hand(p[2] + Vector((sx * .02, -.01, -.02)), (sx * .55, -.15, -.8), .085, 'glove', side, palm=(sx * .6, .75, .2), thumb=-sx, bend=.3)
    legs(P, Z, .20, Z(480), .20, w=.13, l=.24, foot=.13, r=.10, boot_top=.17)
    key((.02, .24, Z(310)), (.55, .55, .42), .085, .30, roll=.5)


def trickster():
    P, s = view(197, 1080, 512); Z = lambda y: P(0, y)[1]
    # 실크해트
    lathe([(.20, Z(694)), (.23, Z(690)), (.235, Z(640)), (.27, Z(600)), (.33, Z(568)), (.325, Z(562)), (.001, Z(566))], 'cloth', H, (0, .02, 0), 1, 1, 30, mats=['glass', 'glass', 'cloth', 'cloth', 'cloth2', 'cloth'])
    for y in (680, 638): lathe([(.232, Z(y) - .018), (.252, Z(y) - .014), (.252, Z(y) + .014), (.232, Z(y) + .018)], 'gold', H, (0, .02, 0), n=30)
    for i in range(9): a = 2 * math.pi * i / 9; tube([(.243 * math.sin(a), .02 - .243 * math.cos(a), Z(676)), (.243 * math.sin(a + .22), .02 - .243 * math.cos(a + .22), Z(642))], [.007, .007], 'glass2', H, n=5)
    def brim(u, v): r = .22 + .33 * v; q = abs(math.sin(u)); return (r * math.sin(u) * 1.02, .02 - r * math.cos(u) * .88, Z(692) + .13 * v * v * q ** 2 - .04 * v * (1 - q))
    sheet(brim, [2 * math.pi * i / 40 for i in range(40)], [0, .3, .6, .86, .94, 1], .035, lambda u, v: 'gold' if v > .85 else 'cloth', H, closed=True, inner='cloth2')
    gem([P(*p) for p in star2(197, 622, 32, 15)], -.27, .05, 'gold', H); gem([P(*p) for p in diamond(197, 622, 11, 19)], -.305, .04, 'gem', H)
    gem([(x, z) for x, z in star(*P(272, 664), .085, .02)], -.33, .02, 'pink', H, back=1); gem([(x, z) for x, z in star(*P(142, 610), .05, .012)], -.28, .02, 'pink', H, back=1)
    # 얼굴
    ball((0, 0, Z(712)), 1, 'black', H, n=24, s=(.225, .22, .20))
    fy = lambda x, z: -.215 * math.sqrt(max(.03, 1 - (x / .25) ** 2 - ((z - Z(712)) / .30) ** 2)) - .015
    for sx in (-1, 1): eye(*P(197 + sx * 28, 712), .066, .034, 0, sx, curve=fy)
    plate([P(*p) for p in [(180, 734), (190, 740), (204, 740), (214, 734), (206, 746), (197, 749), (188, 746)]], 0, .015, 'eye', H, curve=fy, bevel=.002)
    # 높은 깃
    def collar(u, v): a = .55 + (2 * math.pi - 1.1) * u; k = 1 - abs(u - .5) * .5; r = .20 + .14 * v; return (r * math.sin(a) * 1.08, .02 - r * math.cos(a), Z(768) + (.23 + .05 * math.sin(u * math.pi * 1)) * v)
    sheet(collar, lin(0, 1, 26), [0, .4, .8, 1], .025, lambda u, v: 'gold' if v > .8 or u < .05 or u > .95 else 'cloth', S2, inner='metal')
    lathe([(.13, Z(775)), (.14, Z(745)), (.17, Z(728))], 'dark', H, (0, .02, 0), n=18)   # 목 (모자와 깃 사이가 비어 보이지 않게)
    # 몸 · 연미복
    lathe([(.14, Z(752)), (.2, Z(770)), (.215, Z(800)), (.185, Z(850)), (.19, Z(890)), (.15, Z(915))], 'metal', None, sy=.82)
    tab = [(Z(762), .19, .165, 0), (Z(785), .235, .195, 0), (Z(820), .225, .185, 0), (Z(862), .205, .175, 0), (Z(900), .27, .22, .02), (Z(950), .37, .30, .05), (Z(1010), .47, .38, .08)]
    hem = lambda a: Z(958) - .16 * (1 - abs(math.sin(a * 2 + .0)) ** .8) * (1 if .5 < a < 5.8 else .3)
    coat(tab, hem, 14, .30, 2 * math.pi - .30, trim=.07, trimw=.09, inner='red', n=60)
    for i in range(6): a = 1.0 + i * (2 * math.pi - 2) / 5; z = Z(915); rx, ry, yc = interp([(-t[0], *t[1:]) for t in tab], -z); gem(diamond(0, 0, .05, .085), -.012, .02, 'glass', None, M4=Matrix.Translation((rx * math.sin(a), yc - ry * math.cos(a), z)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Rotation(-.35, 4, 'X'), back=.8)
    for sx in (-1, 1):
        for y in (832, 860): ball(P3(P, 197 + sx * 14, y, -.185), .03, 'gold', 'mixamorig:Spine1', n=10, s=(1, .6, 1))
    # 나비넥타이
    for sx in (-1, 1): plate([P(197 + sx * a, b) for a, b in [(4, 768), (40, 758), (42, 796), (4, 780)]], -.25, .05, 'red', S2, bevel=.012); plate([P(197 + sx * a, b) for a, b in [(2, 780), (18, 818), (6, 826), (0, 800)]], -.225, .03, 'red2', S2, bevel=.006)
    gem([P(*p) for p in star2(197, 773, 24, 11)], -.27, .04, 'gold', S2); gem([P(*p) for p in star2(197, 773, 12, 5)], -.295, .03, 'glass', S2)
    # 어깨 망토 (왼쪽으로 길게)
    def cape(u, v):
        a = 1.0 + 4.3 * u; r = .24 + (.14 + .17 * max(0, math.sin((1 - u) * math.pi * .9))) * v
        return (r * math.sin(a) * 1.08, .01 - r * math.cos(a) * .92, Z(764) - (.20 + .10 * math.sin(u * math.pi) + .05 * math.cos(u * 11)) * v)
    sheet(cape, lin(0, 1, 40), [0, .3, .6, .86, 1], .024, lambda u, v: 'gold' if v > .85 or u < .025 or u > .975 else 'cloth', S2, inner='red')
    for i, d in enumerate((-.1, 0, .1)): gem([P(*p) for p in [(150, 766), (118, 772 + i * 6), (92, 796 + i * 8), (126, 800 + i * 5)]], d, .04, 'glass', 'mixamorig:RightShoulder', back=.9)
    # 팔
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        p = [P3(P, 197 + sx * 44, 790, 0), P3(P, 197 + sx * 82, 838, .03), P3(P, 197 + sx * 118, 878, -.05)]; limb(p, [.08, .078, .072], 'cloth', None)
        cuff(p[1].lerp(p[2], .45), p[1].lerp(p[2], .98), .095, .125, 'gold', f'mixamorig:{side}ForeArm', 5)
        if sx < 0:
            r = .08; d = Vector((-.7, -.4, -.35)).normalized(); G = p[2] + d * 1.95 * r; h = Vector((-.12, -.1, 1)).normalized(); grip(G, h, d, r, 'Right'); mark('Muzzle', G + Vector((0, -.03, .22)), 'mixamorig:RightHand')
            for i in range(3):
                M = Matrix.Translation(G + Vector((0, -.012 * i - .01, .02))) @ Matrix.Rotation((i - 1) * .42, 4, 'Y'); cd = [(-.062, .06), (.062, .06), (.062, .27), (-.062, .27)]
                plate(cd, 0, .012, 'gold', 'mixamorig:RightHand', M4=M, bevel=.004); cracked([(x * .78, .165 + (z - .165) * .84) for x, z in cd], [((-.1, .12), (.1, .2))], -.008, .012, 'mixamorig:RightHand', M4=M)
            continue
        hand(p[2] + Vector((sx * .02, -.01, -.02)), (sx * .85, -.25, -.55), .078, 'glove', side, palm=(sx * .1, .95, .2), thumb=sx * 1, spread=.55)
    # 다리 · 뾰족구두
    for sx, side in ((1, 'Left'), (-1, 'Right')):
        x = sx * .14; tube([(sx * .10, .02, Z(890)), (x, .02, Z(960)), (x, .03, .16)], [.09, .085, .065], 'dark', '~leg', n=16); B = f'mixamorig:{side}Foot'; f = Vector((sx * .42, -1, 0)).normalized(); q = Vector((x, .05, .055))
        tube([q - f * .07, q + f * .08, q + f * .22 + Vector((0, 0, -.012)), q + f * .36 + Vector((0, 0, .0))], [.07, .078, .05, .012], 'boot', B, n=14, up=(0, 0, 1), flat=.8); lathe([(.07, 0), (.072, .05), (.05, .07)], 'sole', B, q - f * .05 - Vector((0, 0, .055)), n=12)
        lathe([(.072, .10), (.10, .20), (.09, .20)], 'boot', B, (x, .03, 0), n=14); M = Matrix.Translation(q + f * .12 + Vector((0, 0, .055))) @ Matrix.Rotation(-math.atan2(f.x, -f.y) * -1, 4, 'Z') @ Matrix.Rotation(-.9, 4, 'X'); gem(diamond(0, 0, .055, .07), -.01, .03, 'gold', B, M4=M, back=1); gem(diamond(0, 0, .028, .04), -.035, .02, 'gem', B, M4=M)
    for x, y, d, r in ((372, 944, .1, .06), (330, 956, .05, .05), (100, 1012, .1, .045), (294, 1012, .1, .045)): p = P(x, y); gem(diamond(p[0], p[1], r * .6, r), d, .03, 'glass', HIP, back=1)
    key((.02, .20, Z(822)), (.6, .55, .45), .085, .28, roll=.5)


ALL = dict(knight_mirror=('Ch3_Knight_Mirror', knight_mirror, PAL), knight_fist=('Ch3_Knight_Fist', knight_fist, PAL), shooter=('Ch3_Shooter', shooter, PAL), blade=('Ch3_Blade', blade, PAL), knight=('Ch3_Knight', knight, PAL), mage=('Ch3_Mage', mage, PAL), trickster=('Ch3_Trickster', trickster, PAL))
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f(); out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
        finish(n, f'{out}/{n}_basecolor.png', pal); bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend'); bpy.ops.export_scene.fbx(filepath=f'{out}/{n}.fbx', use_selection=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF')
