# 보스 · 중간 보스 9종 (2026-12-28). 시안 = Art/concepts/remodel/remodel_ch{1,2,3}_boss_v1.png · remodel_ch4_boss_a_v1.png · remodel_ch45_boss_b_v1.png (코덱스)
#   blender -b --factory-startup -P blender_char_boss.py -- <clock|hunter|loco|station|staff|magician|executioner|hour|minute|lord> <출력 폴더>
# 좌표 = 옛 뼈대의 기준 자세 (키 2, 앞 = -Y, 캐릭터 왼쪽 = +X). 붙박이 무기(바늘 칼 · 산탄총 · 올가미 · 쌍날)는 옛 메시와 같은 자리, 따로 붙은 무기는 wgrip으로 쥠
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_char_ch1 as C1, blender_char_ch2 as C2, blender_char_ch4 as C4
from blender_char_ch5 import *
P1 = dict(C1.PAL, metal='E2B040', metal2='B88830', glove='46345F', skin='F6E6BE', brown='B9772E', brown2='8A5524', stone='5B4080', stone2='7B5EA6', stoned='33264F')
P2 = dict(C2.PAL, green='35E07A', metal='E6B23E', metal2='BC8A30', skin='B9A0DC', stone='5A4386', stone2='B9A0DC', stoned='33264F', glove='B9A0DC')
P3_ = dict(C2.PAL, cloth='5B3F92', cloth2='7E5FB8', dark='33295C', gold='F2BE3A', gold2='C98F2A', red='C02A3E', red2='7C1A34', white='F6F2FA', glove='F6F2FA', metal='F2BE3A', metal2='C98F2A', skin='F1EAF4', eye='B77CFF', gem='E0243C', boot='3A2C66')
P4 = dict(C4.PAL, cloth='5C5C64', cloth2='A6A6AE', brown='EDE8E2', brown2='B4B2B8')
P5 = dict(PAL, cloth='26397E', cloth2='3E58AE', cloth_in='0E1538', dark='161F4C', metal='B7C3DC', metal2='7C8AAC', gold='E8B04A', gold2='B27E2C', glow='35E6F2', eye='20E8FF', cream='F4E9C8', skin='F4E9C8', glove='B7C3DC', glass='F4D79A', glass2='C99A4E', black='0A0C1C', boot='8C9ABC', sole='5A6788', white='FFFFFF')


def R_(v): return Matrix.Rotation(v, 4, 'Y')


def chain(P, r, bone, mat='gold2', n=None):
    """사슬: 번갈아 돌린 고리"""
    n = n or max(3, int(sum((Vector(b) - Vector(a)).length for a, b in zip(P, P[1:])) / (r * 2.3)))
    for i in range(n):
        t = i / max(1, n - 1); c = curve_at([Vector(p) for p in P], min(t, .999)); g = (curve_at([Vector(p) for p in P], min(t + .02, .999)) - curve_at([Vector(p) for p in P], max(t - .02, 0))).normalized()
        torus((0, 0, 0), r, r * .34, mat, bone, n=10, m=5, sx=.68, M4=Matrix.Translation(c) @ g.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(math.pi / 2 * (i % 2), 4, 'Z'))


