# 1장 졸개 3종 + 강화형 3종 (2026-12-28). 시안 = Art/concepts/remodel/remodel_ch1_{base,plus}_v1.png (코덱스, 사용자 확인. 강화형 천은 진홍 대신 보라)
#   blender -b --factory-startup -P blender_char_ch1.py -- <bomber|outlaw|brute|..._plus|all> <출력 폴더>
# 좌표 = 원래 모델의 기준 자세 그대로 (키 2, 앞 = -Y, 캐릭터 왼쪽 = +X) → 팔다리 자리가 뼈와 맞음
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_lib import *
from blender_char_ch3 import coat, limb, cuff, diamond
V3 = lambda *a: Vector(a)
H, S2, S1, HIP = 'mixamorig:Head', 'mixamorig:Spine2', 'mixamorig:Spine1', 'mixamorig:Hips'
PAL = dict(cloth='6A4F96', cloth2='4E4080', cloth_in='33264F', dark='3B3760', black='1A1628', gold='E2B040', gold2='B88830', red='B02A4C', red2='7E1E3E', glass='FFB226', glass2='E47A1C', gem='C22A50',
           eye='FFF0A0', leather='2F2946', metal='BDB8E0', metal2='6E6A94', glove='4A4270', boot='363056', sole='221E38', white='F6E6BE', cream='F6E6BE', glow='FFE45A')
PLUS = dict(PAL, cloth='5B3E8E', cloth2='45347A', dark='2E294E', leather='261F3C', boot='2B2547', glove='423A66')
B = lambda s, n: f'mixamorig:{s}{n}'
SIDES = ((1, 'Left'), (-1, 'Right'))


def look(c, d, up=(0, 0, 1)):
    """앞(-Y)이 d를 보는 행렬"""
    y = -Vector(d).normalized(); x = y.cross(Vector(up)); x = x.normalized() if x.length > 1e-3 else Vector((1, 0, 0)); z = x.cross(y); return Matrix.Translation(Vector(c)) @ Matrix((x, y, z)).transposed().to_4x4()
def drip(p, l, r, bone, mat='glass'):
    p = Vector(p); tube([p, p - V3(0, 0, l * .25), p - V3(0, 0, l * .62), p - V3(0, 0, l)], [r * .7, r * .8, r * .55, r * .9], mat, bone, n=8, sub=2)
def spike(p, d, r, l, bone, mat='gold', n=6): lathe([(r, -.01), (r * .55, l * .5), (.002, l)], mat, bone, n=n, M4=Matrix.Translation(Vector(p)) @ Vector(d).to_track_quat('Z', 'Y').to_matrix().to_4x4(), angle=25)
def gear(c, R, d, bone, teeth=8, t=.035, mat='gold', roll=0.0):
    M = look(c, d); q = []
    for i in range(teeth):
        a = roll + 2 * math.pi * i / teeth; w = math.pi / teeth
        for da, r in ((-w * .95, R * .76), (-w * .55, R * .78), (-w * .40, R), (w * .40, R), (w * .55, R * .78)): q.append((r * math.sin(a + da), r * math.cos(a + da)))
    plate(q, -t / 2, t, mat, bone, M4=M, bevel=.005, seg=1); lathe([(R * .42, -t * .8), (R * .42, t * .8)], 'leather', bone, n=12, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X')); lathe([(R * .2, -t), (R * .2, t)], 'gold2', bone, n=8, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X'))
def clock(c, R, d, bone, hm=(-.04, -.55), t=.05):
    """시계판: 테 + 눈금 + 바늘 (11시 59분 쪽)"""
    M = look(c, d); torus((0, 0, 0), R, R * .13, 'gold', bone, n=28, m=8, M4=M); lathe([(R, -t * .5), (R, t * .5)], 'cream', bone, n=28, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    for i in range(12):
        a = math.pi * i / 6; w, l = (.045, .20) if i % 3 == 0 else (.028, .12); u = Vector((math.sin(a), math.cos(a))); v = Vector((u.y, -u.x)); p = [u * R * .84 + v * R * w, u * R * .84 - v * R * w, u * R * (.84 - l) - v * R * w, u * R * (.84 - l) + v * R * w]
        plate([tuple(x) for x in p], -t * .5 - .008, .01, 'black', bone, M4=M, bevel=0)
    for a, l, w in ((hm[0], .42, .055), (hm[1], .62, .042)):
        u = Vector((math.sin(a), math.cos(a))); v = Vector((u.y, -u.x)); plate([tuple(x * R) for x in (u * -.12 + v * w, u * l * .7 + v * w * 1.5, u * l, u * l * .7 - v * w * 1.5, u * -.12 - v * w)], -t * .5 - .02, .012, 'black', bone, M4=M, bevel=0)
    ball((0, -t * .5 - .015, 0), R * .09, 'black', bone, n=10, M4=M)
def spark(c, R, bone, d=(0, -1, .3)):
    q = [((R if i % 2 == 0 else R * .45) * math.sin(math.pi * i / 8), (R if i % 2 == 0 else R * .45) * math.cos(math.pi * i / 8)) for i in range(16)]
    gem(q, 0, R * .3, 'glow', bone, M4=look(c, d), back=1); ball(c, R * .36, 'eye', bone, n=10)
def fuse(pts, r, bone, R): tube(pts, [r] * len(pts), 'leather', bone, n=8); spark(pts[-1], R, bone)
def lava(c, R, bone, paths, r=.012):
    """둥근 면을 따라 가는 용암 금: paths = (경도, 위도) 꺾은선들"""
    for p in paths: tube([Vector(c) + V3(math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)) * R for a, b in p], [r * .5] + [r] * (len(p) - 2) + [r * .5] if len(p) > 2 else [r, r * .6], 'glass', bone, n=5, sub=1)
