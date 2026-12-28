# 2장 졸개 3종 + 강화형 3종 (2026-12-28). 시안 = Art/concepts/remodel/remodel_ch2_{base,plus}_v1.png (코덱스, 사용자 확인)
#   blender -b --factory-startup -P blender_char_ch2.py -- <conductor|porter|signal|..._plus|all> <출력 폴더>
# 좌표 = 기본형 뼈대의 기준 자세 그대로 (원래 메시 키 = 2, 앞 = -Y, 캐릭터 왼쪽 = +X). 강화형도 기본형 뼈대를 씀 (옛 강화형 리깅은 목 · 팔이 어긋나 있음)
# 손에 든 것의 방향 = 대기 자세에서 위 · 앞 · 왼쪽이 되는 기준 자세 방향(U, F, W) 으로 잡음 (팔뚝이 기준 자세와 다르게 돌아가므로)
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_ch1 import *
PAL = dict(cloth='5A4386', cloth2='8D78BE', cloth_in='33264F', dark='3A3262', black='17122A', gold='E6B23E', gold2='BC8A30', red='B42C4A', red2='82203E', glass='FFB226', glass2='E47A1C', gem='C22A50', eye='FFE23C', leather='7E4A56',
           skin='DDB9B4', metal='8D78BE', metal2='6E5C9C', glove='9C86C6', boot='40366A', sole='221E38', white='F6E9D2', cream='F2DDB4', glow='FFD84A', lampR='F03434', lampY='FFD21E', brown='B07A5A', brown2='8A5A44', pink='D8A8AC')
PLUS = dict(PAL, cloth='4C3476', cloth2='7A62A8', cloth_in='2A1C44', dark='30275A', boot='362A5C', leather='6A3A46', skin='D8B2AC', glove='D8A8AC')
PORT = dict(PLUS, glove='7E68AE')
SP, HAND = 'mixamorig:Spine', lambda s: B(s, 'Hand')


def cap(z, R0, R1, h, c=(0, 0, 0), sy=.92, tilt=.10, band=.055, star_=.0, mat='cloth', visor=.12, lean=0.0, grill=0, droop=.075):
    """제모: 띠 + 위로 벌어진 모자통 + 챙. R0 = 띠 반지름, R1 = 위 반지름"""
    T = Matrix.Translation(Vector(c) + V3(0, 0, z)) @ Matrix.Rotation(tilt, 4, 'X') @ Matrix.Rotation(lean, 4, 'Y')
    lathe([(R0 * .97, -.02), (R0 * 1.03, -.015), (R0 * 1.05, band), (R0 * 1.0, band + .006), (R0 * 1.04, band + .012), (R1 * .99, h * .82), (R1, h * .88), (R1 * .93, h * .97), (R1 * .55, h * 1.10), (.001, h * 1.14)], mat, H, sy=sy, n=30, M4=T, mats=['gold', 'gold', 'gold', 'dark', mat, mat, mat, mat, mat], angle=30)
    def v(u, w): a = 1.25 * (2 * u - 1); r = R0 * (.98 + (visor / R0) * w * math.cos(a) ** .5); return T @ V3(r * math.sin(a), -r * math.cos(a) * sy, -.008 - droop * w ** 1.3 * math.cos(a) ** .8)
    sheet(v, lin(0, 1, 21), [0, .3, .6, .85, 1], .022, lambda u, w: 'dark', H, inner='black')
    for sx in (-1, 1): ball(T @ V3(sx * R0 * .84, -R0 * sy * .66, band * .4), .022, 'gold2', H, n=8)
    if star_: gem(star(0, band * .55 + star_ * .3, star_, star_ * .5, 5), -R0 * 1.05 * sy - .012, .035, 'gold', H, M4=T, back=.6)
    if grill:
        W = .40 if grill < 4 else .78; q = lambda a, t, k=1.0: T @ V3((R0 * 1.09 + (R1 - R0) * t) * k * math.sin(a), -(R0 * 1.09 + (R1 - R0) * t) * k * math.cos(a) * sy, band * .5 + (h * 1.02 - band * .5) * t)
        sheet(lambda u, v: q((2 * u - 1) * W * (.86 + .22 * v), v), lin(0, 1, 15), lin(0, 1, 5), .03, lambda u, v: 'cloth2', H, inner='dark')
        for i in range(grill):
            a = ((i + .5) / grill * 2 - 1) * W * .84; b = W / grill * .60
            sheet(lambda u, v: q((a + (2 * u - 1) * b) * (.90 + .20 * v), .20 + .62 * v, 1.025), lin(0, 1, 5), lin(0, 1, 4), .014, lambda u, v: 'black', H, inner='black')
    return T
def patch(fc, prof, mat, off=.004, n=13):
    """얼굴 면을 따라 휜 조각. prof = (높이, 안쪽 x, 바깥 x)들 위→아래"""
    def f(u, v):
        z = prof[0][0] + (prof[-1][0] - prof[0][0]) * v; a, b = interp([(-q[0], q[1], q[2]) for q in prof], -z); x = a + (b - a) * u; return (x, fc(x, z) - off, z)
    sheet(f, lin(0, 1, n), lin(0, 1, 9), .012, lambda u, v: mat, H, inner='black', angle=50, out=-1 if 0 else None)