def wheel(c, R, d, bone, t=.06, mat='gold', spokes=6, inner='dark', teeth=0):
    """바퀴: 테 + 살 + 굴대"""
    M = look(c, d); torus((0, 0, 0), R * .86, R * .14, mat, bone, n=30, m=8, M4=M); lathe([(R * .80, -t * .2), (R * .80, t * .2)], inner, bone, n=24, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for s in (-1, 1):
        for i in range(spokes): a = 2 * math.pi * i / spokes; tube([M @ V3(R * .15 * math.sin(a), s * t * .3, R * .15 * math.cos(a)), M @ V3(R * .8 * math.sin(a), s * t * .3, R * .8 * math.cos(a))], [R * .055, R * .055], mat, bone, n=6)
    lathe([(R * .22, -t * .9), (R * .24, -t * .8), (R * .24, t * .8), (R * .22, t * .9)], 'gold2', bone, n=16, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X')); ball(M @ V3(0, -t * .9, 0), R * .10, mat, bone, n=10)
    if teeth: gear(c, R * 1.18, d, bone, teeth=teeth, t=t * .7, mat=mat)


def slab(x, y0, side, w, l, h, mat, trim, tz=.05):
    """각진 큰 발: 앞이 넓은 널판 + 밑단"""
    b = B(side, 'Foot'); Y = [(-w, 0), (-w * 1.05, h * .25), (-w * .80, h * .80), (-w * .62, h), (w * .62, h), (w * .80, h * .80), (w * 1.05, h * .25), (w, 0)]
    V = [V3(x + p * k, y0 + y, z * q) for y, q, k in ((-l * .62, .62, .92), (-l * .40, 1, 1), (l * .38, 1, 1)) for p, z in Y]; n = len(Y); F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(2) for j in range(n)] + [tuple(range(n))[::-1], tuple(range(2 * n, 3 * n))]; add(V, F, mat, b, smooth=False, bevel=.012)
    W = w * 1.12; plate([(x - W, 0), (x + W, 0), (x + W, tz), (x - W, tz)], y0 - l * .66, .05, trim, b, bevel=.010); [plate([(-l * .66, 0), (l * .40, 0), (l * .40, tz), (-l * .66, tz)], -.02, .04, trim, b, M4=Matrix.Translation((x + s * W * .97, y0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Z'), bevel=.010) for s in (-1, 1)]
    for q in (-.6, 0, .6): ball((x + q * w, y0 - l * .67, tz * .55), .014, 'gold2', b, n=8)


def halo(c, R, r, bone, mat='metal', ticks=12, tick='black', wide=.0, sweep=2 * math.pi, start=0.0):
    """머리 뒤 시계 고리"""
    c = Vector(c)
    if wide: sheet(lambda a, v: c + V3((R - wide + 2 * wide * v) * math.sin(a), 0, (R - wide + 2 * wide * v) * math.cos(a)), [2 * math.pi * i / 40 for i in range(40)], [0, .06, .94, 1], .06, lambda a, v: mat, bone, closed=True, inner=mat, angle=30)
    else: n = 44; tube([c + V3(R * math.sin(start + sweep * i / n), 0, R * math.cos(start + sweep * i / n)) for i in range(n + 1)], [r] * (n + 1), mat, bone, n=9, sub=1)
    for i in range(ticks):
        a = start + sweep * i / ticks; big = i % 3 == 0; u = V3(math.sin(a), 0, math.cos(a)); v = V3(u.z, 0, -u.x)
        if wide: [plate([((u * (R + wide * .55) + v * .022)[0], (u * (R + wide * .55) + v * .022)[2]), ((u * (R + wide * .55) - v * .022)[0], (u * (R + wide * .55) - v * .022)[2]), ((u * (R - wide * .55) - v * .022)[0], (u * (R - wide * .55) - v * .022)[2]), ((u * (R - wide * .55) + v * .022)[0], (u * (R - wide * .55) + v * .022)[2])], s * .036 - .007, .014, tick, bone, M4=Matrix.Translation(c), bevel=0) for s in (-1, 1)]
        else: tube([c + u * R * .98, c + u * R * (.80 if big else .88)], [r * .7, r * (.7 if big else .5)], mat, bone, n=6)


def hood_blade(c, h, out, L, W, bone, mat='metal', side=1):
    """초승달 큰 날: c = 쥔 자리, 날은 바깥(out)으로 휘며 위에서 아래로"""
    M = look(c, V3(0, -1, 0)); s = side; O = [(-.02, .20), (.10, .26), (.17, .18), (.215, .02), (.21, -.18), (.15, -.38), (.03, -.56), (-.03, -.62)]; I = [(-.01, -.50), (.055, -.34), (.085, -.18), (.075, -.02), (.03, .08), (-.03, .11)]
    plate([(s * x, z) for x, z in O + I], -.022, .044, mat, bone, M4=M, bevel=.010); E_ = [(.02, .215), (.12, .20), (.165, .02), (.16, -.17), (.11, -.35), (.02, -.50)]; E2 = [(.05, -.40), (.105, -.18), (.110, -.0), (.075, .11), (.02, .15)]
    [plate([(s * x, z) for x, z in E_ + E2], y, .010, 'cloth', bone, M4=M, bevel=.003) for y in (-.034, .024)]
    for k in ((.105, .10, .030), (.13, -.08, .026), (.105, -.24, .022)): [torus((s * k[0], y, k[1]), k[2], .008, 'metal', bone, n=14, m=5, M4=M) for y in (-.040, .040)]
    tube([M @ V3(-s * .015, 0, .16), M @ V3(-s * .015, 0, -.16)], [.024, .024], 'leather', bone, n=10); [ball(M @ V3(-s * .015, 0, z), .032, 'metal', bone, n=10) for z in (.17, -.17)]


def pants(J, r0, r1, r2, mat='dark'):
    for sx, side in SIDES: h, k, f = [Vector(q) for q in J[side]]; tube([h, k, V3(f.x, f.y, .12)], [r0, r1, r2], mat, '~leg', n=14)


def rays(p, bone, L, r=.02, mat='gold'):
    """시계 바늘 모양 장식: p에서 d 방향"""
    for d, l in L: l *= 1.25; d = Vector(d).normalized(); q = Vector(p); tube([q, q + d * l * .55], [r * .7, r * .6], mat, bone, n=6); torus(q + d * l * .40, r * 1.5, r * .5, mat, bone, n=10, m=5); crystal(q + d * l * .78, d, l * .50, r * 1.9, bone, mat, 4)


# ---------- 1장 ----------
def clock_giant():
    J = dict(Left=((.18, 0, .90), (.36, -.20, .58), (.49, -.20, 0)), Right=((-.18, 0, .90), (-.31, -.20, .58), (-.44, -.19, 0))); A = dict(Left=((.41, -.14, 1.44), (.60, -.28, 1.06), (.70, -.40, .85)), Right=((-.40, .02, 1.45), (-.51, -.04, 1.06), (-.66, -.20, .84)))
    TC, TS = V3(0, -.08, 1.40), (.43, .37, .40); ball(TC, 1, 'stone', S2, n=28, s=TS); lathe([(.24, .86), (.27, .92), (.27, 1.02), (.30, 1.10)], 'stoned', SP, sy=.85, n=24); on = lambda a, b, k=1.0: TC + V3(TS[0] * k * math.sin(a) * math.cos(b), -TS[1] * k * math.cos(a) * math.cos(b), TS[2] * k * math.sin(b))
    sheet(lambda a, v: on(a, -.62 + .14 * v, 1.03), [2 * math.pi * i / 40 for i in range(40)], [0, .1, .9, 1], .03, lambda a, v: 'brown', S2, closed=True, inner='brown2', angle=30); [ball(on(2 * math.pi * i / 14, -.55, 1.065), .017, 'gold2', S2, n=8) for i in range(14)]
    for k in (1.9, -1.9): sheet(lambda b, v: on(k + .10 * (v - .5), b, 1.03), lin(-.5, 1.25, 14), [0, .1, .9, 1], .03, lambda a, v: 'brown', S2, inner='brown2')
    # 얼굴 시계 · 용두 · 녹은 금
    CD = V3(0, -1, .62).normalized(); CC = TC + V3(0, -.325, .165); M = look(CC, CD); clock(CC, .275, CD, S2, hm=(-.95, 2.55), t=.09); torus((0, .02, 0), .302, .046, 'glass', S2, n=30, m=8, M4=M)
    lathe([(.11, 1.74), (.12, 1.76), (.09, 1.79), (.055, 1.82), (.055, 1.87), (.10, 1.885), (.115, 1.92), (.11, 1.97), (.07, 2.0), (.001, 2.0)], 'gold', S2, (0, -.06, 0), n=20)
    for a, l, r in ((-1.15, .16, .026), (-.85, .28, .030), (-.52, .16, .026), (-.20, .24, .032), (.06, .66, .042), (.34, .20, .030), (.66, .30, .030), (1.0, .18, .026), (1.3, .24, .026)):
        p = M @ V3(.285 * math.sin(a) * 1.05, .0, -.285 * math.cos(a) * 1.02); z = p.z; f = lambda q: V3(p.x, min(p.y, -.08 - TS[1] * 1.05 * math.sqrt(max(.02, 1 - (p.x / TS[0]) ** 2 - ((q - 1.40) / TS[2]) ** 2)) if q > 1.06 else -.36), q); tube([f(z + .03), f(z - l * .35), f(z - l * .72), f(z - l)], [r * 2.0, r * 1.2, r * .75, r * 1.3], 'glass', S2, n=9, sub=3)
    # 등의 톱니
    wheel((0, .34, 1.44), .29, (0, 1, .1), S2, teeth=16, mat='brown', inner='brown2'); wheel((.36, .24, 1.68), .20, (.15, 1, .1), S2, teeth=12, mat='brown', inner='brown2'); wheel((.13, .22, 1.84), .11, (0, 1, 0), S2, teeth=10, mat='gold', inner='brown2'); gear((.52, .16, 1.56), .12, (.2, -1, .1), S2, teeth=10, mat='gold'); gear((.52, -.16, 1.52), .075, (.4, -1, .2), S2, teeth=8, mat='gold'); gear((.0, -.29, .97), .095, (0, -1, .1), HIP, teeth=9, mat='gold', t=.05); gear((.17, -.24, .98), .055, (.3, -1, .1), HIP, teeth=8, mat='brown'); gear((0, .26, .95), .10, (0, 1, 0), HIP, teeth=9, mat='brown')
    for x, y, z, l in ((-.36, -.20, 1.12, .22), (-.28, -.27, 1.10, .16), (.30, -.27, 1.10, .20), (.38, -.14, 1.12, .26), (-.12, -.30, .96, .18), (.13, -.29, .90, .16), (-.25, .24, 1.10, .2), (.25, .24, 1.10, .24)): chain([(x, y, z), (x, y, z - l * .5), (x, y, z - l)], .020, HIP if z < 1 else SP)
    lathe([(.255, .86), (.275, .87), (.275, .93), (.255, .94)], 'brown', HIP, sy=.88, n=26)
    # 붉은 어깨천
    tube([(-.36, .08, 1.62), (-.42, .10, 1.78)], [.035, .035], 'brown2', S2, n=8); tail((-.40, .10, 1.72), (-.9, .10, -.55), .46, .24, wav=.05); tail((-.40, .12, 1.66), (-.7, .3, -.95), .36, .16, wav=.04)
    o = arms(A, [.150, .160, .155], (), mat='stone')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; b, fb = B(side, 'Arm'), B(side, 'ForeArm'); ball(a, .20, 'stone', b + '+' + B(side, 'Shoulder'), n=20, s=(1, 1, .95)); cuff(a + f * .22, a + f * .42, .185, .190, 'brown', b, 10, t=.04); cuff(a + f * .72, a + f * .94, .185, .190, 'brown', b, 10, t=.04); cuff(e + d * .02, e + d * .34, .188, .200, 'brown', fb, 10, t=.045); cuff(e + d * .66, e + d * 1.05, .188, .198, 'brown', fb, 10, t=.045)
        for q in range(4): n = V3(sx * (.6 - q * .3), -.75 + q * .2, -.2).normalized(); drip(e + d * .9 + n * .17, .20 + .07 * (q % 2), .026, fb); drip(a + f * .9 + n * .17, .13 + .05 * (q % 2), .022, b)
    # 바늘 칼: 옛 메시와 같은 끝점
    for side, p, tip, dd in (('Left', (.80, -.46, .76), (1.22, -.94, 1.26), None), ('Right', (-.70, -.24, .60), (-1.18, -.90, .17), (-.12, -.05, -1))):
        p, tip = Vector(p), Vector(tip); ax = (tip - p).normalized(); L = (tip - p).length; fb = FIST(side); d = o[side][1] if dd is None else Vector(dd); grip(p, ax, d, .135, side, mat='glove', bone=FIST(side)); M = Matrix.Translation(p) @ ax.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        tube([M @ V3(0, 0, -.22), M @ V3(0, 0, .22)], [.036, .036], 'brown2', fb, n=10); ball(M @ V3(0, 0, -.24), .055, 'gold', fb, n=12); lathe([(.09, .17), (.10, .19), (.07, .23)], 'gold', fb, n=14, M4=M)
        q = [(-.05, .22), (-.105, .32), (-.055, .40), (-.075, .52), (0, L), (.075, .52), (.055, .40), (.105, .32), (.05, .22)]; plate(q, -.022, .044, 'gold', fb, M4=M, bevel=.012); [torus((0, y, .32), .045, .012, 'gold2', fb, n=14, m=5, M4=M) for y in (-.03, .03)]; [plate([(-.018, .42), (.018, .42), (0, L * .9)], y, .012, 'gold2', fb, M4=M, bevel=.002) for y in (-.034, .022)]
    # 다리
    pants(J, .165, .165, .19, 'stone')
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; g = V3(f.x, f.y, .15); u, l = B(side, 'UpLeg'), B(side, 'Leg'); d1, d2 = k - h, g - k; cuff(h + d1 * .30, h + d1 * .50, .185, .19, 'brown', u, 10, t=.035); cuff(h + d1 * .68, h + d1 * .88, .185, .19, 'brown', u, 10, t=.035); cuff(k - d2 * .08, k + d2 * .22, .20, .205, 'brown', l, 12, t=.045); tube([k + d2 * .15, g], [.175, .225], 'stone', l, n=14); cuff(k + d2 * .80, k + d2 * 1.0, .225, .24, 'brown', l, 12, t=.04)
        torus(k + d2 * .24, .190, .034, 'glass', l, axis='Z', n=22, m=7); slab(f.x, f.y, side, .23, .46, .17, 'brown2', 'brown', .05)
        for i, (a, zz) in enumerate(((-.9, .30), (-.35, .16), (.2, .34), (.7, .10), (1.5, .26), (-1.7, .2))): n = V3(math.sin(a), -math.cos(a), 0); q = k + d2 * .20; tube([q + n * .185, k + d2 * .45 + n * .200, V3(f.x, f.y, .15 + zz * .35) + n * .218], [.046, .030, .042], 'glass', l, n=8, sub=2)
        lathe([(.10, 0), (.11, .010), (.07, .030), (.03, .10)], 'glass', B(side, 'Foot'), (f.x - sx * .13, f.y - .30, 0), n=14)


def hunter():
    J = dict(Left=((.11, -.02, .87), (.23, -.09, .54), (.35, -.11, 0)), Right=((-.11, .03, .87), (-.21, .03, .53), (-.28, .06, 0))); A = dict(Left=((.18, -.01, 1.32), (.37, -.09, 1.16), (.52, -.24, 1.17)), Right=((-.20, -.01, 1.28), (-.37, -.11, 1.03), (-.42, -.27, .87)))
    hx = -.04; ball((hx, .02, 1.58), .165, 'dark', H, n=20); clock((hx, -.175, 1.600), .165, (0, -1, .12), H, hm=(-.02, .05)); torus((hx, -.14, 1.600), .185, .024, 'gold2', H, n=26, m=6); [gear((hx + sx * .18, .0, 1.57), .09, (sx, 0, 0), H, t=.03) for sx in (-1, 1)]
    zb = 1.735
    def brim(u, v): r = .17 + .33 * v; q = abs(math.sin(u)); return (hx + r * math.sin(u) * 1.12, .0 - r * math.cos(u) * (.92 - .20 * max(0, math.cos(u))), zb + .12 * v * v * q ** 3 + .015 * v * v * (1 - q))
    U = [2 * math.pi * i / 40 for i in range(40)]; sheet(brim, U, [0, .35, .7, .93, 1], .038, lambda u, v: 'cloth', H, closed=True, inner='cloth_in')
    lathe([(.185, 0), (.19, .02), (.19, .085), (.183, .09), (.165, .21), (.15, .265), (.10, .25), (.001, .215)], 'cloth', H, (hx, 0, zb), n=24, mats=['brown', 'brown', 'brown', 'cloth', 'cloth', 'cloth', 'cloth_in']); [ball((hx + sx * .08, 0, zb + .25), .072, 'cloth', H, n=12, s=(1, 1.4, .7)) for sx in (-1, 1)]; buckle(hx, zb + .055, .060, .052, -.215, H)
    # 스카프 · 망토
    wrap(1.395, .205, sy=.92, drop=.055, h=.066); cp = [(1.44, .17, .15, .01), (1.36, .30, .25, .01), (1.20, .38, .31, .02), (1.05, .42, .34, .03)]; coat(cp, rag(9, 1.24, 1.08), 9, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=80, bone=S2); coat([(z, x * 1.06, y * 1.06, c) for z, x, y, c in cp], rag(8, 1.32, 1.22, .4), 7, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=70, bone=S2)
    gear((.14, -.325, 1.32), .085, (.3, -1, .25), S2, t=.05); drip((.14, -.35, 1.25), .14, .024, S2); tube([(.10, -.34, 1.29), (-.08, -.35, 1.18)], [.014, .014], 'gold', S2, n=6); gear((-.10, -.35, 1.17), .045, (0, -1, .1), S2, teeth=6)
    lathe([(.15, .84), (.185, .92), (.18, 1.02), (.21, 1.18), (.19, 1.32), (.10, 1.42)], 'dark', None, sy=.80, n=24); belt(.98, .20, .165, .085, 'brown', bk=False); [ball((.20 * math.sin(a), -.166 * math.cos(a), .98), .014, 'gold', SP, n=6) for a in lin(.45, 5.8, 13)]; buckle(0, .98, .075, .062, -.205, SP, t=.04)
    for a in (-.75, 1.9, -2.2): M = Matrix.Rotation(a, 4, 'Z'); plate([(-.055, .955), (.055, .955), (.055, .85), (-.055, .85)], -.225, .06, 'brown', SP, M4=M, bevel=.010); plate([(-.058, .958), (.058, .958), (.050, .90), (0, .885), (-.050, .90)], -.235, .02, 'gold2', SP, M4=M, bevel=.004)
    for x, z, w, r in ((.12, .92, .05, .1), (.19, .91, .055, -.12), (.16, .86, .05, .02)): plate([(-w, 0), (w, 0), (w * .95, -.17), (.01, -.19), (-w * .9, -.165)], -.0, .012, 'cream', HIP, M4=Matrix.Translation((x, -.195 - (.92 - z) * .3 - x * -.25, z)) @ R_(r), bevel=.002)
    # 찢어진 긴 자락
    t2 = [(.96, .185, .155, 0), (.78, .27, .24, .02), (.52, .40, .38, .08), (.20, .54, .54, .16)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], rag(8, .52, .24, .5), 12, .70, 2 * math.pi - .70, trim=0, trimw=.01, mat='red2', edge='red2', inner='red2', n=80); coat(t2, rag(8, .56, .26), 12, .85, 2 * math.pi - .85, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=80); coat([(z, x * 1.05, y * 1.05, c) for z, x, y, c in t2], rag(8, .82, .66), 7, .30, 2 * math.pi - .30, trim=0, trimw=.01, mat='cloth', edge='cloth', n=80)
    o = arms(A, [.090, .086, .080], ())
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; cuff(a + f * .62, a + f * .88, .104, .106, 'brown', B(side, 'Arm'), 6, t=.022); cuff(e + d * .10, e + d * .38, .108, .110, 'brown', B(side, 'ForeArm'), 6, t=.025); cuff(e + d * .66, e + d * .98, .108, .116, 'brown', B(side, 'ForeArm'), 6, t=.025)
    # 쌍열 산탄총 (오른팔 앞으로) · 올가미 (왼손)
    R = B('Right', 'Hand'); g = V3(-.44, -.33, .83); ax = V3(-.16, -.62, -.60).normalized(); grip(g, V3(-.35, -.55, .76), (-.12, -.55, -.60), .092, 'Right'); M = look(g + V3(0, 0, .02), ax, (0, -.7, .7))
    for sx in (-1, 1): Q = M @ Matrix.Translation((sx * .044, 0, .045)) @ Matrix.Rotation(math.pi / 2, 4, 'X'); lathe([(.030, .02), (.042, .06), (.042, .40), (.050, .405), (.050, .45), (.030, .45), (.028, .38), (.001, .37)], 'stoned', R, n=14, M4=Q, mats=['gold2', 'stoned', 'gold', 'gold', 'gold', 'black', 'black'])
    [cuff(M @ V3(0, -y, .045), M @ V3(0, -y - .045, .045), .098, .098, 'gold', R, t=.03) for y in (.06, .24)]; tube([M @ V3(0, -.06, .02), M @ V3(0, .08, -.0), M @ V3(0, .17, -.07)], [.046, .044, .036], 'brown2', R, n=10); mark('Muzzle', M @ V3(0, -.46, .045), R)
    L = B('Left', 'Hand'); c = V3(.67, -.30, 1.17); grip(c, (0, -.25, 1), (.9, -.35, .0), .092, 'Left'); tube([c + V3(0, .03, .13), c + V3(.0, 0, 0), c + V3(0, -.03, -.13)], [.020, .024, .020], 'brown', L, n=8)
    for k, (rx, rz, an) in enumerate(((.17, .13, .1), (.20, .15, -.25), (.15, .17, .45))): tube([c + V3(.16 + rx * math.cos(q), .02 * k - .03, .06 + rz * math.sin(q) + .3 * an * rx * math.cos(q)) for q in lin(math.pi, 3 * math.pi, 25)], [.017] * 25, 'brown', L, n=7, sub=1)
    chain([(.80, -.29, 1.02), (.88, -.28, .88), (.90, -.27, .74)], .020, L, 'gold'); lathe([(.085, -.018), (.095, -.010), (.095, .010), (.085, .018)], 'gold', L, n=22, M4=look((.90, -.27, .62), (0, -1, .1)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); torus((.90, -.27, .62), .088, .016, 'gold2', L, n=22, m=6)
    legs(J, .090, .27, .13, .32, boot_top=.26, foot=.15, plain=True, mat='dark')
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; g = V3(f.x, f.y - .02, .20); d1, d2 = k - h, g - k
        for t in (.55, .82): cuff(h + d1 * t, h + d1 * (t + .13), .112, .110, 'brown', B(side, 'UpLeg'), 5, t=.022); buckle(0, 0, .035, .032, -.015, B(side, 'UpLeg'), M4=look(h + d1 * (t + .06) + V3(0, -.112, 0), (0, -1, 0)))
        cuff(k + d2 * .45, k + d2 * .60, .100, .100, 'brown', B(side, 'Leg'), 5, t=.022); cuff(g + V3(0, 0, -.02), g + V3(0, 0, .045), .115, .118, 'brown', B(side, 'Foot'), 6, t=.025); buckle(0, 0, .04, .035, -.015, B(side, 'Foot'), M4=look(g + V3(0, -.118, .012), (0, -1, .1)))
    key((-.01, .19, 1.30), (.30, .72, .62), .115, .34, roll=.35)


# ---------- 2장 ----------
def loco():
    J = dict(Left=((.17, 0, .96), (.31, -.03, .57), (.43, 0, 0)), Right=((-.17, 0, .96), (-.31, -.03, .57), (-.43, 0, 0))); A = dict(Left=((.47, .10, 1.44), (.75, .09, 1.19), (.94, .02, .93)), Right=((-.47, .10, 1.44), (-.75, .09, 1.19), (-.95, .06, .96)))
    # 보일러 몸통
    lathe([(.30, 1.06), (.36, 1.12), (.40, 1.28), (.40, 1.48), (.34, 1.60), (.20, 1.64)], 'stone', S2, sy=.86, power=3.2, n=36); lathe([(.20, .92), (.22, 1.0), (.30, 1.08)], 'stoned', SP, sy=.85, power=2.6, n=28)
    for z in (1.17, 1.53): lathe([(.385, z - .03), (.415 if z < 1.4 else .39, z - .024), (.415 if z < 1.4 else .39, z + .024), (.385, z + .03)], 'gold', S2, sy=.86, power=3.2, n=36)
    for sx in (-1, 1): plate([(sx * .24, 1.60), (sx * .37, 1.52), (sx * .39, 1.24), (sx * .30, 1.16), (sx * .27, 1.24)], -.385, .06, 'stone2', S2, curve=lambda x, z: -.375 + abs(x) * .18, bevel=.012); [ball((sx * x, -.385 + x * .18, z), .015, 'gold2', S2, n=8) for x, z in ((.33, 1.50), (.35, 1.30), (.28, 1.57))]
    # 얼굴 시계 · 전조등
    lathe([(.255, 0), (.275, .02), (.275, .10), (.25, .14)], 'gold', S2, n=30, M4=look((0, -.32, 1.385), (0, -1, .22)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); clock((0, -.465, 1.415), .225, (0, -1, .22), S2, hm=(-.05, -.62), t=.05); [ball(look((0, -.44, 1.41), (0, -1, .22)) @ V3(.262 * math.sin(a), -.01, .262 * math.cos(a)), .016, 'gold2', S2, n=8) for a in [math.pi * i / 5 for i in range(10)]]
    lathe([(.05, 0), (.055, .03), (.03, .07), (.001, .08)], 'gold', S2, (0, -.40, 1.63), n=14)
    for sx in (-1, 1): c = V3(sx * .245, -.40, 1.20); cuff(c + V3(0, .08, 0), c - V3(0, .045, 0), .080, .088, 'gold', S2, t=.02); ball(c - V3(0, .03, 0), .070, 'eye', S2, n=14, s=(1, .55, 1)); [tube([c + V3(-.07 if i else 0, -.075, 0 if i else -.07), c + V3(.07 if i else 0, -.075, 0 if i else .07)], [.007, .007], 'gold2', S2, n=5) for i in (0, 1)]
    # 굴뚝 머리
    lathe([(.17, 1.60), (.18, 1.62), (.18, 1.68), (.15, 1.70), (.145, 1.74), (.185, 1.88), (.20, 1.885), (.215, 1.905), (.205, 1.94), (.15, 1.965), (.09, 1.97), (.085, 2.0), (.001, 2.0)], 'dark', H, n=26, mats=['gold', 'gold', 'gold', 'stoned', 'stone', 'gold', 'red', 'red', 'red', 'red2', 'gold', 'gold']); [ball((.182 * math.sin(a), -.182 * math.cos(a), 1.65), .014, 'gold2', H, n=8) for a in [math.pi * i / 5 for i in range(10)]]
    # 배장기 (붉은 살)
    cw = lambda x, z: -.33 - (1.10 - z) * .75 + abs(x) * .40; plate([(-.33, 1.115), (.33, 1.115), (.34, 1.065), (-.34, 1.065)], 0, .05, 'gold', HIP, curve=lambda x, z: cw(x, z) - .02, bevel=.010); plate([(-.33, 1.09), (.33, 1.09), (.40, .90), (0, .80), (-.40, .90)], 0, .02, 'black', HIP, curve=lambda x, z: cw(x, z) + .025, bevel=0)
    for i in range(9): x = (i - 4) / 4; tube([(x * .27, cw(x * .27, 1.07) - .005, 1.07), (x * .355, cw(x * .355, .885 - .075 * (1 - abs(x))) - .005, .885 - .075 * (1 - abs(x)))], [.022, .028], 'red', HIP, n=6)
    plate([(-.415, .925), (0, .825), (.415, .925), (.405, .865), (0, .760), (-.405, .865)], 0, .05, 'gold', HIP, curve=lambda x, z: cw(x, z) - .02, bevel=.010); [ball((x, cw(x, .86) - .03, .895 - (.40 - abs(x)) * .24), .014, 'gold2', HIP, n=8) for x in (-.33, -.17, 0, .17, .33)]
    lathe([(.30, .99), (.31, 1.0), (.31, 1.05), (.30, 1.06)], 'gold', HIP, sy=.82, power=2.6, n=28); t2 = [(1.02, .28, .24, 0), (.80, .38, .33, .03), (.60, .45, .40, .06)]; coat(t2, rag(6, .82, .60), 9, .80, 2 * math.pi - .80, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=70); coat([(z, x * 1.05, y * 1.05, c) for z, x, y, c in t2], zig(6, .88, .78), 6, .75, 2 * math.pi - .75, trim=0, trimw=.01, mat='dark', edge='dark', n=60)
    # 등: 상자 · 핸들 · 통풍구 · 관
    plate([(-.24, 1.56), (.24, 1.56), (.27, 1.20), (-.27, 1.20)], .33, .16, 'stoned', S2, bevel=.02); wheel((0, .52, 1.40), .13, (0, 1, 0), S2, t=.05); plate([(-.15, 1.18), (.15, 1.18), (.15, .98), (-.15, .98)], .27, .10, 'stone2', SP, bevel=.012); [plate([(x - .012, 1.15), (x + .012, 1.15), (x + .012, 1.01), (x - .012, 1.01)], .365, .012, 'black', SP, bevel=0) for x in (-.10, -.05, 0, .05, .10)]
    for sx in (-1, 1): tube([(sx * .20, .30, 1.20), (sx * .23, .47, 1.28), (sx * .23, .48, 1.50), (sx * .20, .33, 1.62)], [.045] * 4, 'stone', S2, n=10); [cuff((sx * .23, .478, z), (sx * .23, .478, z + .05), .062, .062, 'gold', S2, t=.02) for z in (1.28, 1.45)]
    o = arms(A, [.135, .140, .150], (), mat='stoned')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; b, fb = B(side, 'Arm'), B(side, 'ForeArm'); SH = B(side, 'Arm') + '+' + B(side, 'Shoulder')
        W = V3(sx * .56, -.06, 1.53); wheel(W, .25, (sx * .25, -1, .12), SH, t=.12, spokes=8, inner='stone'); gear((sx * .40, .16, 1.72), .15, (0, -1, .1), S2, teeth=9, t=.07, mat='gold'); ball(a + V3(sx * .02, 0, 0), .19, 'stone', SH, n=18); p, q = W + V3(sx * .02, -.12, -.02), e + V3(sx * .03, -.19, .10); tube([p, q], [.036, .036], 'gold', b, n=8); [lathe([(.052, -.03), (.056, -.02), (.056, .03)], 'gold', b, n=14, M4=look(z_, (sx * .2, -1, .1)) @ Matrix.Rotation(math.pi / 2, 4, 'X')) for z_ in (p, q)]
        cuff(e + d * -.20, e + d * .10, .165, .185, 'stone2', fb, 0, t=.04); tube([e, w], [.165, .185], 'stone', fb, n=12); cuff(e + d * .12, e + d * .42, .205, .212, 'gold', fb, 12, t=.045); cuff(e + d * .82, e + d * 1.02, .195, .200, 'gold', fb, 0, t=.04)
        u = d.normalized(); H_ = w + u * .10; s_ = V3(0, 1, 0) - u * u.y; s_.normalize(); n_ = u.cross(s_) * (1 if u.cross(s_).x * sx > 0 else -1); X = Matrix((s_, n_, u)).transposed().to_4x4(); X.translation = H_       # 각진 돌주먹: 손등 판 + 두 마디 손가락 넷
        def box(cx, cy, cz, hx, hy, hz, mat): plate([(cx - hx, cz - hz), (cx + hx, cz - hz), (cx + hx, cz + hz), (cx - hx, cz + hz)], cy - hy, 2 * hy, mat, fb, M4=X, bevel=.022)
        box(0, .02, .07, .165, .125, .12, 'stone'); [box(-.126 + i * .084, .02, .235, .038, .120, .055, 'stone2') for i in range(4)]; [box(-.126 + i * .084, -.115, .190, .038, .045, .095, 'stone2') for i in range(4)]; box(-.155, -.13, .06, .05, .06, .075, 'stone2')
    pants(J, .13, .13, .15, 'stoned')
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; g = V3(f.x, f.y, .16); d2 = g - k; l = B(side, 'Leg'); plate([(-.09, .16), (.09, .16), (.075, -.12), (-.075, -.12)], -.16, .10, 'stone2', B(side, 'UpLeg'), M4=look((h + k) / 2, (0, -1, 0)), bevel=.015); lathe([(.085, -.05), (.095, -.04), (.095, .04), (.08, .05)], 'gold', l, n=20, M4=look(k + V3(0, -.17, .02), (sx * .1, -1, .1)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); ball(k + V3(0, -.215, .025), .04, 'gold2', l, n=12)
        cuff(k + d2 * .02, k + d2 * .20, .185, .195, 'gold', l, 10, t=.04); tube([k + d2 * .15, g + V3(0, 0, .02)], [.165, .215], 'stone', l, n=10); cuff(k + d2 * .72, k + d2 * .92, .220, .230, 'stone2', l, 10, t=.045); gear(k + d2 * .25 + V3(-sx * .17, .06, 0), .15, (sx * .9, .2, 0), l, teeth=9, t=.06); slab(f.x, f.y - .06, side, .20, .50, .16, 'stone', 'gold', .055)
        for x in (-.10, 0, .10): plate([(-.022, 0), (.022, 0), (.022, .14), (-.022, .14)], -.02, .03, 'gold', B(side, 'Foot'), M4=Matrix.Translation((f.x + x, f.y - .27, .145)) @ Matrix.Rotation(1.05, 4, 'X'), bevel=.006)


def station():
    J = dict(Left=((.11, 0, .91), (.19, 0, .50), (.27, 0, 0)), Right=((-.11, 0, .91), (-.18, 0, .50), (-.25, 0, 0))); A = dict(Left=((.23, .04, 1.33), (.38, .03, 1.11), (.52, 0, 1.0)), Right=((-.23, .04, 1.33), (-.38, .02, 1.11), (-.53, -.11, .89)))
    # 얼굴 · 제모
    ball((0, .0, 1.60), .150, 'black', H, n=20, s=(1, .95, 1.12)); fc = lambda x, z: -.145 * math.sqrt(max(.05, 1 - (x / .155) ** 2)) - .012; C2.patch(fc, [(1.60, -.125, .125), (1.55, -.135, .135), (1.49, -.095, .095), (1.44, -.05, .05)], 'skin', off=.010); plate([(-.018, 1.60), (.018, 1.60), (.026, 1.52), (0, 1.505), (-.026, 1.52)], -.195, .05, 'skin', H, bevel=.010)
    for sx in (-1, 1): C2.moon(lambda x, z: fc(x, z) - .012, sx, .070, 1.622, .112, .062, .28)
    T = C2.cap(1.725, .175, .265, .25, c=(0, .01, 0), tilt=.12, band=.055, mat='cloth', visor=.065, droop=.012); gear(T @ V3(0, -.225, .125), .075, T.to_3x3() @ V3(0, -1, .30), H, teeth=9, t=.035); torus((0, 0, .235), .262, .016, 'gold', H, axis='Z', n=30, m=6, sz=.92, M4=T); [tube([T @ V3((.18 + .08 * t) * math.sin(a), -(.18 + .08 * t) * math.cos(a) * .92, .06 + .17 * t) for t in (0, .5, 1)], [.010] * 3, 'gold', H, n=6) for a in (1.2, -1.2, 2.4, -2.4)]
    # 호루라기 · 옷깃 · 넥타이
    tube([(.0, -.185, 1.475), (-.02, -.235, 1.465)], [.018, .022], 'gold', H, n=8); ball((-.03, -.245, 1.445), .032, 'gold', H, n=10, s=(1, .7, 1)); chain([(-.03, -.25, 1.42), (-.09, -.26, 1.34), (-.04, -.24, 1.27)], .013, S2, 'gold')
    lathe([(.11, .82), (.145, .90), (.14, 1.0), (.20, 1.20), (.21, 1.32), (.12, 1.41)], 'cloth', None, sy=.80, n=26)
    def col(u, v): a = .42 + (2 * math.pi - .84) * u; r = .12 + .10 * v; return (r * math.sin(a) * 1.05, .02 - r * math.cos(a) * .95, 1.36 + .15 * v - .05 * v * abs(math.sin(a)) ** 4 * 0)
    sheet(col, lin(0, 1, 25), [0, .4, .84, .88, 1], .022, lambda u, v: 'gold' if v > .86 or u < .03 or u > .97 else 'cloth', S2, inner='red2'); plate([(-.035, 1.42), (.035, 1.42), (.075, 1.24), (.02, 1.20), (0, 1.15), (-.03, 1.205), (-.075, 1.235)], 0, .04, 'red', S2, curve=lambda x, z: -.205 - .02 * math.cos(x * 30), bevel=.010)
    bf = lambda x, z: -.168 * math.sqrt(max(.1, 1 - (x / .25) ** 2)) - .012 + .10 * max(0, 1.05 - z)
    for sx in (-1, 1): plate([(sx * .06, 1.40), (sx * .16, 1.37), (sx * .20, 1.24), (sx * .15, 1.20), (sx * .16, 1.13), (sx * .05, .98), (sx * .07, 1.16)], 0, .022, 'skin', S2, curve=lambda x, z: bf(x, z) - .012, bevel=.005); tube([V3(sx * x, bf(sx * x, z) - .016, z) for x, z in ((.16, 1.37), (.205, 1.24), (.155, 1.205), (.165, 1.13), (.05, .98))], [.010] * 5, 'gold', S2, n=6, sub=1)
    for z in (1.10, 1.03): ball((0, bf(0, z) - .008, z), .017, 'gold', S1, n=8)
    clock((.11, -.215, 1.12), .068, (.2, -1, .2), S1, t=.03); lathe([(.014, 0), (.018, .025), (.001, .03)], 'gold', S1, (.11, -.21, 1.195), n=8); chain([(.17, -.17, 1.10), (.13, -.20, .985), (.0, -.215, .955), (-.12, -.195, 1.0), (-.14, -.18, 1.10)], .017, S1, 'gold'); gear((-.15, -.175, 1.03), .055, (-.3, -1, .1), S1, t=.035); gear((.085, -.20, 1.255), .040, (.2, -1, .1), S2, t=.03)
    belt(.93, .155, .13, .045, 'gold')
    # 긴 코트 자락: 톱니 금단 + 연보라 끝 + 붉은 안감
    t2 = [(.95, .145, .12, 0), (.78, .26, .23, .02), (.55, .38, .34, .05), (.20, .54, .48, .10)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], rag(7, .50, .30, .5), 11, .5, 2 * math.pi - .5, trim=0, trimw=.01, mat='red', edge='red', inner='red2', n=80); hh = zig(7, .56, .30, .0); coat(t2, hh, 12, .28, 2 * math.pi - .28, trim=0, trimw=.055, mat='cloth', edge='gold', inner='red2', n=90); band(t2, lambda a: hh(a) + .13, lambda a: hh(a) - .004, 'skin', 1.045, a0=.34, a1=2 * math.pi - .34)
    def cog(a): q = (a * 9 / math.pi) % 1; return hh(a) + .155 + (.035 if q < .5 else 0)
    band(t2, lambda a: cog(a) + .035, lambda a: hh(a) + .125, 'gold', 1.055, a0=.34, a1=2 * math.pi - .34, n=140)
    for sx in (-1, 1): plate([(sx * .015, .93), (sx * .105, .93), (sx * .15, .62), (sx * .10, .46), (sx * .02, .60)], 0, .022, 'cloth', HIP, curve=lambda x, z: -.135 - (.93 - z) * .42 + abs(x) * .15, bevel=.006); plate([(sx * .025, .60), (sx * .145, .63), (sx * .10, .465)], 0, .015, 'skin', HIP, curve=lambda x, z: -.150 - (.93 - z) * .42 + abs(x) * .15, bevel=.004); [ball((sx * .055, -.150 - (.93 - z) * .42, z), .016, 'gold', HIP, n=8) for z in (.86, .77, .68)]
    o = arms(A, [.085, .084, .078], (), mat='cloth')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; epaulet(a + V3(sx * .035, 0, .085), sx, side, w=.135, l=.12); cuff(a + f * .55, a + f * .85, .100, .118, 'skin', B(side, 'Arm'), t=.03); cuff(e + d * .02, e + d * .30, .102, .106, 'gold', B(side, 'ForeArm'), t=.022); cuff(e + d * .55, e + d * .95, .108, .130, 'gold', B(side, 'ForeArm'), 6, t=.03)
    w, d = o['Left']; hand(w + d * .02, d, .085, 'glove', 'Left', palm=(.8, .3, .1), thumb=-1, spread=.3, bend=.5); w, d = o['Right']; c = w + d * .085 * 1.95; grip(c, STAFF_AXIS, d, .085, 'Right', bone=FIST('Right')); print('STAFF', tuple(round(x, 4) for x in c))
    legs(J, .080, .26, .12, .34, boot_top=.18, foot=.14, plain=True, mat='dark')
    for sx, side in SIDES: h, k, f = [Vector(q) for q in J[side]]; g = V3(f.x, f.y - .02, .18); d2 = g - k; [cuff(k + d2 * t, k + d2 * (t + .13), .092, .094, 'gold', B(side, 'Leg'), t=.02) for t in (.05, .62)]; gear(k + d2 * .55 + V3(0, -.105, 0), .062, (sx * .1, -1, 0), B(side, 'Leg'), t=.035); toe(f.x, f.y - .02, .12, .34, .14, side, 'skin'); cuff(g + V3(0, 0, -.03), g + V3(0, 0, .03), .100, .110, 'skin', B(side, 'Foot'), t=.022)
    key((0, .17, 1.26), (.18, .85, .48), .115, .30, roll=.35)


STAFF_AXIS = (-.30, -.34, .56)


def staff():
    """신호봉: 원점 = 쥔 자리, 위(+Z) = 등이 달린 쪽, 등의 앞 = -Y. 쥔 자리는 station()의 오른 주먹"""
    b = 'Staff'; tube([(0, 0, -.42), (0, 0, .62)], [.024, .024], 'dark', b, n=12); [cuff((0, 0, z), (0, 0, z + l), r, r, 'gold', b, t=.02) for z, l, r in ((-.42, .05, .036), (-.18, .03, .034), (.14, .03, .034), (.34, .03, .032), (.56, .06, .044))]; ball((0, 0, -.45), .040, 'gold', b, n=12)
    plate([(-.075, .62), (.075, .62), (.075, .94), (-.075, .94)], -.065, .13, 'dark', b, bevel=.016); [lathe([(.10, z), (.105, z + .008), (.105, z + .026), (.10, z + .034)], 'gold', b, sy=.88, power=4, n=24) for z in (.60, .765, .93)]
    for s in (-1, 1):
        for z, m in ((.86, 'lampR'), (.70, 'green')): ball((0, s * .072, z), .052, m, b, n=16, s=(1, .5, 1)); torus((0, s * .070, z), .056, .010, 'gold2', b, n=18, m=5)
        for z in (.70, .86): gear((s * .098, 0, z), .055, (s, 0, 0), b, t=.03)
    lathe([(.07, .965), (.05, 1.0), (.018, 1.02), (.030, 1.045), (.001, 1.12)], 'gold', b, n=12)


# ---------- 3장 ----------
def magician():
    J = dict(Left=((.12, 0, .95), (.17, .02, .54), (.20, 0, 0)), Right=((-.12, 0, .95), (-.165, .02, .54), (-.20, 0, 0))); A = dict(Left=((.20, -.03, 1.29), (.30, -.03, 1.12), (.42, -.07, 1.0)), Right=((-.20, -.03, 1.29), (-.30, -.03, 1.12), (-.42, -.07, 1.0)))
    # 갸름한 흰 가면 얼굴
    ball((0, .0, 1.52), .115, 'dark', H, n=20, s=(1, 1, 1.15)); Fx = lambda x, z: -.125 * math.sqrt(max(.05, 1 - (x / .150) ** 2)) - .012 - .10 * max(0, 1.49 - z) * max(0, 1 - abs(x) / .07)
    sheet(lambda u, v: (lambda w, z: (w * (2 * u - 1), Fx(w * (2 * u - 1), z), z))(interp([(-1.63, .115), (-1.55, .120), (-1.48, .100), (-1.42, .055), (-1.375, .010)], -(1.63 - .255 * v))[0], 1.63 - .255 * v), lin(0, 1, 17), lin(0, 1, 10), .018, lambda u, v: 'skin', H, inner='dark', angle=28)
    for sx in (-1, 1): plate([(sx * .022, 1.530), (sx * .092, 1.548), (sx * .090, 1.500), (sx * .030, 1.494)], 0, .015, 'eye', H, curve=lambda x, z: Fx(x, z) - .010, bevel=.003); tube([V3(sx * x, Fx(sx * x, z) - .014, z) for x, z in ((.012, 1.530), (.05, 1.544), (.105, 1.558))], [.007, .010, .006], 'dark', H, n=6, sub=1); plate([(sx * .105, 1.62), (sx * .135, 1.62), (sx * .125, 1.44), (sx * .100, 1.46)], 0, .05, 'gold', H, curve=lambda x, z: -.06 + abs(x) * .3, bevel=.006)
    # 실크해트
    T = Matrix.Translation((0, .0, 1.60)) @ Matrix.Rotation(-.05, 4, 'X'); brim = lambda u, v: T @ V3((.135 + .155 * v) * math.sin(u) * 1.06, -(.135 + .135 * v) * math.cos(u), .055 * v ** 1.6 * abs(math.sin(u)) ** 2.5 - .012 * v * (1 - abs(math.sin(u)))); U = [2 * math.pi * i / 40 for i in range(40)]
    sheet(brim, U, [0, .4, .84], .022, lambda u, v: 'dark', H, closed=True, inner='cloth_in'); sheet(lambda u, v: brim(u, .82 + .20 * v), U, [0, .5, 1], .030, lambda u, v: 'gold', H, closed=True, inner='gold', angle=60)
    lathe([(.140, -.01), (.142, 0), (.142, .075), (.140, .08), (.150, .20), (.178, .355), (.186, .36), (.190, .385), (.184, .398), (.15, .388), (.001, .375)], 'dark', H, n=30, M4=T, mats=['red', 'red', 'red', 'cloth', 'dark', 'gold', 'gold', 'gold', 'gold', 'dark']); buckle(0, .040, .052, .046, -.165, H, M4=T)
    # 높은 깃
    def col(u, v): a = .50 + (2 * math.pi - 1.0) * u; r = .105 + .135 * v; return (r * math.sin(a) * 1.15, .02 - r * math.cos(a) * .95, 1.33 + .15 * v)
    sheet(col, lin(0, 1, 27), [0, .4, .82, .86, 1], .018, lambda u, v: 'gold' if v > .84 or u < .035 or u > .965 else 'cloth', S2, inner='dark')
    # 몸: 금 조끼 + 루비 + 단추
    lathe([(.10, .90), (.125, .98), (.12, 1.04), (.17, 1.20), (.185, 1.29), (.10, 1.37)], 'cloth', None, sy=.80, n=26); bf = lambda x, z: -.150 * math.sqrt(max(.1, 1 - (x / .21) ** 2)) - .008 + .10 * max(0, 1.10 - z)
    plate([(-.035, 1.02), (.035, 1.02), (.030, 1.32), (-.030, 1.32)], 0, .02, 'dark', S1, curve=lambda x, z: bf(x, z) - .004, bevel=.003)
    for sx in (-1, 1): plate([(sx * .038, 1.03), (sx * .075, 1.03), (sx * .13, 1.18), (sx * .175, 1.31), (sx * .10, 1.27), (sx * .038, 1.29)], 0, .024, 'gold', S1, curve=lambda x, z: bf(x, z) - .010, bevel=.006); tube([V3(sx * (.095 + r * math.cos(q)), bf(.095, 1.21) - .026, 1.21 + r * math.sin(q)) for q, r in [(k * .55, .034 - .0028 * k) for k in range(11)]], [.007] * 11, 'gold2', S1, n=5, sub=1)
    for z in (1.10, 1.165, 1.23): ball((0, bf(0, z) - .012, z), .021, 'gold', S1, n=10)
    M = look((0, -.185, 1.315), (0, -1, .25)); lathe([(.062, -.01), (.066, 0), (.060, .02), (.048, .024)], 'gold', S2, n=22, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X')); ball(M @ V3(0, -.022, 0), .046, 'gem', S2, n=16, s=(1, .6, 1))
    belt(1.0, .140, .115, .045, 'dark', bk=False); buckle(0, 1.0, .055, .042, -.150, SP, t=.03); plate([(-.03, .98), (.03, .98), (.03, 1.02), (-.03, 1.02)], -.135, .02, 'gem', SP, bevel=0)
    # 연미복 자락 · 망토
    t2 = [(1.0, .125, .10, 0), (.86, .22, .18, .01), (.70, .30, .25, .03)]; coat(t2, lambda a: .80 - .13 * max(0, math.sin(min(abs(a), abs(2 * math.pi - a)) - .15)) ** 2 * 1.4, 8, .22, 2 * math.pi - .22, trim=.12, trimw=.07, mat='cloth2', edge='gold', inner='red2', n=60)
    def cape(u, v): a = 1.10 + (2 * math.pi - 2.2) * u; r = .20 + .48 * v ** 1.15; k = abs(2 * u - 1); return (r * math.sin(a) * 1.12, .05 - r * math.cos(a) * .80 + .035 * math.cos(u * 25) * v, 1.35 - (1.02 + .10 * k ** 6 - .10 * abs(math.sin(u * math.pi * 3))) * v)
    us = lin(0, 1, 61); sheet(cape, us, [0, .2, .4, .6, .8, .92], .022, lambda u, v: 'gold' if u < .03 or u > .97 or abs(u - .20) < .012 or abs(u - .80) < .012 else 'cloth', S2, inner='red'); sheet(lambda u, v: cape(u, .91 + .09 * v), us, [0, .5, 1], .028, lambda u, v: 'gold', S2, inner='red2')
    o = arms(A, [.075, .074, .070], (), mat='cloth2')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; d = w - e; ball(a + V3(sx * .035, 0, .065), .095, 'gold', B(side, 'Arm'), n=18, s=(1.15, 1.1, .62)); epaulet(a + V3(sx * .045, 0, .060), sx, side, w=.115, l=.10, dep=.115); cuff(e + d * .35, e + d * .58, .094, .098, 'gold', B(side, 'ForeArm'), t=.022); cuff(e + d * .58, e + d * .98, .098, .112, 'white', B(side, 'ForeArm'), t=.03); q, dd = o[side]; hand(q + dd * .02, dd, .078, 'glove', side, palm=(sx * .8, .3, .1), thumb=-1 if sx > 0 else 1, spread=.45, bend=.35)
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; tube([h, k, V3(f.x, f.y, .14)], [.090, .076, .072], 'dark', '~leg', n=14); d1 = k - h; cuff(h + d1 * .80, h + d1 * .98, .086, .084, 'gold', B(side, 'UpLeg'), t=.016); lathe([(.074, .12), (.088, .125), (.080, .20), (.070, .24)], 'dark', B(side, 'Leg'), (f.x, f.y, 0), n=16); boot(f.x, .11, .15, .085, .34, mat='boot', side=side, cuff=None, y0=.0, toe=.85); toe(f.x, -.02, .080, .34, .085, side, 'gold'); plate([(-.07, 0), (.07, 0), (0, .075)], -.02, .02, 'gold', B(side, 'Foot'), M4=Matrix.Translation((f.x, -.075, .105)) @ Matrix.Rotation(.8, 4, 'X'), bevel=.004)
    key((0, .17, 1.20), (.18, .85, .50), .100, .30, roll=.35)


# ---------- 4장 ----------
def slit_pauldron(c, sx, side, s, X, Y, Z, slits=4, tilt=.42, red=True):
    """둥근 견갑 + 못 박은 테 + 검은 홈 + 붉은 천"""
    b = B(side, 'Arm') + '+' + B(side, 'Shoulder'); M = Matrix.Translation(c) @ Matrix.Rotation(sx * tilt, 4, 'Y') @ Matrix.Scale(s, 4); dome = lambda a, h, o=0: M @ V3((X + o) * math.cos(h) * math.cos(a), (Y + o) * math.cos(h) * math.sin(a), (Z + o) * math.sin(h) - .02); A_ = [2 * math.pi * i / 36 for i in range(36)]
    sheet(lambda a, v: dome(a, v), A_, [-.12, .10, .28, .50, .75, 1.0, 1.25, 1.45, math.pi / 2 - .001], .02, lambda a, v: 'metal', b, closed=True, inner='black', angle=60); sheet(lambda a, v: dome(a, -.16 + .36 * v, .012 + .016 * math.sin(math.pi * min(1, max(0, v)))), A_, [0, .12, .5, .88, 1], .018, lambda a, v: 'metal', b, closed=True, inner='metal2', angle=40)
    for q in lin(0, 2 * math.pi * 11 / 12, 12): ball(dome(q, .02, .034), .018, 'gold2', b, n=8)
    for i in range(slits):
        a = -math.pi / 2 + (i - (slits - 1) / 2) * .40; sheet(lambda u, v, a=a: dome(a + (u - .5) * .17, .36 + .42 * v, .010), [0, .5, 1], [0, .33, .66, 1], .012, lambda u, v: 'black', b, inner='black'); sheet(lambda u, v, a=a: dome(a + math.pi + (u - .5) * .17, .36 + .42 * v, .010), [0, .5, 1], [0, .33, .66, 1], .012, lambda u, v: 'black', b, inner='black')
    lathe([(.86, -.13), (.96, -.125), (.98, -.05), (.90, -.03)], 'cloth2', B(side, 'Arm'), n=28, M4=M @ Matrix.Diagonal((X * .94, Y * .94, 1, 1)))
    if red:
        r = lambda u, v: M @ V3(X * .86 * math.cos(u) * (1 + .10 * v), Y * .86 * math.sin(u) * (1 + .10 * v), -.08 - v * (.16 + .10 * abs(((u * 6 / math.pi) % 2) - 1))); sheet(r, [2 * math.pi * i / 48 for i in range(48)], [0, .4, .8, 1], .014, lambda u, v: 'red', B(side, 'Arm'), closed=True, inner='red2')
    return dome


def steel_legs(J, r, sx_w, top=.24):
    legs(J, r, .34, sx_w, sx_w * 2.15, boot_top=top, foot=.17, plain=True, mat='dark')
    for sx, side in SIDES:
        k, f = Vector(J[side][1]), Vector(J[side][2]); b = B(side, 'Leg'); g = V3(f.x, f.y - .02, .24); lathe([(r * .95, .22), (r * 1.18, .24), (r * 1.16, .38), (r * 1.0, .48)], 'cloth2', b, (f.x - sx * .01, f.y - .01, 0), n=20); M = look((k.x, k.y - r * 1.02, k.z), (sx * .12, -1, .1)); kc = lambda x, z: -.035 + 2.6 * x * x + 1.2 * z * z; plate([(0, .155), (.075, .13), (.135, .06), (.125, -.06), (.06, -.115), (0, -.14), (-.06, -.115), (-.125, -.06), (-.135, .06), (-.075, .13)], 0, .035, 'metal', b, M4=M, curve=kc, bevel=.010); plate([(0, .095), (.075, .05), (.065, -.045), (0, -.085), (-.065, -.045), (-.075, .05)], 0, .012, 'cloth2', b, M4=M, curve=lambda x, z: kc(x, z) - .010, bevel=.004); [ball(M @ V3(q * .100, -.030, .0), .016, 'gold2', b, n=8) for q in (-1, 1)]
        cuff(g - V3(0, 0, .04), g + V3(0, 0, .05), sx_w * .86, sx_w * .92, 'metal', B(side, 'Foot'), 0, t=.03); toe(f.x, f.y - .02, sx_w, sx_w * 2.15, .17, side); [ball((f.x + sx_w * .72 * math.sin(q), f.y - .02 - sx_w * 1.12 - sx_w * .62 * math.cos(q), .085), .018, 'gold2', B(side, 'Foot'), n=8) for q in (-.9, -.3, .3, .9)]


def executioner():
    J = dict(Left=((.13, 0, 1.0), (.19, -.03, .60), (.27, -.03, 0)), Right=((-.13, 0, 1.0), (-.20, -.03, .60), (-.28, -.03, 0))); A = dict(Left=((.27, .01, 1.38), (.37, -.04, 1.15), (.46, -.06, .92)), Right=((-.28, .01, 1.37), (-.39, -.04, 1.15), (-.48, -.07, .93)))
    # 투구 + 시계 얼굴
    lathe([(.17, 1.47), (.19, 1.48), (.195, 1.60), (.185, 1.72)], 'cloth2', H, (0, .02, 0), sy=.95, n=26); F = look((0, -.175, 1.61), (0, -1, .20)); lathe([(.165, -.03), (.170, 0), (.155, .02)], 'black', H, n=30, M4=F @ Matrix.Rotation(math.pi / 2, 4, 'X')); lathe([(.150, -.02), (.150, .030)], 'white', H, n=30, M4=F @ Matrix.Rotation(math.pi / 2, 4, 'X')); torus((0, -.01, 0), .160, .020, 'metal', H, n=30, m=7, M4=F)
    for i in range(12): a = math.pi * i / 6; u = V3(math.sin(a), 0, math.cos(a)); tube([F @ (u * .138 + V3(0, -.036, 0)), F @ (u * (.108 if i % 3 == 0 else .120) + V3(0, -.036, 0))], [.007, .007], 'black', H, n=5)
    for sx in (-1, 1):
        plate([(sx * .012, -.002), (sx * .100, .040), (sx * .098, -.015), (sx * .062, -.045), (sx * .025, -.032)], -.042, .02, 'eye', H, M4=F, bevel=.004); plate([(sx * .006, .004), (sx * .112, .062), (sx * .110, .040), (sx * .010, -.010)], -.052, .02, 'black', H, M4=F, bevel=.003); ball(F @ V3(sx * .062, -.052, -.010), .010, 'white', H, n=6)
        lathe([(.062, -.02), (.066, 0), (.050, .02), (.030, .03)], 'metal', H, n=16, M4=look((sx * .195, .02, 1.60), (sx, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    ball((0, -.034 * 0, 0), .014, 'black', H, n=8, M4=F @ Matrix.Translation((0, -.045, 0)))
    dm = lambda a, h, o=0: V3((.200 + o) * math.cos(h) * math.sin(a), .02 - (.200 + o) * math.cos(h) * math.cos(a), 1.69 + (.150 + o) * math.sin(h)); sheet(lambda a, h: dm(a, h), [2 * math.pi * i / 32 for i in range(32)], [0, .3, .6, .9, 1.2, 1.45, math.pi / 2 - .001], .02, lambda a, h: 'cloth2', H, closed=True, inner='black', angle=60)
    [sheet(lambda u, v, a=a: dm(a + (u - .5) * .20, .36 + .44 * v, .008), [0, .5, 1], [0, .5, 1], .012, lambda u, v: 'black', H, inner='black') for a in lin(-1.05, 1.05, 6)]; sheet(lambda a, v: dm(a, -.05 + .30 * v, .010 + .018 * math.sin(math.pi * min(1, max(0, v)))), [2 * math.pi * i / 32 for i in range(32)], [0, .5, 1], .02, lambda a, v: 'metal', H, closed=True, inner='metal2', angle=40)
    lathe([(.05, 1.82), (.06, 1.83), (.045, 1.87)], 'metal', H, (0, .03, 0), n=14); plume((0, .03, 1.84), (-.35, .75, 0), .34, 0); plume((0, .0, 1.84), (.55, -.05, 0), .26, 0, white=False)
    # 몸통: 갈빗살 창 안의 시계추
    lathe([(.17, 1.03), (.19, 1.10), (.20, 1.20), (.27, 1.34), (.26, 1.42), (.14, 1.50)], 'black', None, sy=.78, power=2.3, n=30); bf = lambda x, z: -.215 * math.sqrt(max(.08, 1 - (x / .31) ** 2)) - .012 + .30 * max(0, 1.30 - z) * .4; lathe([(.17, 1.45), (.21, 1.46), (.205, 1.50), (.17, 1.505)], 'metal', S2, sy=.90, n=24)
    for sx in (-1, 1):
        plate([(sx * .02, 1.46), (sx * .20, 1.46), (sx * .27, 1.38), (sx * .22, 1.16), (sx * .15, 1.10), (sx * .17, 1.26), (sx * .11, 1.37), (sx * .02, 1.39)], 0, .03, 'metal', S2, curve=bf, bevel=.008); plate([(sx * .19, 1.36), (sx * .24, 1.36), (sx * .205, 1.17), (sx * .17, 1.14)], 0, .012, 'cloth2', S2, curve=lambda x, z: bf(x, z) - .012, bevel=.004); [ball((sx * x, bf(x, z) - .012, z), .015, 'gold2', S2, n=8) for x, z in ((.23, 1.40), (.10, 1.425), (.165, 1.13))]
        for z in (1.33, 1.27, 1.21, 1.15): tube([(sx * .015, bf(0, z) + .015, z), (sx * .08, bf(.08, z) + .01, z + .012), (sx * .15, bf(.15, z) + .015, z + .03)], [.012, .014, .012], 'cloth', S2, n=6)
        ball((sx * .185, bf(.185, 1.475) + .01, 1.475), .042, 'metal', S2, n=12)
    tube([(0, bf(0, 1.4) - .02, 1.42), (0, bf(0, 1.2) - .035, 1.22)], [.014, .014], 'metal', S2, n=8); ball((0, bf(0, 1.17) - .045, 1.165), .062, 'metal', S2, n=18, s=(1, .75, 1))
    belt(1.06, .205, .17, .07, bone=HIP, bk=False); plate([(-.15, 1.10), (.15, 1.10), (.12, 1.04), (0, .985), (-.12, 1.04)], 0, .03, 'metal', HIP, curve=lambda x, z: -.195 + abs(x) * .3, bevel=.008); ball((0, -.215, 1.05), .024, 'gold2', HIP, n=10)
    # 치마판 · 붉은 천
    t2 = [(1.05, .18, .155, 0), (.90, .28, .24, .01), (.72, .35, .30, .02)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], lambda a: .74, 7, trim=.10, mat='dark', hem_mat='metal2', edge='metal2', n=50)
    for a, w, L in ((.62, .115, .24), (-.62, .115, .24), (1.45, .12, .25), (-1.45, .12, .25), (2.35, .12, .26), (-2.35, .12, .26), (math.pi, .11, .27)):
        M = Matrix.Rotation(a, 4, 'Z'); g = lambda x, z, k=0: -.195 - (1.05 - z) * .48 + abs(x) * .3 - k; pl = [(-w * .72, 1.055), (w * .72, 1.055), (w, 1.05 - L), (-w, 1.05 - L)]; plate(pl, 0, .028, 'metal', HIP, M4=M, curve=lambda x, z: g(x, z), bevel=.008); c_ = 1.05 - L * .5; plate([(x * .72, c_ + (z - c_) * .60) for x, z in pl], 0, .014, 'cloth', HIP, M4=M, curve=lambda x, z: g(x, z, .010), bevel=.003); [ball(M @ V3(s * w * .72, g(w * .72, 1.05 - L * .88) - .008, 1.05 - L * .88), .014, 'gold2', HIP, n=8) for s in (-1, 1)]
    for sx in (-1, 1): plate([(sx * .015, 1.03), (sx * .095, 1.03), (sx * .115, .72), (sx * .070, .68), (sx * .02, .74)], 0, .022, 'red', HIP, curve=lambda x, z: -.205 - (1.05 - z) * .40, bevel=.006)
    for sx in (-1, 1): sheet(lambda u, v: (sx * (.07 + .20 * u + .06 * v * u), .20 + .10 * v + .03 * math.sin(u * 7) * v, 1.46 - (.62 - .10 * abs(((u * 5) % 2) - 1)) * v), lin(0, 1, 13), lin(0, 1, 8), .018, lambda u, v: 'red', S2, inner='red2'); tube([(sx * .10, -.17, 1.47), (sx * .20, -.08, 1.53), (sx * .24, .08, 1.52), (sx * .16, .20, 1.46)], [.035, .055, .055, .035], 'red', S2, n=9, flat=.7, up=(0, 0, 1))
    dark = arms(A, [.105, .110, .100], (), mat='dark')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; slit_pauldron((sx * .325, .01, 1.375), sx, side, 1, .185, .185, .165, slits=0, red=False); cuff(a + f * .60, a + f * .92, .125, .130, 'metal', B(side, 'Arm'), 8, t=.03); cuff(e + d * .18, e + d * .30, .118, .118, 'cloth2', B(side, 'ForeArm'), t=.02); cuff(e + d * .56, e + d * .96, .122, .138, 'metal', B(side, 'ForeArm'), 8, t=.03)
        c = w + d.normalized() * .19; hood_blade(c, None, None, 1, 1, FIST(side), side=sx); grip(c + V3(-sx * .015, 0, 0), (0, 0, 1), d if d.x * sx > .05 else (sx * .5, 0, -.8), .100, side, bone=FIST(side))
    steel_legs(J, .115, .165); wkey((0, .22, 1.36), None, .115, .22)


def hour():
    J = dict(Left=((.17, -.01, .88), (.22, -.03, .51), (.27, 0, 0)), Right=((-.17, -.01, .88), (-.22, -.03, .51), (-.27, 0, 0))); A = dict(Left=((.33, 0, 1.30), (.42, -.02, 1.12), (.49, -.09, .94)), Right=((-.33, 0, 1.30), (-.42, -.02, 1.12), (-.48, -.09, .94)))
    # 고깔 투구 · 후광
    ball((0, -.01, 1.52), .150, 'black', H, n=20, s=(1, .98, 1.05)); lathe([(.150, 1.40), (.185, 1.41), (.180, 1.50)], 'dark', H, n=8, sy=.98); fc = lambda x, z: -.158 * math.sqrt(max(.06, 1 - (x / .165) ** 2)) - .010
    for sx in (-1, 1): plate([(sx * .018, 1.548), (sx * .125, 1.580), (sx * .125, 1.535), (sx * .030, 1.510)], 0, .02, 'eye', H, curve=lambda x, z: fc(x, z) - .012, bevel=.004); plate([(sx * .040, 1.485), (sx * .175, 1.52), (sx * .165, 1.38), (sx * .060, 1.38)], 0, .04, 'cloth', H, curve=lambda x, z: fc(x, z) - .012, bevel=.010); [plate([(sx * (.08 + .035 * i), 1.465), (sx * (.092 + .035 * i), 1.468), (sx * (.088 + .035 * i), 1.41), (sx * (.076 + .035 * i), 1.41)], 0, .012, 'black', H, curve=lambda x, z: fc(x, z) - .024, bevel=0) for i in range(2)]
    lathe([(.175, 1.580), (.195, 1.59), (.195, 1.645), (.175, 1.655), (.165, 1.66), (.001, 2.0)], 'metal', H, n=8, mats=['metal2', 'metal', 'metal2', 'cloth2', 'metal'], angle=20); [ball((.196 * math.sin(a), -.196 * math.cos(a), 1.617), .015, 'gold2', H, n=8) for a in lin(-1.4, 1.4, 6)]; gem([(0, .20), (.035, .02), (0, -.06), (-.035, .02)], 0, .03, 'metal', H, M4=look((0, -.175, 1.68), (0, -1, .40)))
    halo((0, .20, 1.66), .275, .03, S2, wide=.062); tube([(0, .20, 1.33), (0, .20, 1.42)], [.05, .05], 'metal2', S2, n=8)
    # 두꺼운 몸통
    lathe([(.23, .90), (.26, .98), (.27, 1.08), (.33, 1.22), (.33, 1.32), (.24, 1.41), (.14, 1.44)], 'cloth', None, sy=.76, power=2.4, n=32); lathe([(.16, 1.39), (.24, 1.40), (.23, 1.45), (.16, 1.46)], 'metal', S2, sy=.92, n=10); bf = lambda x, z: -.250 * math.sqrt(max(.06, 1 - (x / .37) ** 2)) - .012 + .26 * max(0, 1.20 - z) * .4
    plate([(-.20, 1.42), (.20, 1.42), (.29, 1.33), (.27, 1.24), (.14, 1.31), (0, 1.25), (-.14, 1.31), (-.27, 1.24), (-.29, 1.33)], 0, .035, 'metal', S2, curve=bf, bevel=.010); lathe([(.048, -.01), (.052, 0), (.035, .02), (.015, .025)], 'metal2', S2, n=16, M4=look((0, bf(0, 1.34) - .015, 1.345), (0, -1, .1)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for sx in (-1, 1): plate([(sx * .02, 1.22), (sx * .11, 1.27), (sx * .25, 1.20), (sx * .20, 1.02), (sx * .02, 1.0)], 0, .02, 'cloth2', S2, curve=lambda x, z: bf(x, z) + .008, bevel=.006)
    plate([(-.025, 1.27), (.025, 1.27), (.025, 1.05), (-.025, 1.05)], 0, .03, 'metal', S2, curve=lambda x, z: bf(x, z) - .006, bevel=.006); plate([(-.035, 1.36), (.035, 1.36), (.03, .98), (-.03, .98)], .235, .03, 'metal', S2, bevel=.006); plate([(-.26, 1.40), (.26, 1.40), (.12, 1.28), (0, 1.24), (-.12, 1.28)], .238, .03, 'metal', S2, bevel=.008)
    belt(.94, .285, .225, .085, bone=HIP, bk=False); [ball((sx * .20, -.175, .94), .020, 'gold2', HIP, n=10) for sx in (-1, 1)]
    clock((0, -.285, .985), .150, (0, -1, .15), SP, hm=(0, 0), t=.07); torus((0, -.275, .98), .162, .026, 'metal', SP, n=30, m=8)
    # 겹친 치마판
    t2 = [(.93, .25, .20, 0), (.76, .34, .28, .01), (.52, .42, .35, .02)]; coat([(z, x * .95, y * .95, c) for z, x, y, c in t2], lambda a: .56, 8, trim=.02, mat='dark', edge='dark', n=50)
    for k, (z0, L, w, o_) in enumerate(((.78, .26, .150, 0), (.93, .22, .130, .012))):
        for a in (.62, -.62, 1.4, -1.4, 2.2, -2.2) + ((math.pi,) if k else ()):
            M = Matrix.Rotation(a, 4, 'Z'); g = lambda x, z, q=0: -.250 - (.93 - z) * .30 + abs(x) * .3 - q - o_ * 1.5; pl = [(-w * .74, z0), (w * .74, z0), (w, z0 - L * .74), (0, z0 - L), (-w, z0 - L * .74)]; plate(pl, 0, .03, 'metal', HIP, M4=M, curve=lambda x, z: g(x, z), bevel=.008); c_ = z0 - L * .44; plate([(x * .72, c_ + (z - c_) * .58) for x, z in pl], 0, .014, 'cloth', HIP, M4=M, curve=lambda x, z: g(x, z, .010), bevel=.003); ball(M @ V3(0, g(0, z0 - L * .86) - .008, z0 - L * .86), .014, 'gold2', HIP, n=8)
    g = lambda x, z: -.275 - (.93 - z) * .28 + abs(x) * .3; pl = [(-.085, .90), (.085, .90), (.125, .60), (0, .46), (-.125, .60)]; plate(pl, 0, .03, 'metal', HIP, curve=g, bevel=.008); plate([(x * .72, .68 + (z - .68) * .82) for x, z in pl], 0, .016, 'cloth', HIP, curve=lambda x, z: g(x, z) - .012, bevel=.004); gem(diamond(0, .63, .032, .060), g(0, .63) - .022, .02, 'white', HIP)
    o = arms(A, [.115, .125, .115], (), mat='dark')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; d = w - e; slit_pauldron((sx * .405, .01, 1.325), sx, side, 1, .255, .235, .205, slits=4, tilt=.40); cuff(e + d * -.12, e + d * .22, .145, .150, 'metal', B(side, 'ForeArm'), 8, t=.035); cuff(e + d * .52, e + d * .98, .138, .155, 'metal', B(side, 'ForeArm'), 8, t=.035)
    fists(o, .120, ('Left',), 'cloth2'); wgrip((-.52, -.14, .79), (0, -.65, .76), (-.07, -.07, -.30), .120, 'Right', 'cloth2'); steel_legs(J, .125, .185)


def minute():
    J = dict(Left=((.09, 0, 1.06), (.145, 0, .61), (.21, .02, 0)), Right=((-.09, 0, 1.06), (-.145, 0, .61), (-.21, .02, 0))); A = dict(Left=((.15, .05, 1.38), (.24, .03, 1.19), (.35, -.01, 1.02)), Right=((-.15, .05, 1.38), (-.24, .03, 1.19), (-.35, -.01, 1.02)))
    # 바늘 투구 · 초승달 뿔
    ball((0, .02, 1.565), .100, 'black', H, n=18, s=(1, 1.05, 1.15)); Fz = lambda x, z: -.105 + abs(x) * .95 + max(0, z - 1.62) * .55
    for sx in (-1, 1):
        P = lambda x, z, o=0: V3(sx * x, Fz(x, z) - o, z); V = [P(0, 1.70), P(.10, 1.68), P(.115, 1.60), P(.050, 1.545), P(0, 1.50), P(0, 1.60, .015), V3(sx * .125, .10, 1.69), V3(sx * .115, .11, 1.56), V3(0, .15, 1.70), V3(0, .15, 1.55)]; fs = [(0, 1, 5), (1, 2, 5), (5, 2, 3), (5, 3, 4), (1, 6, 7, 2), (0, 8, 6, 1), (6, 8, 9, 7)]; add(V, fs if sx > 0 else [f[::-1] for f in fs], ['metal', 'metal', 'cloth2', 'black', 'metal', 'metal', 'cloth2'], H, smooth=False)
        plate([(sx * .016, 1.590), (sx * .090, 1.635), (sx * .092, 1.608), (sx * .040, 1.572)], 0, .02, 'eye', H, curve=lambda x, z: Fz(abs(x), z) - .022, bevel=.002); tube([(sx * .07, .02, 1.675), (sx * .15, .01, 1.665), (sx * .185, .0, 1.72), (sx * .150, -.005, 1.785)], [.030, .034, .024, .003], 'metal', H, n=8, sub=3, flat=.7, up=(0, 1, 0))
    lathe([(.105, 1.665), (.115, 1.68), (.075, 1.72), (.030, 1.80), (.001, 2.0)], 'metal', H, (0, .025, 0), n=8, mats=['metal2', 'metal', 'metal', 'metal'], angle=15)
    # 톱니 목깃 · 목도리 · 망토 두 갈래
    gear((0, .04, 1.455), .185, (0, -.25, 1), S2, teeth=12, t=.055, mat='metal'); wrap(1.495, .105, sy=.95, drop=.03, h=.040)
    for sx in (-1, 1): sheet(lambda u, v: (sx * (.14 + .10 * u + (.24 - .06 * u) * v + .05 * math.sin(v * 3)), .10 + .10 * v + .06 * u + .03 * math.sin(v * 5), 1.40 - (.52 + .16 * u - .18 * max(0, 1 - abs(u - .45) * 4) * (v > .9)) * v + .10 * u), lin(0, 1, 9), lin(0, 1, 12), .016, lambda u, v: 'red', S2, inner='red2')
    # 몸
    lathe([(.085, 1.10), (.09, 1.17), (.135, 1.29), (.15, 1.37), (.08, 1.45)], 'cloth', None, sy=.80, n=24); bf = lambda x, z: -.118 * math.sqrt(max(.08, 1 - (x / .175) ** 2)) - .010 + .05 * max(0, 1.3 - z) + .02
    for sx in (-1, 1): plate([(sx * .045, 1.39), (sx * .13, 1.37), (sx * .125, 1.33), (sx * .055, 1.28), (sx * .115, 1.20), (sx * .085, 1.19), (sx * .015, 1.26), (sx * .06, 1.32)], 0, .02, 'metal', S2, curve=lambda x, z: bf(x, z) - .008, bevel=.005)
    gem(diamond(0, 1.315, .030, .048), bf(0, 1.31) - .012, .024, 'red', S2); plate([(-.12, 1.40), (.12, 1.40), (.02, 1.22), (-.02, 1.22)], .125, .02, 'metal', S2, bevel=.005); lathe([(.088, 1.13), (.100, 1.135), (.100, 1.175), (.088, 1.18)], 'metal', SP, sy=.85, n=8)
    for a, w, L, m in ((0, .055, .20, 'metal'), (.75, .065, .19, 'metal'), (-.75, .065, .19, 'metal'), (1.6, .065, .19, 'cloth2'), (-1.6, .065, .19, 'cloth2'), (2.4, .065, .20, 'metal'), (-2.4, .065, .20, 'metal'), (math.pi, .06, .22, 'metal')): M = Matrix.Rotation(a, 4, 'Z'); g = lambda x, z: -.088 - (1.14 - z) * .52 + abs(x) * .35; plate([(-w * .55, 1.145), (w * .55, 1.145), (w, 1.14 - L * .5), (0, 1.14 - L), (-w, 1.14 - L * .5)], 0, .02, m, HIP, M4=M, curve=g, bevel=.005)
    gem(diamond(0, 1.05, .022, .038), -.142, .018, 'red', HIP)
    o = arms(A, [.058, .058, .054], (), mat='cloth')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; b = B(side, 'Arm') + '+' + B(side, 'Shoulder'); M = look(a + V3(sx * .055, -.01, .025), (sx * .8, -.5, .5)); ball(a + V3(sx * .02, 0, .02), .088, 'cloth2', b, n=14, s=(1.1, 1.05, .85)); gem([(0, .085), (.095, .03), (.105, -.045), (0, -.075), (-.105, -.045), (-.095, .03)], -.03, .045, 'metal', b, M4=M, back=.8)
        cuff(a + f * .55, a + f * .70, .068, .070, 'metal', B(side, 'Arm'), t=.016); cuff(e + d * .0, e + d * .20, .074, .072, 'metal', B(side, 'ForeArm'), t=.018); tube([e + d * .2, e + d * .7], [.066, .064], 'cloth2', B(side, 'ForeArm'), n=10); cuff(e + d * .66, e + d * .98, .070, .086, 'metal', B(side, 'ForeArm'), t=.022)
    fists(o, .074, ('Left',), 'cloth2'); wgrip((-.40, -.03, .94), (0, -.42, .91), (-.11, -.04, -.20), .074, 'Right', 'cloth2')
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; tube([h, k, V3(f.x, f.y, .12)], [.085, .058, .050], 'cloth', '~leg', n=14); u, l, ft = B(side, 'UpLeg'), B(side, 'Leg'), B(side, 'Foot'); d1 = k - h; plate([(-.040, .13), (.040, .13), (.030, -.12), (-.030, -.12)], 0, .02, 'metal', u, M4=look(h + d1 * .48 + V3(sx * .01, -.078, 0), (sx * .2, -1, 0)), bevel=.008); M = look(k + V3(0, -.065, .0), (sx * .1, -1, .05)); gem([(0, .11), (.062, .02), (0, -.09), (-.062, .02)], -.02, .05, 'metal', l, M4=M, back=1)
        g = V3(f.x, f.y, .12); d2 = g - k; q = [k + d2 * t for t in (.14, .34, .62, .95)]; tube(q, [.058, .082, .076, .056], 'metal', l, n=8, sub=2); plate([(-.022, .10), (.022, .10), (.012, -.14), (-.012, -.14)], 0, .012, 'cloth2', l, M4=look(k + d2 * .50 + V3(0, -.088, 0), (0, -1, 0)), bevel=.003); M = look(g + V3(0, -.062, .035), (0, -1, .1)); gem([(0, .075), (.055, -.01), (0, -.05), (-.055, -.01)], -.01, .03, 'metal', ft, M4=M, back=1)
        for y0, y1, w0, w1, z0, z1, m in ((.07, -.05, .058, .066, .13, .12, 'cloth2'), (-.05, -.24, .070, .020, .105, .030, 'metal')): V = [V3(f.x + s * w_, f.y + y, z_) for y, w_, z_t in ((y0, w0, z0), (y1, w1, z1)) for s, z_ in ((-1, .02), (-1, z_t * .7), (0, z_t), (1, z_t * .7), (1, .02))]; add(V, [(i, i + 1, i + 6, i + 5) for i in range(4)] + [(4, 0, 5, 9), (0, 1, 2, 3, 4), (9, 8, 7, 6, 5)], m, ft, smooth=False, bevel=.006)
        plate([(-.066, .09), (.066, .09), (.078, -.05), (.030, -.25), (-.030, -.25), (-.078, -.05)], -.024, .024, 'cloth', ft, M4=Matrix.Translation((f.x, f.y, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X'), bevel=.004)


# ---------- 5장 ----------
def lord():
    J = dict(Left=((.14, 0, 1.02), (.20, -.01, .58), (.26, -.01, 0)), Right=((-.14, 0, 1.02), (-.20, -.01, .58), (-.26, -.01, 0))); A = dict(Left=((.27, .0, 1.34), (.38, .01, 1.16), (.49, -.04, 1.0)), Right=((-.27, .0, 1.34), (-.38, .01, 1.16), (-.49, -.04, 1.0)))
    # 두건 + 시계 해골 얼굴
    n0 = len(parts); hf = cowl([(0, 1.86), (-.12, 1.74), (-.20, 1.60), (-.24, 1.47), (-.13, 1.39), (.13, 1.39), (.24, 1.47), (.20, 1.60), (.12, 1.74)], [(0, 1.79), (-.09, 1.71), (-.155, 1.59), (-.150, 1.49), (-.08, 1.43), (.08, 1.43), (.150, 1.49), (.155, 1.59), (.09, 1.71)], (0, 1.585), .24, rimv=(.0, .10), mats=('cloth', 'cloth', 'gold'), face=False, br=-.215, top=.03); ball((0, .03, 1.58), .165, 'black', H, n=18)
    F = look((0, -.160, 1.575), (0, -1, .15)); lathe([(.125, -.02), (.130, 0), (.112, .025), (.001, .040)], 'cream', H, n=30, M4=F @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for i in range(12): a = math.pi * i / 6; u = V3(math.sin(a), 0, math.cos(a)); tube([F @ (u * .118 + V3(0, -.030, 0)), F @ (u * (.082 if i % 3 == 0 else .096) + V3(0, -.034, 0))], [.007, .006], 'black', H, n=5)
    for sx in (-1, 1): plate([(sx * .014, -.012), (sx * .085, .030), (sx * .088, -.008), (sx * .050, -.034)], -.052, .02, 'black', H, M4=F, bevel=.002); plate([(sx * .024, -.010), (sx * .078, .020), (sx * .080, -.004), (sx * .048, -.026)], -.062, .02, 'eye', H, M4=F, bevel=.002)
    plate([(-.012, -.042), (0, -.020), (.012, -.042)], -.050, .012, 'black', H, M4=F, bevel=0); plate([(-.006, .02), (.006, .02), (.009, .085), (0, .108), (-.009, .085)], -.050, .012, 'black', H, M4=F, bevel=0); [plate([(x - .004, -.060), (x + .004, -.060), (x + .004, -.086), (x - .004, -.086)], -.046, .010, 'black', H, M4=F, bevel=0) for x in (-.028, -.010, .010, .028)]
    rays((0, .02, 1.76), H, (((0, .05, 1), .30), ((-.62, .05, .80), .27), ((.62, .05, .80), .27), ((-.95, .05, .30), .25), ((.95, .05, .30), .25)), .016)
    halo((0, .27, 1.57), .400, .024, S2, 'gold', ticks=12); [star_on(look((.40 * math.sin(a), .25, 1.57 + .40 * math.cos(a)), (0, -1, 0)), .070, .028, 'gold', S2, 4, .03) for a in (0, math.pi / 2, -math.pi / 2)]
    # 갈비뼈 · 모래시계
    lathe([(.105, 1.03), (.11, 1.12), (.16, 1.26), (.17, 1.35), (.09, 1.42)], 'black', None, sy=.80, n=22)
    for i, z in enumerate((1.33, 1.275, 1.22, 1.165)):
        for sx in (-1, 1): tube([(sx * .035, -.150 + i * .008, z - .012), (sx * .10, -.150 + i * .008, z + .008), (sx * (.158 - i * .010), -.070, z + .025), (sx * (.165 - i * .010), .03, z + .035)], [.012, .017, .016, .010], 'metal', S2, n=7, sub=2)
    gz = 1.225; [lathe([(.056, z - .014), (.064, z - .010), (.064, z + .010), (.056, z + .014)], 'gold', S1, (0, -.195, 0), n=16) for z in (gz + .105, gz - .105)]; lathe([(.048, -.095), (.048, -.06), (.010, 0), (.048, .06), (.048, .095)], 'glass', S1, (0, -.195, gz), n=16, mats=['glass2', 'glass', 'glass', 'glass']); [tube([(.055 * math.sin(a), -.195 - .055 * math.cos(a), gz - .10), (.055 * math.sin(a), -.195 - .055 * math.cos(a), gz + .10)], [.008, .008], 'gold', S1, n=6) for a in (.8, 2.4, 3.9, 5.5)]
    [gear((x, y, z), r, (x, -1, .2), S2, teeth=9, t=.035) for x, y, z, r in ((0, -.215, 1.39), (-.135, -.20, 1.385, ), (.135, -.20, 1.385)) for r in (.055,)] if 0 else [gear(p, .058, (p[0], -1, .25), S2, teeth=9, t=.035) for p in ((0, -.225, 1.40), (-.135, -.205, 1.39), (.135, -.205, 1.39))]
    chain([(-.155, -.215, 1.35), (-.14, -.23, 1.18), (0, -.24, 1.07), (.14, -.23, 1.18), (.155, -.215, 1.35)], .018, S2, 'gold')
    # 어깨 깃털 망토 두 겹 + 긴 밤하늘 망토
    cp = [(1.45, .15, .14, .02), (1.40, .27, .22, .02), (1.28, .43, .31, .03), (1.10, .54, .38, .05)]; O = (.42, 2 * math.pi - .42)
    for k, (hh, s) in enumerate(((rag(8, 1.20, 1.03, .5), 1.0), (rag(7, 1.33, 1.21), 1.06))): tt = [(z, x * s, y * s, c) for z, x, y, c in cp]; coat(tt, hh, 9, *O, trim=0, trimw=.05, mat='cloth', edge='gold', inner='cloth_in', n=80, bone=S2); band(tt, lambda a: hh(a) + (.040 if k == 0 else .034), lambda a: hh(a) - .004, 'glow' if k == 0 else 'gold', 1.04, a0=O[0] + .06, a1=O[1] - .06, bone=S2)
    ck = [(1.38, .17, .15, .03), (1.10, .30, .25, .07), (.75, .42, .34, .13), (.40, .54, .43, .19), (.04, .66, .52, .25)]; OO = (.95, 2 * math.pi - .95); h0 = rag(9, .40, .06); coat([(z, x * .95, y * .95, c) for z, x, y, c in ck], rag(8, .30, .08, .5), 14, *OO, trim=0, trimw=.01, mat='dark', edge='dark', inner='cloth_in', n=90, bone=None); coat(ck, h0, 14, *OO, trim=0, trimw=.045, mat='cloth', edge='glow', inner='cloth_in', n=100, bone=None); band(ck, lambda a: h0(a) + .045, lambda a: h0(a) - .004, 'glow', 1.035, a0=OO[0] + .05, a1=OO[1] - .05, n=110)
    h1 = rag(7, .92, .62, .3); tt = [(z, x * 1.05, y * 1.05, c) for z, x, y, c in ck]; coat(tt, h1, 11, *OO, trim=0, trimw=.01, mat='cloth2', edge='cloth2', inner='cloth_in', n=90, bone=None); band(tt, lambda a: h1(a) + .038, lambda a: h1(a) - .004, 'gold', 1.035, a0=OO[0] + .03, a1=OO[1] - .03, n=110)
    for a, z in ((1.25, .52), (1.6, .36), (1.95, .55), (2.3, .33), (2.65, .50), (3.0, .36), (3.4, .52), (3.8, .34), (4.2, .52), (4.6, .36), (5.0, .50), (2.1, .22 + .1), (4.0, .42)): p = on_coat(ck, a, z, 1.035); star_on(look(p, (math.sin(a), -math.cos(a), .1)), .032, .008, 'white', None, 4, .010)
    gear((0, .33, 1.27), .075, (0, 1, .1), S2, t=.05); [chain([(sx * .03, .36, 1.24), (sx * .13, .36, 1.17), (sx * .24, .33, 1.27)], .016, S2, 'gold') for sx in (-1, 1)]
    for sx in (-1, 1): [crystal((sx * x, y, z), (sx * .6, 0, -.8), l, .022, S2, 'glow', 4) for x, y, z, l in ((.60, .06, 1.12, .12), (.66, .10, .98, .09))]
    # 앞자락 · 은 갑옷 팔다리
    lathe([(.100, 1.0), (.13, 1.01), (.13, 1.07), (.100, 1.08)], 'metal', HIP, sy=.82, n=10); tab_(0, .085, 1.05, .72, lambda z: -.125 - (1.05 - z) * .30, 'cloth', HIP, 'gold', .12, star_=False); [plate([(sx * .06, 1.06), (sx * .16, 1.04), (sx * .19, .92), (sx * .10, .86)], 0, .022, 'cloth', HIP, curve=lambda x, z: -.120 - (1.05 - z) * .34 + abs(x) * .35, bevel=.005) for sx in (-1, 1)]; [tube([(sx * .055, -.125, 1.055), (sx * .11, -.165, .87)], [.010, .010], 'gold', HIP, n=6) for sx in (-1, 1)]
    o = arms(A, [.058, .062, .058], (), mat='metal2')
    for sx, side in SIDES:
        a, e, w = [Vector(q) for q in A[side]]; f, d = e - a, w - e; tube([a + f * .30, a + f * .60, a + f * .88], [.066, .082, .062], 'metal', B(side, 'Arm'), n=8, sub=2); ball(e, .066, 'metal2', B(side, 'ForeArm'), n=12); tube([e + d * .15, e + d * .45, e + d * .78], [.064, .082, .066], 'metal', B(side, 'ForeArm'), n=8, sub=2); cuff(e + d * .72, e + d * 1.0, .082, .094, 'metal', B(side, 'ForeArm'), t=.022)
    fists(o, .082, ('Left',)); wgrip((-.56, -.06, .97), (.80, .51, .33), (-.11, -.05, -.17), .082, 'Right')
    for sx, side in SIDES:
        h, k, f = [Vector(q) for q in J[side]]; tube([h, k, V3(f.x, f.y, .12)], [.082, .062, .054], 'metal2', '~leg', n=12); d1 = k - h; u, l, ft = B(side, 'UpLeg'), B(side, 'Leg'), B(side, 'Foot'); tube([h + d1 * t for t in (.12, .42, .80)], [.090, .102, .070], 'metal', u, n=8, sub=2); tube([h + d1 * t + V3(0, -.098 + .035 * max(0, t - .4), 0) for t in (.15, .45, .78)], [.009] * 3, 'gold', u, n=6)
        M = look(k + V3(0, -.075, 0), (sx * .1, -1, .05)); gem([(0, .125), (.078, .03), (.055, -.07), (0, -.115), (-.055, -.07), (-.078, .03)], -.02, .055, 'metal', l, M4=M, back=1); gem(diamond(0, .0, .030, .048), -.068, .02, 'metal2', l, M4=M)
        g = V3(f.x, f.y, .12); d2 = g - k; tube([k + d2 * t for t in (.18, .40, .70, .98)], [.062, .088, .078, .062], 'metal', l, n=8, sub=2); tube([k + d2 * t + V3(0, -.086 + .02 * abs(t - .45), 0) for t in (.25, .5, .9)], [.009] * 3, 'gold', l, n=6)
        for y0, y1, w0, w1, z0, z1, m in ((.08, -.04, .065, .075, .16, .15, 'metal'), (-.04, -.14, .080, .070, .135, .095, 'metal'), (-.13, -.27, .074, .016, .090, .025, 'metal2')): V = [V3(f.x + s * w_, f.y + y, z_) for y, w_, z_t in ((y0, w0, z0), (y1, w1, z1)) for s, z_ in ((-1, .0), (-1, z_t * .7), (0, z_t), (1, z_t * .7), (1, .0))]; add(V, [(i, i + 1, i + 6, i + 5) for i in range(4)] + [(4, 0, 5, 9), (0, 1, 2, 3, 4), (9, 8, 7, 6, 5)], m, ft, smooth=False, bevel=.006)


ALL = dict(clock=('Ch1_Boss', clock_giant, P1), hunter=('Ch1_MidBoss', hunter, P1), loco=('Ch2_Boss', loco, P2), station=('Ch2_MidBoss', station, P2), staff=('Ch2_MidBoss_Staff', staff, P2), magician=('Ch3_MidBoss', magician, P3_), executioner=('Ch4_Executioner', executioner, P4), hour=('Ch4_HourHand', hour, P4), minute=('Ch4_MinuteHand', minute, P4), lord=('Ch5_LordOfTime', lord, P5))
GAZE = dict(hunter=(18, .02, 1.42), station=(16, .02, 1.42), magician=(16, 0, 1.40), executioner=(16, .02, 1.48), hour=(12, .02, 1.44), minute=(14, .05, 1.48), lord=(14, .02, 1.42))
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f()
        if k in GAZE: gaze(*GAZE[k])
        out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True); finish(n, f'{out}/{n}_basecolor.png', pal)['raw'] = 1; bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend')