CR = [[(-.9, .5), (-.45, .25), (-.2, .45), (.15, .1), (.05, -.3), (.35, -.7)], [(.15, .1), (.6, .25), (.95, .0)], [(-.45, .25), (-.7, -.2), (-.45, -.55)], [(2.4, .4), (2.9, .1), (3.5, .3), (3.9, -.2)], [(2.9, .1), (2.8, -.5)]]
def bomb(c, R, bone, hot=False):
    c = Vector(c); ball(c, R, 'black', bone, n=20); lathe([(R * .42, R * .82), (R * .42, R * 1.1), (R * .3, R * 1.14)], 'gold', bone, c, n=14)
    if hot: lava(c, R * 1.0, bone, CR, r=R * .10)
    fuse([c + V3(0, 0, R * 1.1), c + V3(R * .1, 0, R * 1.45), c + V3(R * .45, 0, R * 1.7)], R * .11, bone, R * .5)
def rag(n, a, b, amp): return lambda u: a + amp * abs(((u * n / math.pi) % 2) - 1) + b * math.cos(u)
def scarf(z, r, bone=S2, sy=.92):
    lathe([(r * .75, z - .09), (r * 1.12, z - .07), (r * 1.2, z), (r * 1.05, z + .06), (r * .8, z + .07)], 'red', bone, sy=sy, n=22, mats=['red2', 'red', 'red', 'red'])
def tail(p, d, L, w, bone=S2, wav=.05):
    """스카프 꼬리: 갈라진 끝"""
    p, d = Vector(p), Vector(d).normalized(); s = V3(0, 0, 1); s = (s - d * s.dot(d)).normalized(); o = d.cross(s)
    def f(u, v): k = w * (.35 + .8 * v); end = v * L * (1 - (.22 if .3 < u < .7 and v > .95 else 0)); return p + d * end + s * (u - .5) * k + o * wav * math.sin(v * 5 + u) + s * .06 * math.sin(v * 4)
    sheet(f, [0, .25, .5, .75, 1], [0, .25, .5, .75, .94, 1], .022, lambda u, v: 'red', bone, inner='red2')
def legs(j, r, top, bw, bl, boot_top=.24, foot=.15, bands=(), mat='dark', spk=0, plain=False):
    """j[side] = (골반, 무릎, 발목)"""
    for sx, side in SIDES:
        a, k, f = [Vector(p) for p in j[side]]; f = V3(f.x, f.y - .02, 0); x = f.x
        tube([a, k, V3(x, f.y, boot_top * .9)], [r * 1.2, r * 1.02, r * .86], mat, '~leg', n=14); boot(x, foot, boot_top, bw, bl, side=side, cuff=None, y0=f.y)
        if plain: continue
        lathe([(bw * .74, boot_top - .05), (bw * .92, boot_top - .04), (bw * .92, boot_top + .015), (bw * .74, boot_top + .025)], 'gold' if spk else 'leather', B(side, 'Foot'), (x, f.y, 0), n=16)
        if not spk: buckle(x, foot * .95, bw * .42, bw * .32, f.y - bl * .52, B(side, 'Foot'), t=.03)
        else: spike((x, f.y - bl * .55, foot * .75), (0, -1, .5), bw * .28, bw * .5, B(side, 'Foot'))
        d = (V3(x, f.y, boot_top) - k)
        for t in bands: p = k + d * t; cuff(p - d.normalized() * .03, p + d.normalized() * .03, r * 1.16, r * 1.16, 'gold', B(side, 'Leg'))
def arms(j, r, bands, mat='cloth', spk=0, hr=.085, sleeve=None):
    out = {}
    for sx, side in SIDES:
        a, e, w = [Vector(p) for p in j[side]]; limb([a, e, w], r, mat, None, n=14); d = w - e
        for t, bw in bands:
            p = e + d * t; q = d.normalized() * bw / 2; R = r[1] + (r[2] - r[1]) * t; cuff(p - q, p + q, R * 1.24, R * 1.24, 'gold', B(side, 'ForeArm'))
            for i in range(spk):
                an = 2 * math.pi * (i + .5) / spk; s = d.normalized().cross(V3(0, 1, .01)).normalized(); u = s.cross(d.normalized()); n = s * math.cos(an) + u * math.sin(an); spike(p + n * R * 1.2, n, R * .28, R * .62, B(side, 'ForeArm'))
        out[side] = (w, d.normalized())
    return out