def moon(fc, sx, cx, zt, w, h, tilt, off=.012):
    """시안의 눈: 위가 곧게(바깥이 살짝 높게) 잘린 반달 + 검은 눈두덩"""
    for k, o, m in ((1.0, off, 'eye'), (1.30, off - .006, 'black')):
        def f(u, v):
            x = cx + (u - .5) * w * k; top = zt + tilt * (u - .5) * w * k + (k - 1) * h * .9; e = max(0, 1 - abs(2 * u - 1) ** 2.4) ** .55
            z = top - v * (h * k + (k - 1) * h * .35) * (.10 + .90 * e); return (sx * x, fc(sx * x, z) - o, z)
        sheet(f, [.0, .04, .12, .25, .4, .55, .7, .84, .94, 1.0], lin(0, 1, 5), .012, lambda u, v: m, H, inner='black', angle=60)
def face(fc, z, w, h, c=(0, 0)):
    """창백한 아래 얼굴: 광대 · 턱 + 볼 금"""
    patch(fc, [(z, -w * .96, w * .96), (z - h * .45, -w, w), (z - h * .8, -w * .72, w * .72), (z - h, -w * .45, w * .45)], 'skin')
    for sx in (-1, 1):
        bolt([V3(sx * w * a, fc(sx * w * a, z - h * b) - .010, z - h * b) for a, b in ((.95, .30), (.62, .42), (.66, .66), (.52, .82))], .007, H, 'brown2')
    bolt([V3(x, fc(x, z - h * .62) - .010, z - h * .62) for x in (-w * .30, 0, w * .30)], .006, H, 'brown2')
def bolt(pts, r, bone, mat='glow'): tube(pts, [r * .4] + [r] * (len(pts) - 2) + [r * .3], mat, bone, n=5, sub=1)
def crack(T, pts, R0, R1, h, r=.012, mat='white'):
    """모자통 겉면의 금: pts = (각도, 높이 0~1)"""
    bolt([T @ V3((R0 + (R1 - R0) * t) * 1.045 * math.sin(a), -(R0 + (R1 - R0) * t) * 1.045 * math.cos(a) * .92, .06 + (h * .82 - .06) * t) for a, t in pts], r, H, mat)