def revolver(c, h, d, s, bone, hot=False):
    """권총: c = 손잡이 가운데, h = 손잡이 위쪽, d = 총구 방향"""
    z = Vector(h).normalized(); y = Vector(d); y = (y - z * y.dot(z)).normalized(); x = y.cross(z); M = Matrix.Translation(Vector(c)) @ Matrix((x, y, z)).transposed().to_4x4() @ Matrix.Scale(s, 4); R = Matrix.Rotation(-math.pi / 2, 4, 'X'); st, tr = ('leather', 'gold') if hot else ('metal', 'metal2')
    tube([M @ V3(0, -.05, -.17), M @ V3(0, -.02, -.06), M @ V3(0, .0, .06)], [.045 * s, .036 * s, .04 * s], 'leather', bone, n=10, flat=.75, up=x)
    plate([(-.07, .05), (.16, .05), (.17, .19), (.06, .21), (-.05, .17), (-.10, .10)], -.032, .064, tr, bone, M4=M @ Matrix.Rotation(math.pi / 2, 4, 'Z'), bevel=.01)
    lathe([(.062, .0), (.07, .012), (.07, .11), (.062, .12)], st, bone, n=12, M4=M @ Matrix.Translation((0, .02, .125)) @ R); [lathe([(.012, -.002), (.012, .122)], 'black', bone, n=6, M4=M @ Matrix.Translation((.066 * math.cos(a), .02, .125 + .066 * math.sin(a))) @ R) for a in (0, 1.05, 2.1, 3.14, 4.2, 5.25)]
    lathe([(.036, .1), (.036, .46), (.046, .465), (.046, .50), (.026, .50), (.022, .42)], st, bone, n=12, M4=M @ Matrix.Translation((0, 0, .15)) @ R, mats=[st, tr, tr, 'black', 'black']); lathe([(.016, .12), (.016, .36)], tr, bone, n=8, M4=M @ Matrix.Translation((0, 0, .10)) @ R)
    torus((0, 0, 0), .045, .010, tr, bone, axis='X', n=14, m=6, M4=M @ Matrix.Translation((0, .10, .015))); plate([(-.02, .49), (.02, .49), (.02, .53)], 0, .012, tr, bone, M4=M @ Matrix.Translation((.006, .9, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Z') if 0 else M @ Matrix.Translation((-.006, -.03, -.30)) @ Matrix.Rotation(math.pi / 2, 4, 'Z'), bevel=0)
    if hot: [lathe([(.05, a), (.05, a + .035)], 'gold', bone, n=12, M4=M @ Matrix.Translation((0, 0, .15)) @ R) for a in (.2, .34)]


def bomber(plus=False):
    g = 'Plus' if plus else ''; hd = V3(.0, 0, 0)
    J = dict(Left=((.11, .05, .76), (.30, .0, .47), (.35, .07, 0)), Right=((-.11, -.02, .76), (-.26, -.13, .45), (-.36, -.05, 0)))
    A = dict(Left=((.19, .08, 1.12), (.38, .06, .92), (.50, -.10, .95)), Right=((-.20, -.05, 1.12), (-.38, -.06, .90), (-.47, -.14, .74)))
    # 모래시계 머리 (위 유리) · 가슴 (아래 유리)
    zc = 1.27
    lathe([(.045, zc), (.062, zc + .03), (.14, zc + .09), (.215, zc + .165), (.24, zc + .25), (.235, zc + .32), (.20, zc + .37)], 'metal', H, n=26, mats=['glass', 'glass', 'glass', 'glass', 'metal', 'metal'])
    lathe([(.04, zc - .025), (.075, zc - .02), (.075, zc + .02), (.04, zc + .025)], 'gold', H, (0, -.02, 0), n=18)
    lathe([(.18, .87), (.235, .90), (.25, .96), (.215, 1.06), (.12, 1.17), (.05, 1.23), (.045, zc)], 'glass', S1, (0, -.04, 0), n=26, mats=['glass2', 'glass', 'glass', 'metal', 'metal', 'metal'])
    if plus:
        for a in (-.5, .55): tube([V3(.236 * math.sin(a + q) * k, -.238 * math.cos(a + q) * k, zc + z) for q, z, k in ((0, .31, .99), (.15, .27, 1), (-.02, .22, 1.0), (.12, .16, .92))], [.006, .011, .012, .008], 'glow', H, n=5, sub=1)
    # 모자
    zb = zc + .36
    if not plus:
        lathe([(.19, zb - .03), (.335, zb - .035), (.345, zb), (.335, zb + .03), (.20, zb + .035)], 'dark', H, n=30, mats=['leather', 'gold', 'dark', 'dark']); lathe([(.195, zb + .02), (.20, zb + .08), (.205, zb + .085), (.205, zb + .10), (.185, zb + .20), (.17, zb + .215), (.001, zb + .22)], 'dark', H, n=26, mats=['red', 'gold', 'dark', 'dark', 'dark', 'dark'])
        for a, l in ((-.95, .16), (-.62, .08), (.75, .13), (1.15, .2), (2.6, .13), (3.6, .17)): drip((.335 * math.sin(a), -.335 * math.cos(a), zb - .02), l, .03, H)
        fz = zb + .22
    else:
        lathe([(.20, zb - .05), (.30, zb - .05), (.32, zb - .03), (.32, zb + .03), (.30, zb + .05), (.20, zb + .05)], 'gold', H, n=28); lathe([(.23, zb + .04), (.24, zb + .10), (.20, zb + .17), (.10, zb + .19), (.10, zb + .23), (.001, zb + .235)], 'dark', H, n=24, mats=['dark', 'dark', 'dark', 'gold', 'gold'])
        for i in range(8): a = 2 * math.pi * (i + .5) / 8; spike((.31 * math.sin(a), -.31 * math.cos(a), zb), (math.sin(a), -math.cos(a), .75), .042, .11, H)
        for a, l in ((-.8, .13), (.35, .07), (.9, .17), (2.7, .14), (3.7, .1)): drip((.31 * math.sin(a), -.31 * math.cos(a), zb - .04), l, .026, H)
        fz = zb + .235
    lathe([(.05, fz - .01), (.05, fz + .02), (.035, fz + .025)], 'gold', H, n=12); fuse([V3(0, 0, fz), V3(.01, 0, fz + .07), V3(.07, 0, fz + .11), V3(.15, 0, fz + .10)], .02, H, .075)
    # 조끼 · 골반
    tab = [(1.22, .15, .13, 0), (1.14, .24, .19, .01), (1.0, .265, .235, .01), (.86, .245, .225, 0)]
    coat(tab, lambda u: .86, 8, .80, 2 * math.pi - .80, trim=.02, trimw=.10, mat='cloth', edge='gold' if plus else 'cloth2', inner='cloth_in', n=34)
    lathe([(.10, .60), (.22, .66), (.25, .76), (.24, .87)], 'dark', HIP, sy=.9, n=22)
    lathe([(.25, .80), (.272, .81), (.272, .89), (.25, .90)], 'leather', HIP, sy=.94, n=24); buckle(0, .845, .07, .055, -.285, HIP)
    def wrap(u, v): a = 1.05 + (2 * math.pi - 2.1) * u; r = .13 + .10 * math.sin(v * math.pi * .55); return (r * math.sin(a) * 1.15, .03 - r * math.cos(a), 1.30 - .15 * v - .05 * abs(2 * u - 1))
    sheet(wrap, lin(0, 1, 26), [0, .25, .5, .75, 1], .05, lambda u, v: 'red', S2, inner='red2')   # 앞이 트인 목도리: 모래시계 허리가 보이게
    tail((-.10, .12, 1.25), (-.85, .30, .35), .50, .20); tail((-.08, .14, 1.22), (-.9, .42, -.15), .46, .20)
    if plus: tail((-.05, .16, 1.2), (-.75, .6, -.5), .42, .22)
    if not plus:   # 허리 다이너마이트
        for a in [(-.72 + i * .26) for i in (0, 1)] + [.46, .72] + [2.0 + i * .33 for i in range(7)]:
            c = V3(.30 * math.sin(a), -.285 * math.cos(a), .77); lathe([(.034, 0), (.036, .008), (.036, .13), (.034, .138)], 'red', HIP, c, n=10); lathe([(.038, .05), (.038, .085)], 'gold', HIP, c, n=10)
    else:
        for a in (-.75, .75, 2.5, 3.8): bomb((.34 * math.sin(a), -.32 * math.cos(a), .72), .085, HIP, True)
        gear((-.20, -.17, 1.13), .085, (-.4, -1, .2), S2); gear((0, .27, 1.03), .10, (0, 1, 0), S2)
        for sx, side in SIDES: lathe([(.02, .10), (.10, .07), (.125, .0), (.12, -.05), (.10, -.05)], 'gold', B(side, 'Arm'), A[side][0], n=14); spike(Vector(A[side][0]) + V3(sx * .06, 0, .06), (sx * .7, 0, .7), .04, .10, B(side, 'Arm'))
    # 앞치마 = 녹아 흐르는 금
    sheet(lambda u, v: ((u - .5) * (.34 - .10 * v), -.255 - .05 * v + .3 * (u - .5) ** 2, .80 - v * (.12 + .10 * abs(math.cos(u * 7)))), lin(0, 1, 9), [0, .4, .8, 1], .03, lambda u, v: 'glass', HIP, inner='glass2')
    drip((.0, -.30, .62), .16, .03, HIP); drip((-.09, -.29, .64), .09, .024, HIP); drip((.1, -.29, .64), .1, .022, HIP)
    legs(J, .10, .3, .15, .29, bands=(.15, .55) if plus else (), spk=plus)
    if not plus:
        for sx, side in SIDES: k = Vector(J[side][1]); lathe([(.115, -.12), (.14, -.10), (.135, .03), (.11, .05)], 'cloth2', B(side, 'Leg'), k + V3(sx * .01, 0, -.02), n=14)
    o = arms(A, [.085, .078, .068], ((.25, .05), (.72, .06)), spk=5 if plus else 0)
    w, d = o['Left']; hand(w + V3(.02, -.02, -.01), (.55, -.6, .1), .09, 'glove', 'Left', palm=(.1, .1, -1), thumb=1, spread=.5, bend=-.55); bomb(w + V3(.105, -.115, .145), .125, B('Left', 'Hand'), plus)
    w, d = o['Right']; hand(w + d * .03, d, .085, 'glove', 'Right', palm=(-.8, .3, .1), thumb=1, spread=.3, bend=.45)


def hat(zb, plus, tilt=.0):
    R = .46 if not plus else .44
    def brim(u, v): r = .17 + (R - .17) * v; q = abs(math.sin(u)); return (r * math.sin(u) * 1.06, -.02 - r * math.cos(u) * .92, zb + .09 * v * v * q ** 2 - .05 * v * v * (1 - q) + tilt * math.sin(u) * v)
    sheet(brim, [2 * math.pi * i / 36 for i in range(36)], [0, .35, .7, .92, 1], .035, lambda u, v: 'gold' if v > .9 else 'cloth2', H, closed=True, inner='cloth_in')
    lathe([(.19, 0), (.195, .02), (.195, .085), (.19, .09), (.175, .20), (.16, .255), (.10, .245), (.001, .21)], 'cloth2', H, (0, -.02, zb), sy=1.0, n=24, mats=['red', 'red', 'red', 'cloth2', 'cloth2', 'cloth2', 'cloth2'])
    for sx in (-1, 1): ball((sx * .085, -.02, zb + .245), .075, 'cloth2', H, n=12, s=(1, 1.35, .75))
    for a, l in ((-1.25, .17), (-.85, .10), (.6, .06), (.95, .15), (1.35, .20), (1.8, .10), (2.7, .13), (3.5, .08), (4.2, .16)): q = abs(math.sin(a)); drip((R * math.sin(a) * 1.04, -.02 - R * math.cos(a) * .90, zb + .09 * q ** 2 - .05 * (1 - q) + tilt * math.sin(a) - .01), l, .028, H)


def outlaw(plus=False):
    J = dict(Left=((.10, 0, .88), (.17, -.06, .53), (.24, .02, 0)), Right=((-.10, 0, .88), (-.18, -.05, .53), (-.24, .01, 0)))
    A = dict(Left=((.17, .0, 1.37), (.31, -.02, 1.15), (.40, -.12, .96)), Right=((-.17, .05, 1.37), (-.29, .08, 1.15), (-.37, -.03, .98)))
    if plus: A['Left'] = ((.17, .0, 1.37), (.31, -.02, 1.14), (.43, -.17, .93))
    # 시계 얼굴
    ball((0, 0, 1.58), .19, 'black' if plus else 'dark', H, n=20, s=(1, .95, 1)); lathe([(.185, -.02), (.195, 0), (.195, .10), (.185, .12)], 'gold2', H, n=26, M4=look((0, -.07, 1.575), (0, -1, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    clock((0, -.20, 1.575), .175, (0, -1, 0), H)
    for sx in (-1, 1): gear((sx * .20, -.02, 1.57), .085, (sx, 0, 0), H, t=.03)
    hat(1.72, plus, .02)
    if not plus: buckle(0, 1.77, .055, .045, -.235, H)
    else:
        gear((0, -.225, 1.785), .085, (0, -1, .1), H); gear((.36, .0, 1.86), .095, (.2, -1, .2), H, t=.04)
        for a in (-1.3, -.7, .75, 2.6, 3.6): spike((.38 * math.sin(a), -.02 - .34 * math.cos(a), 1.75 + .05 * abs(math.sin(a))), (math.sin(a) * .5, -math.cos(a) * .5, 1), .035, .12, H)
    # 목수건
    scarf(1.44, .135); plate([(-.16, 1.44), (.16, 1.44), (.10, 1.36), (0, 1.25), (-.10, 1.36)], 0, .03, 'red', S2, curve=lambda x, z: -.19 - .03 * (1 - abs(x) / .16), bevel=.008)
    if plus: tail((-.08, .12, 1.42), (-.9, .35, .05), .34, .16)
    # 몸 · 코트
    lathe([(.14, .80), (.19, .86), (.185, 1.0), (.215, 1.2), (.21, 1.33), (.12, 1.42)], 'dark', None, sy=.8, n=24)
    if not plus:
        for sx in (-1, 1): plate([(sx * .015, 1.31), (sx * .10, 1.33), (sx * .11, 1.02), (sx * .015, 1.0)], 0, .02, 'metal2', S1, curve=lambda x, z: -.182 + .25 * x * x, bevel=.004)
        for z in (1.08, 1.16, 1.24): ball((0, -.195, z), .018, 'gold', S1, n=8)
    tab = [(1.40, .14, .12, .01), (1.33, .225, .175, .01), (1.18, .235, .185, .0), (1.0, .215, .175, 0), (.85, .27, .23, .01), (.65, .37, .32, .04), (.42, .46, .41, .07)]
    n = 13; zz = lambda u: .47 - .10 * abs(((u * n / math.pi) % 2) - 1) - (.05 if plus else 0)
    coat(tab, zz, 14, .34, 2 * math.pi - .34, trim=.05, trimw=.075, mat='cloth', edge='glass' if plus else 'gold', inner='cloth_in', n=66)
    for i, a in enumerate((.6, 1.35, 2.1, 2.9, 3.6, 4.4, 5.2, 5.75)):
        z = zz(a) + .02; rx, ry, yc = interp([(-t[0], *t[1:]) for t in tab], -z); drip((rx * math.sin(a), yc - ry * math.cos(a), z), (.07, .12, .05, .10)[i % 4], .024, None)
        if plus: tube([V3(*(lambda R_: (R_[0] * 1.015 * math.sin(a + q), R_[2] - R_[1] * 1.015 * math.cos(a + q), z + dz))(interp([(-t[0], *t[1:]) for t in tab], -(z + dz)))) for q, dz in ((0, .01), (.07, .09), (-.03, .16), (.05, .27))], [.028, .02, .014, .004], 'glow', None, n=6, sub=1)
    for sx in (-1, 1): plate([(sx * .06, 1.385), (sx * .15, 1.38), (sx * .185, 1.22), (sx * .12, 1.12)], 0, .025, 'gold' if not plus else 'red', S2, curve=lambda x, z: -.215 + .9 * x * x, bevel=.006)
    lathe([(.225, .93), (.25, .935), (.25, 1.0), (.225, 1.005)], 'leather', 'mixamorig:Spine', sy=.84, n=24)
    if plus:
        gear((0, -.235, .965), .085, (0, -1, 0), 'mixamorig:Spine'); gear((.20, -.13, 1.33), .085, (.5, -1, .3), S2)
        for sx, side in SIDES: lathe([(.02, .10), (.09, .07), (.115, 0), (.11, -.05)], 'gold', B(side, 'Arm'), A[side][0], n=14); spike(Vector(A[side][0]) + V3(sx * .06, 0, .06), (sx * .7, 0, .7), .035, .10, B(side, 'Arm'))
    else: buckle(0, .967, .065, .055, -.235, 'mixamorig:Spine')
    legs(J, .085, .3, .13, .26, boot_top=.27, foot=.14, bands=(.1, .5) if plus else (), spk=plus)
    o = arms(A, [.08, .074, .066], ((.3, .05), (.72, .055)), spk=4 if plus else 0)
    for side in ('Right', 'Left') if plus else ('Right',):
        w, d = o[side]; r = .082; c = w + d * 1.95 * r; h = V3(0, -.55, 1); h = (h - d * h.dot(d)).normalized(); grip(c, h, d, r, side); revolver(c, h, d, 1.15, B(side, 'Hand'), plus); mark('Muzzle' if side == 'Right' else 'MuzzleL', c + (h * .15 + (d - h * d.dot(h)).normalized() * .52) * 1.15, B(side, 'Hand'))
    if not plus: w, d = o['Left']; hand(w + d * .03, d, .082, 'glove', 'Left', palm=(.8, .3, .1), thumb=-1, spread=.3, bend=.4)
    key((.02, .19, 1.22), (.45, .62, .5), .085, .22, roll=.5)


def brute(plus=False):
    if plus:
        J = dict(Left=((.18, 0, .90), (.34, -.08, .50), (.44, -.02, 0)), Right=((-.18, 0, .90), (-.36, -.04, .50), (-.46, .0, 0)))
        A = dict(Left=((.34, .0, 1.45), (.54, -.05, 1.18), (.53, -.24, 1.02)), Right=((-.38, .03, 1.45), (-.56, .02, 1.17), (-.60, -.02, .92))); dz = .06
    else:
        J = dict(Left=((.17, 0, .82), (.35, -.03, .45), (.44, .03, 0)), Right=((-.17, 0, .82), (-.35, -.04, .45), (-.44, .04, 0)))
        A = dict(Left=((.34, .0, 1.36), (.57, .02, 1.13), (.58, -.12, .93)), Right=((-.34, .0, 1.36), (-.56, .02, 1.13), (-.59, -.06, .90))); dz = 0
    Z = lambda z: z + dz
    # 몸통
    lathe([(.18, Z(.72)), (.245, Z(.80)), (.255, Z(.93)), (.35, Z(1.14)), (.395, Z(1.32)), (.32, Z(1.47)), (.15, Z(1.56))], 'dark', None, sy=.76, n=30)
    clock((0, -.325, Z(1.24)), .245, (0, -1, .08), S2, t=.07)
    for x, l in ((-.14, .13), (-.05, .22), (.06, .15), (.15, .09)): drip((x, -.345, Z(1.24) - math.sqrt(.25 ** 2 - x * x)), l, .032, S2)
    # 작은 머리 · 모자
    h = Z(1.56)
    if not plus:
        ball((0, -.08, h), .15, 'black', H, n=16)
        for sx in (-1, 1): eye(sx * .055, h + .0, .038, .02, 0, sx, curve=lambda x, z: -.08 - math.sqrt(max(.001, .152 ** 2 - x * x - (z - h) ** 2)) - .004)
        T = Matrix.Translation((0, -.08, h + .08)) @ Matrix.Rotation(.14, 4, 'Y')
        lathe([(.15, 0), (.25, -.015), (.26, .01), (.25, .03), (.16, .035)], 'cloth2', H, n=26, mats=['cloth_in', 'gold', 'cloth2', 'cloth2'], M4=T); lathe([(.155, .02), (.16, .03), (.16, .085), (.155, .09), (.15, .19), (.12, .22), (.001, .19)], 'cloth2', H, n=22, mats=['red', 'red', 'red', 'cloth2', 'cloth2', 'cloth2'], M4=T); buckle(0, .06, .05, .04, -.185, H, M4=T)
    else:
        ball((0, -.09, h - .02), .16, 'black', H, n=16)
        for sx in (-1, 1): eye(sx * .055, h - .02, .042, .022, 0, sx, curve=lambda x, z: -.09 - math.sqrt(max(.001, .162 ** 2 - x * x - (z - h + .02) ** 2)) - .004)
        lathe([(.165, h - .13), (.19, h - .12), (.19, h - .07), (.165, h - .06)], 'gold', H, (0, -.09, 0), n=22); lathe([(.165, h + .04), (.185, h + .045), (.185, h + .115), (.165, h + .12), (.001, h + .14)], 'gold', H, (0, -.09, 0), n=22, mats=['gold', 'gold', 'gold', 'dark'])
        for i in range(9): a = 2 * math.pi * i / 9; spike((.17 * math.sin(a), -.09 - .17 * math.cos(a), h + .10), (math.sin(a) * .35, -math.cos(a) * .35, 1), .036, .16 if i == 0 else .12, H)
    # 어깨 망토: 어깨를 타고 넘어 주름져 떨어짐. 등은 길고 앞 · 옆은 짧음. 겹 둘(아래 어두운 겹 · 위 밝은 겹), 끝은 깊이가 제각각인 찢김
    top, low, ins = ('cloth', 'cloth2', 'cloth_in') if plus else ('red', 'red2', 'red2')
    def layer(L0, back, R, jag, ph, y0):
        def f(u, v):
            a = .60 + (2 * math.pi - 1.20) * u; bk = max(0, -math.cos(a)) ** 1.3; k = min(1, v / .42); h = max(0, (v - .42) / .58)      # k = 어깨 위로 퍼짐, h = 아래로 떨어짐
            tooth = abs(((u * 9 + ph) % 1) * 2 - 1) ** 1.2 * (.65 + .35 * math.sin(u * 31 + ph * 5)); fold = math.cos(u * 9 * 2 * math.pi + ph * 6.28)
            r = .15 + (R - .15) * math.sin(k * math.pi / 2) ** .9 + .04 * fold * k ** 1.2 * (.5 + h) + .05 * h * bk
            return (r * math.sin(a) * 1.10, y0 - r * math.cos(a) * .74, Z(1.60) - .15 * k ** 2.2 - (L0 + back * bk) * h - jag * tooth * h ** 3 * (1 + .5 * bk))
        return f
    vs = [0, .14, .28, .42, .56, .70, .84, .94, 1]; valley = lambda ph: (lambda u, v: low if v > .13 and math.cos(u * 9 * 2 * math.pi + ph * 6.28) < -.55 else top)
    under = layer(.20, .48, .44, .16, .5, .035); cape = layer(.08, .22, .465, .17, 0, .03)
    sheet(under, lin(0, 1, 73), vs, .022, lambda u, v: 'glass' if plus and v > .95 else low,   # 강화형: 자락 끝이 달아오름
          S2, inner=ins); sheet(cape, lin(0, 1, 73), vs, .026, valley(0), S2, inner=ins)
    lathe([(.17, Z(1.52)), (.25, Z(1.53)), (.26, Z(1.60)), (.20, Z(1.65)), (.16, Z(1.62))], 'red', S2, (0, -.01, 0), sy=.95, n=22)
    for u, l in ((.06, .14), (.18, .09), (.42, .10), (.66, .13), (.84, .08), (.95, .16)): p = cape(u, .97); drip(p, l, .028, S2)
    if plus:
        for sx, side in SIDES:
            for a, e in ((-.6, .5), (.0, .9), (.6, .5)): n = V3(sx * math.cos(a) * .8, math.sin(a), e); p = V3(sx * .43, .0, Z(1.44)) + V3(sx * math.cos(a) * .10, math.sin(a) * .22, .10 * e); spike(p, n, .055, .17, S2)
        gear((-.31, -.33, Z(1.42)), .11, (-.3, -1, .3), S2, t=.045)
        for q in (((-.52, 1.0), (-.44, 1.12), (-.36, 1.05), (-.30, 1.18)),): pass
    # 허리띠 · 찢어진 치마
    lathe([(.255, Z(.80)), (.285, Z(.805)), (.285, Z(.89)), (.255, Z(.895))], 'leather', 'mixamorig:Spine', sy=.84, n=26); buckle(0, Z(.848), .085, .065, -.275, 'mixamorig:Spine', t=.04)
    tab = [(Z(.83), .25, .21, 0), (Z(.70), .31, .255, 0), (Z(.45), .40, .33, .03)]; zz = lambda u: Z(.42) + .12 * abs(((u * 9 / math.pi) % 2) - 1)
    coat(tab, zz, 9, .16, 2 * math.pi - .16, trim=.05, trimw=.06, mat='cloth' if plus else 'cloth2', edge='glass' if plus else 'cloth2', inner='cloth_in', n=54)
    for i, a in enumerate((.5, 1.7, 2.8, 3.9, 5.4)): z = zz(a) + .02; rx, ry, yc = interp([(-t[0], *t[1:]) for t in tab], -z); drip((rx * math.sin(a), yc - ry * math.cos(a), z), (.12, .07, .1)[i % 3], .028, None)
    legs(J, .125, .3, .19, .33, boot_top=.26, foot=.16, bands=(.12, .5) if plus else (.35,), spk=plus)
    # 굵은 팔
    for sx, side in SIDES: ball(A[side][0], .155, 'dark', B(side, 'Arm'), n=16)
    o = arms(A, [.14, .145, .125], ((.18, .055), (.78, .06)), mat='dark', spk=5 if plus else 0)
    if not plus:
        w, d = o['Left']; r = .115; c = w + d * 1.95 * r; h = V3(.10, -.86, -.42).normalized(); grip(c, h, d, r, 'Left'); G = B('Left', 'Hand')
        tube([c - h * .30, c + h * .52], [.034, .034], 'gold2', G, n=10); lathe([(.05, 0), (.05, .06), (.036, .07)], 'gold', G, n=12, M4=Matrix.Translation(c - h * .33) @ h.to_track_quat('Z', 'Y').to_matrix().to_4x4())
        b = c + h * .66; ball(b, .185, 'gold', G, n=22); T = Matrix.Translation(b) @ h.to_track_quat('Z', 'Y').to_matrix().to_4x4(); lathe([(.187, -.03), (.197, -.02), (.197, .02), (.187, .03)], 'gold2', G, n=24, M4=T); lathe([(.07, -.23), (.08, -.17), (.05, -.13)], 'gold2', G, n=14, M4=T)
        w, d = o['Right']; hand(w + d * .03, d, .115, 'glove', 'Right', fist=True, palm=(-.9, .3, 0), thumb=1)
    else:
        for s, q in (('Right', ((-.62, -.17, 1.10), (-.60, -.19, 1.05), (-.64, -.18, 1.0))),): tube([Vector(p) + V3(0, 0, .02) for p in q], [.006, .014, .006], 'glow', B(s, 'ForeArm'), n=5, sub=1)
        w, d = o['Left']; r = .115; c = w + d * 1.95 * r; G = B('Left', 'Hand'); grip(c, (0, -.35, 1), d, r, 'Left')
        for i in range(5): torus((0, 0, 0), .05, .017, 'gold', G, n=14, m=6, sz=1.35, M4=Matrix.Translation(c + V3(0, -.0, .11 - i * .098)) @ Matrix.Rotation(i * math.pi / 2, 4, 'Z'))
        b = c + V3(0, 0, -.56); ball(b, .19, 'black', G, n=22); lava(b, .19, G, CR, r=.019); lathe([(.19, -.03), (.205, -.02), (.205, .02), (.19, .03)], 'gold', G, b, n=24)
        for i in range(8): a = 2 * math.pi * i / 8; spike(b + V3(math.cos(a), math.sin(a), 0) * .2, (math.cos(a), math.sin(a), 0), .04, .11, G)
        for a in (.4, 2.5, 4.6): spike(b + V3(math.cos(a) * .12, math.sin(a) * .12, .145), (math.cos(a), math.sin(a), 1.2), .036, .10, G); spike(b + V3(math.cos(a + 1) * .12, math.sin(a + 1) * .12, -.145), (math.cos(a + 1), math.sin(a + 1), -1.2), .036, .10, G)
        w, d = o['Right']; hand(w + d * .03, d, .12, 'glove', 'Right', fist=True, palm=(-.9, .3, 0), thumb=1)
    key((.10, .30, Z(1.42)), (.35, .28, .80), .10, .34 if not plus else .30, roll=.4)


ALL = {}
for n, f in (('bomber', bomber), ('outlaw', outlaw), ('brute', brute)):
    C = 'Ch1_' + n.capitalize(); ALL[n] = (C, f, PAL); ALL[n + '_plus'] = (C + '_Plus', lambda f=f: f(True), PLUS)
if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    for k in (ALL if a[0] == 'all' else a[0].split(',')):
        n, f, pal = ALL[k]; reset(); f(); out = os.path.abspath(a[1]); os.makedirs(out, exist_ok=True)
        finish(n, f'{out}/{n}_basecolor.png', pal); bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{n}.blend')