def on_coat(tab, a, z, k=1.02): rx, ry, yc = interp([(-t[0], *t[1:]) for t in tab], -z); return V3(rx * k * math.sin(a), yc - ry * k * math.cos(a), z)
def ragged(n, base, amp, back=.0): return lambda u: base + amp * abs(((u * n / math.pi) % 2) - 1) - back * max(0, -math.cos(u)) - .03 * math.cos(u * 5)
def fan(c, U, F, W, r, bone, s=1.0):
    """부채처럼 쥔 승차권 셋"""
    z = U.normalized(); y = -(F - z * F.dot(z)).normalized(); x = y.cross(z)
    for i in range(3):
        M = Matrix.Translation(Vector(c)) @ Matrix((x, y, z)).transposed().to_4x4() @ Matrix.Translation((0, .016 * (i - 1), 0)) @ Matrix.Rotation((i - 1) * .42, 4, 'Y') @ Matrix.Scale(s, 4)
        q = lambda w, a, b: [(-w, a), (w, a), (w, b), (-w, b)]
        plate(q(.066, .05, .33), -.006, .012, 'red', bone, M4=M, bevel=.003, seg=1); plate(q(.052, .064, .316), -.0085, .017, 'cream', bone, M4=M, bevel=0)
        lathe([(.026, -.011), (.026, .011)], 'red', bone, n=12, M4=M @ Matrix.Translation((0, 0, .245)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        for k in (.10, .13, .16): plate(q(.034, k, k + .010), -.010, .020, 'brown2', bone, M4=M, bevel=0)


def conductor(plus=False):
    J = dict(Left=((.09, .02, .92), (.11, .0, .57), (.16, .03, 0)), Right=((-.09, .02, .92), (-.11, .0, .57), (-.16, .03, 0)))
    A = dict(Left=((.18, .05, 1.29), (.33, .05, 1.05), (.43, .02, .87)), Right=((-.18, .05, 1.29), (-.32, .02, 1.10), (-.43, -.08, 1.18)))
    # 얼굴: 창백한 부리 가면
    ball((0, .02, 1.58), .165, 'black', H, n=18, s=(1, .95, 1.05)); tube([(0, .03, 1.30), (0, .03, 1.48)], [.075, .085], 'black', H, n=12)
    fc = lambda x, z: -.125 - .075 * max(0, 1 - (abs(x) / .20) ** 1.5) - .16 * max(0, 1.52 - z)
    patch(fc, [(1.64, -.165, .165), (1.575, -.182, .182), (1.525, -.180, .180), (1.49, -.128, .128), (1.45, -.080, .080), (1.41, -.038, .038), (1.385, -.004, .004)], 'skin', n=15)
    sheet(lambda u, v: ((2 * u - 1) * .20, fc((2 * u - 1) * .20, 1.62) - .008, 1.71 - (1.71 - 1.592 - .012 * abs(2 * u - 1)) * v), lin(0, 1, 13), [0, .5, 1], .02, lambda u, v: 'black', H, inner='black')
    for sx in (-1, 1):
        moon(fc, sx, .085, 1.600, .100, .062, .28); bolt([V3(sx * a, fc(sx * a, z) - .010, z) for a, z in ((.160, 1.535), (.112, 1.515), (.086, 1.47), (.070, 1.445))], .006, H, 'brown2')
        plate([(sx * .175, 1.70), (sx * .235, 1.60), (sx * .185, 1.50), (sx * .10, 1.40), (sx * .12, 1.50)], -.07, .10, 'black', H, bevel=.01)
    T = cap(1.725, .225, .345, .235, (0, .015, 0), tilt=-.04, star_=.105, lean=.07 if plus else 0, visor=.060, droop=.040)
    # 셔츠 깃 · 넥타이
    lathe([(.085, 1.36), (.115, 1.37), (.105, 1.43), (.08, 1.435)], 'white', S2, (0, .02, 0), n=18)
    for sx in (-1, 1): plate([(0, 1.36), (sx * .10, 1.42), (sx * .085, 1.31), (sx * .02, 1.27)], 0, .02, 'white', S2, curve=lambda x, z: -.125 + .3 * abs(x), bevel=.004)
    gem([(0, 1.37), (.03, 1.345), (.018, 1.32), (.04, 1.21), (0, 1.17), (-.04, 1.21), (-.018, 1.32), (-.03, 1.345)], -.155, .025, 'red', S2)
    lathe([(.13, .84), (.155, .95), (.18, 1.12), (.20, 1.27), (.12, 1.38)], 'dark', None, sy=.74, n=24)
    tab = [(1.375, .13, .105, .02), (1.32, .215, .15, .02), (1.2, .215, .165, .01), (1.0, .172, .14, .0), (.88, .20, .165, .0), (.65, .33, .28, .02), (.38, .47, .41, .05)]
    zz = ragged(11, .33, .17, .05); coat(tab, zz, 14, .20, 2 * math.pi - .20, trim=.012, trimw=.06, mat='cloth', edge='gold', inner='cloth_in', n=68, hem_mat='cloth' if not plus else 'glass')
    # 색 바랜 자락: 아래쪽 연보라 톱니 겹
    if not plus:
        def fade(u, v): a = .32 + (2 * math.pi - .64) * u; z1 = zz(a) + .012; z0 = .52 + .07 * abs(((u * 12) % 1) * 2 - 1); return on_coat(tab, a, z0 + (z1 - z0) * v, 1.025)
        sheet(fade, lin(0, 1, 97), [0, .5, 1], .008, lambda u, v: 'cloth2', None, inner='cloth_in')
        for a, z in ((.85, .64), (5.45, .63), (2.7, .66), (3.6, .66)): gem([(x * .045, y * .06) for x, y in ((0, 1), (.35, .2), (1, 0), (.35, -.25), (0, -1), (-.35, -.2), (-1, 0), (-.35, .25))], 0, .004, 'black', None, M4=look(on_coat(tab, a, z, 1.03), (math.sin(a), -math.cos(a), .35)))
    else:
        for i in range(11):
            a = .45 + i * .54; z = zz(a); bolt([on_coat(tab, a, z + .015, 1.03), on_coat(tab, a + .08, z + .09, 1.035), on_coat(tab, a - .03, z + .15, 1.035), on_coat(tab, a + .06, z + .24, 1.03)], .022, None); on = [on_coat(tab, a + q, zz(a + q) + .012, 1.03) for q in (-.24, -.1, 0, .1, .24)]; bolt(on, .016, None, 'glass')
        crack(T, ((-.62, .10), (-.72, .45), (-.55, .55), (-.62, .95)), .225, .345, .235); crack(T, ((-.72, .45), (-.86, .62)), .225, .345, .235); gear(T @ V3(.17, -.06, .30), .10, (.1, -1, .1), H, t=.04)
    for sx in (-1, 1): plate([(sx * .06, 1.385), (sx * .15, 1.40), (sx * .245, 1.30), (sx * .17, 1.255), (sx * .19, 1.20), (sx * .035, 1.04)], 0, .022, 'cloth2' if 0 else 'cloth', S2, curve=lambda x, z: -.175 + 1.1 * x * x, bevel=.004); tube([V3(sx * .155, -.155, 1.405), V3(sx * .25, -.115, 1.30), V3(sx * .175, -.155, 1.255), V3(sx * .195, -.145, 1.20), V3(sx * .035, -.185, 1.04)], [.014] * 5, 'gold', S2, n=6, sub=1)
    if not plus:
        for z in (1.03, .93):
            tube([(-.075, -.172, z), (.075, -.172, z)], [.014, .014], 'gold', S1, n=8); [ball((sx * .085, -.17, z), .034, 'gold', S1, n=12, s=(1, .6, 1)) for sx in (-1, 1)]
        cuff(Vector(A['Left'][0]) + V3(.045, 0, -.07), Vector(A['Left'][0]) + V3(.078, 0, -.125), .096, .094, 'gold', B('Left', 'Arm'))
    else:
        lathe([(.172, .93), (.192, .935), (.192, .985), (.172, .99)], 'leather', SP, sy=.84, n=24); gear((0, -.18, .96), .085, (0, -1, 0), SP, t=.04); [ball((sx * .045, -.185, z), .017, 'gold', S1, n=8) for sx in (-1, 1) for z in (1.06, 1.13)]
        for sx, side in SIDES: gear((sx * .27, .03, 1.40), .10, (sx * .3, -1, .15), S2, t=.04); lathe([(.02, .085), (.09, .06), (.12, .0), (.115, -.04)], 'gold', B(side, 'Arm'), A[side][0], n=14); spike((sx * .27, .02, 1.33), (sx, 0, .35), .03, .10, S2)
        for i, (x, z) in enumerate(((-.21, .84), (-.25, .77))): plate([(-.05, -.09), (.05, -.08), (.055, .06), (-.045, .07)], 0, .012, 'cream', HIP, M4=look((x, -.21 - .03 * i, z), (-.5, -1, .1)) @ Matrix.Rotation(.3 + i * .3, 4, 'Y'))
        spike((-.20, -.12, .97), (-1, -.4, .4), .035, .10, HIP)
    legs(J, .072, .26, .125, .27, boot_top=.21, foot=.14, plain=True, mat='cloth2' if not plus else 'dark')
    for sx, side in SIDES:
        f = Vector(J[side][2]); lathe([(.085, .185), (.105, .19), (.115, .26), (.085, .27)], 'glove' if not plus else 'cloth2', B(side, 'Foot'), (f.x, .01, 0), n=16)
    o = arms(A, [.075, .068, .060], ())
    for side in ('Left', 'Right'):
        w, d = o[side]; cuff(w - d * .085, w - d * .035, .088, .098, 'gold', HAND(side)); cuff(w - d * .035, w + d * .012, .098, .092, 'brown' if not plus else 'cloth', HAND(side))
    # 오른손 = 승차권 부채 (대기 자세에서 위 · 앞으로 펼쳐짐)
    w, d = o['Right']; U, F, W = V3(.62, .74, -.26), V3(.62, -.26, .74), V3(.48, -.62, -.62); r = .072; h = (U * .75 + F * .65).normalized(); c = w + d * 1.95 * r; grip(c, h, d, r, 'Right'); fan(c + h * .01, h, F * .5 - W, W, r, HAND('Right'), 1.15); mark('Muzzle', c + h * .30, HAND('Right'))
    w, d = o['Left']; U, F, W = V3(-.46, -.29, .84), V3(-.13, -.91, -.39), V3(.88, -.29, .38)
    if not plus: hand(w + d * .03, d, .074, 'glove', 'Left', palm=(.8, .3, .1), thumb=-1, spread=.3, bend=.4)
    else:   # 개찰 집게 홀
        c = w + d * 1.95 * r; h = (U * .62 + F * .78).normalized(); grip(c, h, d, r, 'Left'); G = HAND('Left'); T = Matrix.Translation(c) @ look((0, 0, 0), (W - h * W.dot(h)).normalized(), h)
        tube([T @ V3(0, 0, -.20), T @ V3(0, 0, .20)], [.024, .024], 'brown2', G, n=10); ball(T @ V3(0, 0, -.20), .034, 'gold', G, n=10); lathe([(.03, .15), (.06, .16), (.06, .215), (.03, .225)], 'gold', G, n=14, M4=T); lathe([(.04, .24), (.04, .29)], 'gold', G, n=12, M4=T)
        for s in (-1, 1): tube([T @ V3(0, 0, .27), T @ V3(s * .075, 0, .33), T @ V3(s * .095, 0, .42), T @ V3(s * .055, 0, .50), T @ V3(s * .015, 0, .53)], [.034, .036, .032, .024, .008], 'brown', G, n=8, flat=.7)
        ball(T @ V3(0, -.02, .29), .03, 'gold2', G, n=10)
    key((0 if plus else .03, .15, 1.20), (0, 1, .12) if plus else (.30, .75, .50), .08, .17, roll=0 if plus else .5)


def trunk(plus):
    """앞에 든 트렁크 = 'Trunk' 뼈에 통째로"""
    X, Z0, Z1, y0, y1 = .535, .42, 1.27, -.68, -.36; b = 'Trunk'; yf = y0
    def box(x0, x1, z0, z1, a, d, mat, bv=.02): return plate([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], a, d, mat, b, bevel=bv)
    box(-X, X, Z0, Z1, y0, y1 - y0, 'cloth', .035); box(-X - .004, X + .004, .985, 1.005, y0 - .005, y1 - y0 + .01, 'black', .004)
    if plus: box(-X - .006, X + .006, Z0 + .06, Z0 + .12, y0 - .006, y1 - y0 + .012, 'cloth2', .006)
    for sx in (-1, 1):
        x = sx * .235; box(x - .055, x + .055, Z0 - .012, Z1 + .012, y0 - .018, y1 - y0 + .036, 'leather', .01)
        for z in ((1.16, .86, .60) if sx < 0 else (1.10, .90, .54)): ball((x, y0 - .022, z), .020, 'gold', b, n=10, s=(1, .5, 1))
        buckle(x, 1.03 if sx < 0 else .70, .095, .085, y0 - .045, b, t=.035)
        for z, q in ((Z1, -1), (Z0, 1)):
            P = [(sx * (X + .018), z - q * .018), (sx * (X - .16), z - q * .018), (sx * (X - .17), z + q * .06), (sx * (X - .08), z + q * .155), (sx * (X + .018), z + q * .165)]
            plate(P, y0 - .022, y1 - y0 + .044, 'gold', b, bevel=.014); ball((sx * (X - .055), y0 - .026, z + q * .06), .024, 'gold2', b, n=10, s=(1, .5, 1))
            if plus: spike((sx * (X - .05), (y0 + y1) / 2, z - q * .015), (sx * .15, 0, -q), .05, .13, b); spike((sx * (X + .015), (y0 + y1) / 2 - .05, z + q * .07), (sx, 0, -q * .35), .045, .12, b)
    # 손잡이
    tube([(-.20, -.52, Z1 - .01), (-.20, -.52, Z1 + .09), (-.13, -.52, Z1 + .16), (.13, -.52, Z1 + .16), (.20, -.52, Z1 + .09), (.20, -.52, Z1 - .01)], [.036] * 6, 'gold', b, n=12, sub=4)
    if not plus: plate([(-.10, -.05), (-.115, .02), (.09, .05), (.105, -.02)], 0, .008, 'cream', b, M4=look((0, y0 - .006, .70), (0, -1, 0)) @ Matrix.Rotation(-.45, 4, 'Y'), bevel=.002)
    else:
        clock((0, y0 - .03, .83), .155, (0, -1, 0), b, hm=(-.9, .85), t=.05); gem([(0, .60), (.055, .47), (0, .32), (-.055, .47)], y0 - .03, .05, 'gold', b)
        for x, z in ((-.40, .60), (.40, .60)): gear((x, y0 - .02, z), .085, (0, -1, 0), b, t=.03)
        for p in (((.04, 1.24), (-.01, 1.16), (.07, 1.12), (-.03, 1.02)), ((.45, 1.05), (.38, 1.0), (.41, .95), (.33, .88)), ((-.40, .90), (-.34, .83), (-.40, .78), (-.33, .72))): bolt([V3(x, y0 - .008, z) for x, z in p], .022, b)


def porter(plus=False):
    J = dict(Left=((.18, .01, .74), (.34, .0, .39), (.41, .03, 0)), Right=((-.18, .01, .74), (-.34, .0, .39), (-.41, .03, 0)))
    A = dict(Left=((.47, .08, 1.33), (.70, .02, 1.06), (.70, -.28, .85)), Right=((-.47, .08, 1.33), (-.70, .02, 1.06), (-.70, -.28, .85)))
    # 몸통: 등 뒤도 트렁크처럼 각진 통
    lathe([(.30, .56), (.42, .60), (.52, .74), (.55, .96), (.55, 1.16), (.50, 1.32), (.36, 1.45), (.18, 1.50)], 'cloth', None, (0, .06, 0), sy=.74, n=32, power=2.8); lathe([(.555, .985), (.565, .99), (.565, 1.02), (.555, 1.025)], 'black', S1, (0, .06, 0), sy=.74, n=32, power=2.8)
    yb = .47
    for sx in (-1, 1):
        sheet(lambda u, v: (sx * (.33 + .09 * u), .075 + .42 * (1 - (abs(sx * (.33 + .09 * u)) / .60) ** 2.8) ** .357 * (1 if .72 < 1.34 - .74 * v < 1.2 else .95), 1.34 - .74 * v), [0, 1], lin(0, 1, 9), .03, lambda u, v: 'cloth2' if not plus else 'leather', S1, inner='dark')
        for z, q in ((1.27, -1), (.64, 1)): plate([(sx * .50, z), (sx * .30, z), (sx * .33, z + q * .09), (sx * .43, z + q * .17), (sx * .50, z + q * .17)], .30, .14, 'gold', S1, bevel=.012)
    # 얼굴 · 모자
    ball((0, -.20, 1.53), .215, 'black', H, n=18, s=(1, .95, .95)); fc = lambda x, z: -.20 - math.sqrt(max(.001, .215 ** 2 - x * x - (z - 1.53) ** 2)) - .006
    face(fc, 1.555, .195, .15)
    for sx in (-1, 1): moon(fc, sx, .086, 1.572, .100, .062, .30)
    T = cap(1.675, .250, .335, .25, (0, -.135, 0), tilt=-.08, star_=.08 if plus else 0, visor=.075, droop=.05, lean=.06 if plus else 0)
    # 붉은 두건 목도리
    T2 = Matrix.Translation((0, .03, 1.40)) @ Matrix.Rotation(.24, 4, 'X') @ Matrix.Translation((0, 0, -1.40))
    lathe([(.25, 1.30), (.42, 1.33), (.44, 1.41), (.36, 1.50), (.28, 1.54), (.24, 1.52)], 'red', S2, (0, -.04, 0), sy=.95, n=28, M4=T2, mats=['red2', 'red', 'red', 'red', 'red2']); lathe([(.41, 1.37), (.455, 1.39), (.435, 1.44), (.37, 1.48)], 'red2', S2, (0, -.04, 0), sy=.95, n=28, M4=T2)
    if plus:
        def cape(u, v): a = 1.7 + (2 * math.pi - 3.4) * u; t = abs(((u * 7) % 1) * 2 - 1); return ((.40 + .16 * v) * math.sin(a) * 1.15, .0 - (.40 + .13 * v) * math.cos(a) * 1.02 + .02 * math.cos(u * 40), 1.50 - (.46 + .16 * t) * v ** 1.3)
        sheet(cape, lin(0, 1, 57), lin(0, 1, 7), .025, lambda u, v: 'red', S2, inner='red2'); tail((-.42, -.02, 1.46), (-.9, -.15, -.30), .46, .22, wav=.03); plate([(-.07, -.05), (.07, -.07), (.08, .06), (-.06, .07)], 0, .012, 'brown', S2, M4=look((-.60, -.10, 1.42), (-.4, -1, .5)))
        clock(T @ V3(-.12, -.02, .37), .135, (-.1, -1, .15), H, hm=(-.9, 1.9), t=.05); gear(T @ V3(-.12, .0, .37), .17, (-.1, -1, .15), H, teeth=12, t=.04); gear(T @ V3(.10, -.05, .34), .10, (.1, -1, .1), H, t=.04); crack(T, ((.45, .10), (.60, .42), (.42, .55), (.50, .95)), .25, .335, .25)
    # 어깨 갑옷 (겹판) · 굵은 팔
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; d = (e - a).normalized(); M = Matrix.Translation(a) @ (d + V3(sx * .35, 0, 0)).to_track_quat('Z', 'Y').to_matrix().to_4x4()
        for i, (z, R) in enumerate(((-.17, .245), (-.05, .262), (.07, .262))): lathe([(R * .55, z - .03), (R * .90, z), (R * 1.0, z + .07), (R * 1.0, z + .135), (R * .90, z + .14)], 'cloth2' if i == 1 or not plus else 'cloth', B(side, 'Arm'), n=20, M4=M, mats=['cloth2' if not plus else 'cloth'] * 3 + ['black'])
        if plus:
            for q, l in (((sx * .15, -.05, 1), .24), ((sx * .75, .05, .75), .17), ((sx * 1, -.05, .15), .13)): n = Vector(q).normalized(); spike(a + n * .20, n, .06, l, B(side, 'Arm'))
            if sx > 0: bolt([a + V3(.02, -.25, .10), a + V3(.07, -.27, .03), a + V3(.03, -.28, -.02), a + V3(.09, -.27, -.09)], .012, B(side, 'Arm'), 'white')
    o = arms(A, [.18, .185, .165], (), mat='dark')
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in A[side]]; d = (w - e)
        for t in (.02, .40, .78): p = e + d * t; q = d.normalized() * .055; cuff(p - q, p + q, .212 - .02 * t, .212 - .02 * t, 'cloth2', B(side, 'ForeArm'), t=.035)
        d1 = (e - a); p = a + d1 * .80; q = d1.normalized() * .05; cuff(p - q, p + q, .215, .215, 'cloth2', B(side, 'Arm'), t=.035)
        # 트렁크 옆을 앞에서 감아 쥔 주먹
        c = V3(sx * .575, -.56, .82); r = .125; G = HAND(side); tube([w - d * .1, c + V3(sx * .06, .15, .0), c + V3(sx * .06, .02, 0)], [.13, .135, .12], 'glove', G, n=14, flat=.95)
        for i in range(4): z = c.z + .145 - i * .097; tube([(c.x + sx * .10, c.y + .02, z), (c.x + sx * .085, c.y - .13, z), (c.x - sx * .02, c.y - .175, z), (c.x - sx * .11, c.y - .165, z)], [.052, .055, .055, .046], 'glove', G, n=9, sub=3)
        tube([(c.x + sx * .07, c.y + .04, c.z + .13), (c.x + sx * .02, c.y - .02, c.z + .215), (c.x - sx * .05, c.y - .10, c.z + .215)], [.052, .052, .042], 'glove', G, n=9, sub=3)
    legs(J, .165, .3, .235, .42, boot_top=.24, foot=.21, plain=True, mat='dark')
    for sx, side in SIDES:
        k, f = Vector(J[side][1]), Vector(J[side][2]); lathe([(.17, .22), (.225, .23), (.215, .33), (.16, .34)], 'cloth2', B(side, 'Leg'), (f.x - sx * .015, .01, 0), n=20)
        if plus: bolt([V3(f.x + .02, -.20, .19), V3(f.x - .03, -.24, .14), V3(f.x + .03, -.28, .10), V3(f.x - .01, -.295, .05)], .018, B(side, 'Foot'))
    lathe([(.30, .50), (.40, .54), (.45, .64), (.44, .70)], 'dark', HIP, (0, .04, 0), sy=.78, n=26, power=2.5)
    trunk(plus); key((.12, .33, 1.36) if not plus else (.10, .36, 1.34), (.40, .35, .80), .115, .36, roll=.45)


def lantern(M, bone, s, big=False):
    """철도 신호등: M = 매다는 고리 자리, 아래로 매달림(-z), 앞 = -y"""
    M = M @ Matrix.Scale(s, 4); L_ = lambda prof, mat, **k: lathe(prof, mat, bone, M4=M, **k)
    L_([(.10, -.60), (.165, -.595), (.165, -.55), (.14, -.545), (.14, -.20), (.165, -.195), (.165, -.15), (.13, -.13), (.07, -.09), (.045, -.05), (.03, -.045), (.001, -.04)], 'dark', n=16, mats=['dark', 'dark', 'black', 'black', 'black', 'dark', 'dark', 'dark', 'dark', 'dark', 'dark'], power=2.6)
    for sx in (-1, 1):
        for y in (-.115, .115): tube([M @ V3(sx * .135, y, -.55), M @ V3(sx * .135, y, -.19)], [.020 * s] * 2, 'dark', bone, n=6)
    plate([(-.10, -.53), (.10, -.53), (.10, -.21), (-.10, -.21)], -.155, .03, 'glass2', bone, M4=M, bevel=.004)
    for z, m in ((-.29, 'lampR'), (-.44, 'lampY')):
        for q, sg in ((-1, 1), (1, -1)): lathe([(.082, 0), (.082, .015), (.05, .038), (.001, .044)], m, bone, n=20, M4=M @ Matrix.Translation((0, q * .15, z)) @ Matrix.Rotation(sg * math.pi / 2, 4, 'X')); torus((0, q * .155, z), .083, .012, 'black', bone, n=20, m=6, M4=M)
    if not big: torus((0, 0, .02), .075, .020, 'dark', bone, n=20, m=8, M4=M)


def signal(plus=False):
    g = .14   # 기본형 뼈대의 발바닥 높이
    J = dict(Left=((.11, -.01, .62), (.145, -.04, .42), (.17, -.02, g)), Right=((-.11, -.01, .62), (-.145, -.04, .42), (-.17, -.02, g)))
    fl = V3(.69, -.40, -.45).normalized(); fr = V3(-.95, -.30, 0).normalized()
    A = dict(Left=((.18, .04, 1.14), (.35, .02, 1.14), tuple(V3(.35, .02, 1.14) + fl * .13)), Right=((-.18, .04, 1.14), (-.35, .02, 1.14), tuple(V3(-.35, .02, 1.14) + fr * .13)))
    # 얼굴 · 귀 덮개 · 투구 모자
    ball((0, .0, 1.41), .215, 'black', H, n=20, s=(1, .92, .95)); fc = lambda x, z: -.198 * math.sqrt(max(.02, 1 - (x / .215) ** 2 - ((z - 1.41) / .205) ** 2)) - .008
    face(fc, 1.462, .195, .185)
    for sx in (-1, 1):
        moon(fc, sx, .088, 1.487, .112, .082, .0); M = Matrix.Translation((sx * .235, .0, 1.42)) @ Matrix.Rotation(-sx * .55, 4, 'Z') @ Matrix.Rotation(sx * math.pi / 2, 4, 'Y')
        lathe([(.10, -.05), (.115, -.03), (.115, .03), (.095, .055), (.085, .045), (.001, .045)], 'gold', H, n=22, M4=M, mats=['gold2', 'gold', 'gold', 'gold', 'gold2']); [ball(M @ V3(.055 * math.cos(a), .055 * math.sin(a), .047), .019, 'black', H, n=8, s=(1, 1, .5)) for a in [math.pi * i / 3 for i in range(6)]]
    T = cap(1.562, .245, .345, .26, (0, .01, 0), tilt=-.08, mat='cloth', visor=.050, droop=.030, grill=2 if not plus else 5, lean=0 if not plus else -.10)
    if plus:
        for x, y in ((-.10, -.12), (.16, -.05), (.05, .16)): spike(T @ V3(x, y, .30), (x, y, .5), .035, .10, H, 'brown')
        plate([(-.05, -.05), (.05, -.06), (.055, .05), (-.04, .055)], 0, .012, 'brown', H, M4=T @ look((.24, -.21, .20), (1, -1, .2)))
    # 목수건
    scarf(1.235, .145); plate([(-.19, 1.25), (.19, 1.25), (.12, 1.13), (0, 1.01), (-.12, 1.13)], 0, .03, 'red', S2, curve=lambda x, z: -.215 - .03 * (1 - abs(x) / .19) + .12 * (1.25 - z), bevel=.008)
    lathe([(.12, .62), (.165, .70), (.155, .86), (.18, 1.0), (.185, 1.12), (.11, 1.21)], 'dark', None, sy=.80, n=24)
    tab = [(1.18, .13, .11, .0), (1.13, .195, .16, .0), (1.0, .20, .172, .0), (.86, .178, .155, .0), (.76, .25, .215, .0), (.60, .335, .29, .01)]
    zz = ragged(10, .555, .10); coat(tab, zz, 11, .22, 2 * math.pi - .22, trim=.02, trimw=.06, mat='cloth' if plus else 'cloth2', edge='cloth2' if plus else 'cloth', inner='cloth_in', n=60)
    if not plus:
        for sx in (-1, 1): sheet(lambda u, v: on_coat(tab, math.pi + sx * 0 + (sx * 1.9 + math.pi) - .5 + u, .70 - (.13 - .06 * abs(((u * 4) % 1) * 2 - 1)) * v, 1.03), lin(0, 1, 17), [0, .5, 1], .008, lambda u, v: 'skin', None, inner='cloth_in')
        tube([(-.05, -.178, .875), (.05, -.178, .875)], [.02, .02], 'gold', SP, n=8); [ball((sx * .07, -.175, .875), .040, 'gold', SP, n=12, s=(1, .6, 1)) for sx in (-1, 1)]
    else:
        for i in range(9): a = .45 + i * .66; z = zz(a); bolt([on_coat(tab, a, z + .012, 1.03), on_coat(tab, a + .1, z + .07, 1.035), on_coat(tab, a - .04, z + .11, 1.035), on_coat(tab, a + .06, z + .16, 1.03)], .018, None); sheet(lambda u, v: on_coat(tab, a - .22 + .44 * u, z + .075 * (1 - v) * (1 - abs(2 * u - 1)) + .008, 1.026), lin(0, 1, 7), [0, 1], .006, lambda u, v: 'red', None, inner='red2')
        lathe([(.178, .85), (.195, .855), (.195, .90), (.178, .905)], 'leather', SP, sy=.86, n=24); buckle(0, .878, .05, .042, -.185, SP); gear((-.17, .22, .74), .085, (-.4, 1, 0), HIP)
        for x, z, y in ((-.20, .72, -.20), (.21, .74, -.19)): plate([(-.055, -.03), (.0, -.055), (.06, -.02), (.04, .05), (-.04, .045)], 0, .012, 'brown', HIP, M4=look((x, y, z), (x * 4, -1, .2)))
    legs(J, .075, .3, .135, .28, boot_top=.24, foot=.15, plain=True, mat='cloth2' if not plus else 'dark')
    o = arms(A, [.070, .066, .062], (), mat='cloth')
    for sx, side in SIDES:
        w, d = o[side]; cuff(w - d * .085, w + d * .01, .092, .100, 'pink' if not plus else 'cloth2', HAND(side), t=.03); f = J[side][2]; lathe([(.085, g + .175), (.115, g + .18), (.115, g + .25), (.085, g + .26)], 'pink' if not plus else 'cloth2', B(side, 'Foot'), (f[0], f[1], 0), n=16)
    r = .078; w, d = o['Right']; U, F, W = V3(.87, .18, .45), V3(-.07, -.87, .49), V3(.48, -.46, -.75); G = HAND('Right'); c = w + d * 1.95 * r; O = -W
    if not plus:   # 오른손 깃발 · 왼손 신호등
        h = (U * .80 + F * .50 + O * .30).normalized(); grip(c, h, d, r, 'Right', mat='pink'); tube([c - h * .17, c + h * .74], [.026, .026], 'dark', G, n=10); ball(c + h * .77, .048, 'gold', G, n=12); ball(c - h * .17, .034, 'gold', G, n=10); M = Matrix.Translation(c) @ look((0, 0, 0), (F - h * F.dot(h)).normalized(), h); lathe([(.035, .11), (.042, .12), (.042, .17), (.035, .18)], 'gold', G, n=12, M4=M)
        e = (O * .75 - F * .55); e = (e - h * e.dot(h)).normalized(); n_ = h.cross(e)
        def cloth(u, v): t = abs(((v * 3) % 1) * 2 - 1); return c + h * (.70 - .46 * v) + e * (.44 * u) - h * (.16 * u ** 1.4 + (.08 * t * v ** 6 * (1 if u > .1 else 0)) * 1.5) + n_ * .045 * math.sin(u * 7)
        sheet(cloth, lin(0, 1, 15), lin(0, 1, 19), .014, lambda u, v: 'red', G, inner='red'); sheet(lambda u, v: cloth(u, .34 + .28 * v) + n_ * .006, lin(0, 1, 15), lin(0, 1, 5), .012, lambda u, v: 'cream', G, inner='cream'); sheet(lambda u, v: cloth(u, .34 + .28 * v) - n_ * .008, lin(0, 1, 15), lin(0, 1, 5), .012, lambda u, v: 'cream', G, inner='cream')
        w, d = o['Left']; U, F, W = V3(-.80, -.02, .59), V3(-.31, -.84, -.44), V3(.51, -.54, .67); G = HAND('Left'); c = w + d * 1.95 * r; grip(c, F, d, r, 'Left', mat='pink'); lantern(Matrix.Translation(c) @ look((0, 0, 0), F, U) @ Matrix.Translation((0, 0, -.095)), G, 1.0); mark('Muzzle', c - U * .33 + F * .15, G)
    else:          # 긴 신호 지팡이
        h = (U * .95 + F * .22 + O * .16).normalized(); grip(c, h, d, r, 'Right', mat='pink'); tube([c - h * .50, c + h * .78], [.030, .030], 'dark', G, n=10); tube([c - h * .52, c - h * .26], [.034, .034], 'gold', G, n=10); fr_ = (F - h * F.dot(h)).normalized(); M = Matrix.Translation(c + h * 1.40) @ look((0, 0, 0), fr_, h); lathe([(.035, -.68), (.048, -.67), (.048, -.62), (.035, -.61)], 'gold', G, n=12, M4=M); lantern(M, G, 1.0, True); mark('Muzzle', c + h * 1.05 + fr_ * .2, G)
        torus((0, 0, -.16), .215, .026, 'gold', G, n=26, m=8, M4=M @ Matrix.Translation((0, .05, 0)))
        for i in range(7): a = -1.35 + i * .45; spike(M @ V3(.225 * math.sin(a), .05, -.16 + .225 * math.cos(a)), M.to_3x3() @ V3(math.sin(a), 0, math.cos(a)), .032, .12, G)
        e = (O * .8 - F * .5); e = (e - h * e.dot(h)).normalized(); n_ = h.cross(e)
        sheet(lambda u, v: c + h * (.68 - .30 * v) + e * .30 * u - h * (.28 * u + .07 * abs(((v * 3) % 1) * 2 - 1) * u) + n_ * .03 * math.sin(u * 6), lin(0, 1, 9), lin(0, 1, 13), .014, lambda u, v: 'cream' if .4 < u < .7 else 'red', G, inner='red2')
        w, d = o['Left']; hand(w + d * .03, d, .08, 'pink', 'Left', fist=True, palm=(0, .2, .9), thumb=1)
    key((0, .15, 1.02) if not plus else (-.06, .15, 1.04), (0, 1, .15) if not plus else (-.35, .85, .35), .075, .17, roll=0)


ALL = {}
GAZE = dict(conductor=(22, .03, 1.44), porter=(20, -.12, 1.42), signal=(20, .02, 1.28))
for n, f, q in (('conductor', conductor, PLUS), ('porter', porter, PORT), ('signal', signal, PLUS)):
    C = 'Ch2_' + n.capitalize(); ALL[n] = (C, f, PAL); ALL[n + '_plus'] = (C + '_Plus', lambda f=f: f(True), q)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f(); gaze(*GAZE[k.split('_')[0]]); out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
        finish(n, f'{out}/{n}_basecolor.png', pal)['raw'] = 1; bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend')
