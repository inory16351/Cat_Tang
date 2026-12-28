# 캐릭터 공통 제작 도구 (2026-12-28). 원화 좌표를 그대로 써서 블렌더로 캐릭터를 만든다.
# - 앞 = -Y, 위 = +Z, 그림의 오른쪽 = +X. 키 = 2
# - UV: 모든 캐릭터가 같은 색표 한 장(8x4칸)을 씀. 칸 = 재질, 칸 안 세로 = 위아래 명암 → 색만 바꾸려면 색표만 바꾸면 됨
# - 부품마다 뼈 이름을 달아 두면 finish()가 그 뼈에 100% 묶음. 뼈 이름이 없는 천 · 몸은 원래 모델의 가중치를 옮겨 받음
import bpy, bmesh, math
from mathutils import Vector, Matrix
from mathutils.geometry import tessellate_polygon

SLOTS = ['cloth', 'cloth2', 'cloth_in', 'dark', 'black', 'gold', 'gold2', 'red', 'red2', 'glass', 'glass2', 'gem', 'eye', 'leather', 'skin', 'metal',
         'metal2', 'white', 'cream', 'wood', 'brown', 'brown2', 'glove', 'boot', 'pink', 'green', 'green2', 'paper', 'glow', 'lampR', 'lampY', 'sole']
COLS, ROWS = 8, 4
parts = []


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    parts.clear()


def add(verts, faces, mat, bone=None, bevel=0.0, seg=2, smooth=True, angle=38):
    """mat = 이름 하나 또는 면마다 이름 목록"""
    me = bpy.data.meshes.new('p'); me.from_pydata([tuple(v) for v in verts], [], faces)
    mats = [mat] * len(faces) if isinstance(mat, str) else list(mat)
    for m in SLOTS: me.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
    for p, m in zip(me.polygons, mats): p.material_index = SLOTS.index(m)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel:
        ed = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(35)]
        if ed: bmesh.ops.bevel(bm, geom=ed, offset=bevel, segments=seg, profile=.6, affect='EDGES', clamp_overlap=True, material=-1)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = smooth
    me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(angle)
    o['bone'] = bone or ''; parts.append(o)
    return o


def tf(o, M):
    o.data.transform(M); return o


def gaze(deg, y, z):
    """고개를 deg 도 뒤로 젖힌다 (머리 뼈 조각만, 목 (y, z) 기준). 게임 카메라가 높아 모자 쓴 적은 그대로 두면 얼굴이 안 보인다"""
    M = Matrix.Translation((0, y, z)) @ Matrix.Rotation(-math.radians(deg), 4, 'X') @ Matrix.Translation((0, -y, -z))
    for o in parts:
        if o['bone'] == 'mixamorig:Head': tf(o, M)


def mirror(o):
    """좌우 뒤집은 복사 (뼈 이름 Left ↔ Right)"""
    me = o.data.copy(); me.transform(Matrix.Scale(-1, 4, (1, 0, 0))); me.flip_normals()
    q = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(q)
    b = o['bone']; q['bone'] = b.replace('Left', '#').replace('Right', 'Left').replace('#', 'Right'); parts.append(q); return q


def catmull(pts, n):
    P = [Vector(p) for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for i in range(1, len(P) - 2):
        for k in range(n):
            t = k / n; a, b, c, d = P[i - 1:i + 3]
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-2]]


def tube(pts, rad, mat, bone=None, n=12, sub=3, flat=1.0, caps=True, up=(0, 1, 0), power=2.0, mats=None):
    """길을 따라가는 둥근 관. rad = 점마다 반지름. flat = 납작한 정도(up 방향). mats = 구간별 재질"""
    P = catmull(pts, sub) if len(pts) > 2 else [Vector(p) for p in pts]
    R = [r.x for r in catmull([(r, 0, 0) for r in rad], sub)] if len(pts) > 2 else list(rad)
    if caps:   # 끝을 둥글게
        for end in (0, -1):
            d = (P[0] - P[1] if end == 0 else P[-1] - P[-2]).normalized(); r = R[end]; c = P[end]
            ex = [(c + d * r * .55 * math.sin(a), max(r * math.cos(a), r * .02)) for a in (.5, 1.0, 1.5)]
            if end == 0: P = [e[0] for e in ex[::-1]] + P; R = [e[1] for e in ex[::-1]] + R
            else: P += [e[0] for e in ex]; R += [e[1] for e in ex]
    V, F, M = [], [], []; u = Vector(up)
    for i, p in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); s = t.cross(u)
        if s.length < 1e-3: s = t.cross(Vector((1, 0, .01)))
        s.normalize(); w = s.cross(t).normalized()
        for k in range(n):
            a = 2 * math.pi * k / n; c, q = math.cos(a), math.sin(a)
            e = 2 / power; V.append(p + s * R[i] * math.copysign(abs(c) ** e, c) + w * R[i] * flat * math.copysign(abs(q) ** e, q))
    for i in range(len(P) - 1):
        for k in range(n): F.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k)); M.append(mats(i / (len(P) - 1)) if mats else mat)
    F += [tuple(range(n))[::-1], tuple(range((len(P) - 1) * n, len(P) * n))]; M += [M[0], M[-1]]
    return add(V, F, M, bone)


def lathe(prof, mat, bone=None, c=(0, 0, 0), sx=1, sy=1, n=24, mats=None, power=2.0, M4=None, angle=38):
    """옆모습(반지름, 높이)을 돌려 만든 몸. mats = 구간마다 재질 목록"""
    V, F, M = [], [], []; e = 2 / power
    for r, z in prof:
        for k in range(n):
            a = 2 * math.pi * k / n; x, y = math.cos(a), math.sin(a)
            V.append(Vector((c[0] + sx * r * math.copysign(abs(x) ** e, x), c[1] + sy * r * math.copysign(abs(y) ** e, y), c[2] + z)))
    for i in range(len(prof) - 1):
        for k in range(n): F.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k)); M.append(mats[i] if mats else mat)
    if prof[0][0] > 1e-4: F.append(tuple(range(n))[::-1]); M.append(M[0])
    if prof[-1][0] > 1e-4: F.append(tuple(range((len(prof) - 1) * n, len(prof) * n))); M.append(M[-2] if len(M) > 1 else M[0])
    if M4: V = [M4 @ v for v in V]
    return add(V, F, M, bone, angle=angle)


def ball(c, r, mat, bone=None, n=16, s=(1, 1, 1), M4=None):
    prof = [(max(math.sin(math.pi * i / 10), 1e-5) * r * 1, -math.cos(math.pi * i / 10) * r * s[2]) for i in range(11)]
    return lathe(prof, mat, bone, c, s[0], s[1], n, M4=M4)


def torus(c, R, r, mat, bone=None, axis='Y', n=22, m=8, sx=1, sz=1, M4=None):
    V, F = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        for k in range(m):
            b = 2 * math.pi * k / m; q = R + r * math.cos(b); x, y, z = q * math.cos(a) * sx, r * math.sin(b), q * math.sin(a) * sz
            v = Vector((x, y, z)) if axis == 'Y' else Vector((x, z, y)) if axis == 'Z' else Vector((y, x, z)); V.append(v + Vector(c))
            F.append((i * m + k, ((i + 1) % n) * m + k, ((i + 1) % n) * m + (k + 1) % m, i * m + (k + 1) % m))
    if M4: V = [M4 @ v for v in V]
    return add(V, F, mat, bone)


def plate(poly, y, t, mat, bone=None, bevel=.008, M4=None, curve=None, seg=2):
    """앞에서 본 외곽선 (x, z) → 두께 t 판. curve(x, z) = y 를 주면 몸을 따라 휨"""
    n = len(poly); fy = curve or (lambda x, z: y)
    V = [Vector((x, fy(x, z), z)) for x, z in poly] + [Vector((x, fy(x, z) + t, z)) for x, z in poly]
    tri = tessellate_polygon([[Vector((x, z, 0)) for x, z in poly]])
    F = [tuple(f) for f in tri] + [tuple(i + n for i in f[::-1]) for f in tri] if curve else [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))]
    F += [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]
    if M4: V = [M4 @ v for v in V]
    return add(V, F, mat, bone, bevel=bevel, seg=seg, angle=30)


def star(cx, cz, R, r, k=4, rot=0, sx=1):
    return [(cx + sx * (R if i % 2 == 0 else r) * math.sin(rot + math.pi * i / k), cz + (R if i % 2 == 0 else r) * math.cos(rot + math.pi * i / k)) for i in range(2 * k)]


def gem(poly, y, t, mat, bone=None, M4=None, back=.3):
    """가운데가 솟은 보석 · 별"""
    n = len(poly); cx = sum(p[0] for p in poly) / n; cz = sum(p[1] for p in poly) / n
    V = [Vector((x, y, z)) for x, z in poly] + [Vector((cx, y - t, cz)), Vector((cx, y + t * back, cz))]
    F = [(i, (i + 1) % n, n) for i in range(n)] + [((i + 1) % n, i, n + 1) for i in range(n)]
    if M4: V = [M4 @ v for v in V]
    return add(V, F, mat, bone, smooth=False)


def cut(poly, a, b, gap):
    """다각형을 직선 a→b로 둘로 가름"""
    d = (Vector(b) - Vector(a)).normalized(); nn = Vector((-d.y, d.x)); out = []
    for s in (1, -1):
        f = lambda p: s * (Vector(p) - Vector(a)).dot(nn) - gap / 2
        q = []
        for i, p in enumerate(poly):
            r = poly[(i + 1) % len(poly)]; fp, fr = f(p), f(r)
            if fp >= 0: q.append(p)
            if fp * fr < 0: t = fp / (fp - fr); q.append((p[0] + (r[0] - p[0]) * t, p[1] + (r[1] - p[1]) * t))
        if len(q) > 2: out.append(q)
    return out


def cracked(poly, lines, y, t, bone=None, gap=.012, mat='glass', under='glass2', curve=None, M4=None):
    """금 간 유리: 조각으로 나눠 틈을 냄"""
    ps = [poly]
    for a, b in lines: ps = [r for p in ps for r in cut(p, a, b, gap)]
    if under: plate(poly, y + t * .6, t, under, bone, bevel=0, curve=(lambda x, z: curve(x, z) + t * .6) if curve else None, M4=M4)
    for p in ps: plate(p, y, t, mat, bone, bevel=.004, curve=curve, M4=M4, seg=1)


def sheet(fn, us, vs, thick, matfn, bone=None, closed=False, inner='cloth_in', angle=45, out=None):
    """얇은 천 껍질. fn(u, v) → 점, matfn(u, v) → 재질. 안쪽 면은 inner"""
    nu, nv = len(us), len(vs); G = [[Vector(fn(u, v)) for v in vs] for u in us]
    N = [[None] * nv for _ in range(nu)]
    for i in range(nu):
        for j in range(nv):
            a, b = (G[(i + 1) % nu][j], G[(i - 1) % nu][j]) if closed else (G[min(i + 1, nu - 1)][j], G[max(i - 1, 0)][j])
            c, d = G[i][min(j + 1, nv - 1)], G[i][max(j - 1, 0)]; q = (a - b).cross(c - d); N[i][j] = q.normalized() if q.length > 1e-9 else Vector((0, 0, 0))
    cc = sum((p for r in G for p in r), Vector()) / (nu * nv)
    if out is None: out = 1 if sum(N[i][j].dot(G[i][j] - cc) for i in range(nu) for j in range(nv)) > 0 else -1   # 바깥쪽 자동 판정
    thick *= out
    V = [G[i][j] for i in range(nu) for j in range(nv)] + [G[i][j] - N[i][j] * thick for i in range(nu) for j in range(nv)]
    o = nu * nv; F, M = [], []; I = lambda i, j: (i % nu) * nv + j
    for i in range(nu if closed else nu - 1):
        for j in range(nv - 1):
            u = (us[i] + us[(i + 1) % nu]) / 2 if i + 1 < nu else us[i]; m = matfn(u, (vs[j] + vs[j + 1]) / 2)
            F += [(I(i, j), I(i + 1, j), I(i + 1, j + 1), I(i, j + 1)), (o + I(i, j), o + I(i, j + 1), o + I(i + 1, j + 1), o + I(i + 1, j))]; M += [m, inner]
        for j in (0, nv - 1): F.append((I(i, j), I(i + 1, j), o + I(i + 1, j), o + I(i, j))); M.append(matfn(us[i], vs[j]))
    if not closed:
        for i in (0, nu - 1):
            for j in range(nv - 1): F.append((I(i, j), I(i, j + 1), o + I(i, j + 1), o + I(i, j))); M.append(matfn(us[i], (vs[j] + vs[j + 1]) / 2))
    return add(V, F, M, bone, angle=angle)


def mark(name, p, bone):
    """이펙트 자리 표시 (총구 등): 뼈 자식의 빈 오브젝트로 유니티 프리팹에 들어감"""
    o = bpy.data.objects.new('MK_' + name, None); bpy.context.scene.collection.objects.link(o); o['bone'] = bone; o['at'] = list(p); return o


def lin(a, b, n): return [a + (b - a) * i / (n - 1) for i in range(n)]


def polar(poly, c):
    """다각형 → 중심에서 본 거리 함수 R(각도, 0 = 위, 시계 방향)"""
    P = [(p[0] - c[0], p[1] - c[1]) for p in poly]
    def R(a):
        dx, dz = math.sin(a), math.cos(a); best = 0
        for i in range(len(P)):
            (x1, z1), (x2, z2) = P[i], P[(i + 1) % len(P)]; ex, ez = x2 - x1, z2 - z1; det = dx * -ez + dz * ex
            if abs(det) < 1e-9: continue
            t = (x1 * -ez + z1 * ex) / det; s = (dx * z1 - dz * x1) / det
            if t > 0 and -1e-6 <= s <= 1 + 1e-6: best = max(best, t)
        return best
    return R


def smooth_poly(poly, n=6):
    P = [(p[0], p[1], 0) for p in poly]; q = catmull(P[-1:] + P + P[:2], n); return [(v.x, v.y) for v in q[n:-n - 1]]


def interp(tab, x):
    for (a, *p), (b, *q) in zip(tab, tab[1:]):
        if x <= b: t = max(0, (x - a) / (b - a)); return [u + (w - u) * t for u, w in zip(p, q)]
    return list(tab[-1][1:])


# ---------- 자주 쓰는 부품 ----------
def key(base, d, R=.085, L=.2, mat='gold', bone='mixamorig:Spine2', roll=0.0):
    """등에 꽂힌 태엽 열쇠: base = 등에 꽂힌 자리, d = 뻗는 방향"""
    d = Vector(d).normalized(); M = Matrix.Translation(Vector(base)) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(roll, 4, 'Z')
    lathe([(.062, -.02), (.062, .012), (.045, .03), (.03, .04)], 'gold2', bone, n=16, M4=M)
    lathe([(.026, .03), (.026, L)], mat, bone, n=12, M4=M)
    lathe([(.04, L - .05), (.044, L - .035), (.04, L - .02)], mat, bone, n=12, M4=M)
    for s in (-1, 1): torus((s * R * .98, 0, L + R * .62), R * .78, R * .36, mat, bone, n=20, m=8, M4=M)


def boot(x, foot, top, w, l, mat='boot', side='Left', cuff='gold', z_cuff=None, y0=0.02, toe=1.0):
    """장화: 바닥 창 + 신발코 + 목"""
    b = f'mixamorig:{side}Foot'
    def ring(z, yc, rx, ry): return [Vector((x + rx * math.copysign(abs(math.cos(a)) ** .8, math.cos(a)), y0 + yc + ry * math.copysign(abs(math.sin(a)) ** .8, math.sin(a)), z)) for a in [2 * math.pi * k / 18 for k in range(18)]]
    H = foot; R = [ring(0, -l * .22, w * .96, l * .56), ring(H * .18, -l * .22, w * 1.0, l * .58), ring(H * .2, -l * .22, w * .95, l * .55), ring(H * .5, -l * .21 * toe, w * .97, l * .54), ring(H * .8, -l * .13, w * .86, l * .42), ring(H, -l * .03, w * .74, l * .29), ring(H * 1.15, 0, w * .7, l * .24), ring(top, .0, w * .72, l * .25)]
    V = [v for r in R for v in r]; n = 18; F = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(R) - 1) for k in range(n)]
    M = [('sole' if i < 2 else mat) for i in range(len(R) - 1) for k in range(n)]
    add(V, F + [tuple(range(n))[::-1], tuple(range(len(V) - n, len(V)))], M + ['sole', mat], b)
    if cuff:
        z = z_cuff or H * 1.3; lathe([(w * .8, z - .035), (w * .86, z - .03), (w * .86, z + .03), (w * .8, z + .035)], cuff, b, (x, y0, 0), 1, l * .29 / w, 18)


def hand(wrist, d, r, mat='glove', side='Left', fist=False, palm=(0, 1, 0), thumb=1, spread=.35, bend=0.0):
    m8 = 7
    """장갑 손: d = 손끝 방향, palm = 손바닥이 보는 방향의 반대(손등), thumb = 엄지 쪽(±1)"""
    b = f'mixamorig:{side}Hand'; w = Vector(wrist); d = Vector(d).normalized(); u = Vector(palm); u = (u - d * u.dot(d)).normalized(); s = d.cross(u) * thumb
    P = lambda a, c, e: w + d * a * r + s * c * r + u * e * r
    if fist:
        tube([P(-.2, 0, 0), P(.5, 0, 0), P(1.25, 0, 0)], [r * .62, r * .95, r * .8], mat, b, n=14, flat=.85, up=u)
        for i in range(4):
            c = (.78 - i * .5); tube([P(1.2, c, .35), P(1.72, c, .05), P(1.5, c, -.62), P(.95, c, -.68)], [r * .27, r * .3, r * .29, r * .24], mat, b, n=m8, sub=2)
        tube([P(.45, .85, -.2), P(.95, 1.02, -.62), P(1.3, .5, -.95)], [r * .3, r * .3, r * .25], mat, b, n=m8, sub=2)
    else:
        tube([P(-.2, 0, 0), P(.5, 0, 0), P(1.35, 0, 0)], [r * .55, r * .85, r * .78], mat, b, n=14, flat=.6, up=u)
        for i in range(4):
            c = .66 - i * .44; q = c * spread; l = [.95, 1.12, 1.05, .8][i]
            tube([P(1.2, c, 0), P(1.2 + l * .55, c + q * .5, -bend * .25), P(1.2 + l, c + q, -bend)], [r * .25, r * .25, r * .2], mat, b, n=m8, sub=2)
        tube([P(.3, .6, -.05), P(.8, 1.15, -.15), P(1.25, 1.35, -.2)], [r * .3, r * .28, r * .22], mat, b, n=m8, sub=2)


def grip(c, h, d, r, side='Right', mat='glove', bone='', tilt=0):
    """손잡이를 감아 쥔 주먹. c = 손잡이 위 손 가운데, h = 엄지 쪽 손잡이 방향(칼날 · 거울이 나가는 쪽), d = 팔뚝 → 손 방향. 손목 자리를 돌려줌"""
    b = f'mixamorig:{side}Hand' if bone == '' else bone; c = Vector(c); z = Vector(h).normalized(); d = Vector(d).normalized(); y = (d - z * d.dot(z)).normalized(); x = y.cross(z) * (1 if side == 'Right' else -1); w = c - d * r * 1.95
    P = lambda i, j, k: c + (x * i + y * j + z * k) * r
    tube([w - d * r * .5, w, P(.22, -1.0, .02), P(.52, -.35, 0), P(.60, .12, 0)], [r * .62, r * .70, r * .86, r * .92, r * .72], mat, b, n=14, flat=.72, up=x)
    for i in range(4):
        k = .75 - i * .5; q = (0, .04, .01, -.06)[i]; a = r * (.27, .285, .275, .24)[i]
        tube([P(.66, -.25, k), P(.80, .25 + q, k), P(.62, .72 + q, k), P(.10, .92 + q, k), P(-.42, .74 + q, k), P(-.62, .28, k), P(-.50, -.08, k)], [a, a * 1.1, a * 1.12, a * 1.08, a * 1.05, a, a * .8], mat, b, n=8, sub=2, up=z)
    tube([P(.05, -.95, .55), P(-.45, -.55, .78), P(-.80, .05, .66), P(-.84, .52, .34)], [r * .34, r * .33, r * .30, r * .24], mat, b, n=9, sub=2, up=z)
    return w


def eye(cx, cz, w, h, y, side, bone='mixamorig:Head', tilt=.3, t=.02, mat='eye', curve=None):
    """아몬드 눈"""
    p = []
    for i in range(14):
        a = 2 * math.pi * i / 14; x = w * math.cos(a); z = h * math.sin(a) * (1 - .25 * math.cos(a) * side)
        p.append((cx + x, cz + z + x * side * tilt))
    return plate(p, y, t, mat, bone, bevel=.005, curve=curve)


def buckle(cx, cz, w, h, y, bone, t=.03, mat='gold', M4=None):
    def bar(x0, z0, x1, z1): plate([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], y, t, mat, bone, bevel=.006, M4=M4)
    k = min(w, h) * .3
    bar(cx - w, cz + h - k, cx + w, cz + h); bar(cx - w, cz - h, cx + w, cz - h + k); bar(cx - w, cz - h, cx - w + k, cz + h); bar(cx + w - k, cz - h, cx + w, cz + h); bar(cx - w * .1, cz - k * .4, cx + w, cz + k * .4)


# ---------- 마무리 ----------
def unshade(h):
    """화면에 보일 색 → 텍스처 색. CatTangToon(브롤풍)이 선형 공간에서 채도 x1.25 + .04, 빛 약 1.2배를 곱하는 것을 거꾸로 품"""
    import colorsys
    lin1 = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4; gam = lambda c: c * 12.92 if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055
    H, s, v = colorsys.rgb_to_hsv(*[lin1(int(h[k:k + 2], 16) / 255) for k in (0, 2, 4)])
    return [gam(c) for c in colorsys.hsv_to_rgb(H, max(0, (s - .04) / 1.30), v / 1.12)]


def palette_png(path, colors, cell=32):
    """색표: 칸마다 위는 조금 밝고 아래는 조금 어둡게"""
    im = bpy.data.images.new('pal', COLS * cell, ROWS * cell); px = [0.0] * (COLS * cell * ROWS * cell * 4)
    for i, s in enumerate(SLOTS):
        c = unshade(colors.get(s, '808080')); cx, cy = i % COLS, i // COLS
        for y in range(cell):
            t = y / (cell - 1); g = 1 if s in ('eye', 'glow', 'lampR', 'lampY') else .8 + .3 * t
            for x in range(cell):
                k = ((cy * cell + y) * COLS * cell + cx * cell + x) * 4
                for q in range(3): px[k + q] = min(1, c[q] * g)
                px[k + 3] = 1
    im.pixels[:] = px; im.filepath_raw = path; im.file_format = 'PNG'; im.save(); return im


def finish(name, pal_path, colors):
    img = palette_png(pal_path, colors)
    zs = [v.co.z for o in parts for v in o.data.vertices]; Z0, Z1 = min(zs), max(zs)
    for o in parts:
        me = o.data; z = [v.co.z for v in me.vertices]; a, b = min(z), max(z); uv = me.uv_layers.new(name='UVMap')
        for p in me.polygons:
            i = p.material_index; cx, cy = i % COLS, i // COLS
            for l in p.loop_indices:
                w = me.vertices[me.loops[l].vertex_index].co.z; t = .35 * (w - Z0) / (Z1 - Z0) + .65 * ((w - a) / (b - a) if b - a > 1e-6 else .5)
                uv.data[l].uv = ((cx + .5) / COLS, (cy + .12 + .76 * t) / ROWS)
        if o['bone']:
            g = o.vertex_groups.new(name=o['bone']); g.add(range(len(me.vertices)), 1, 'REPLACE')
        else: o.vertex_groups.new(name='_auto').add(range(len(me.vertices)), 1, 'REPLACE')
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
    nt.links.new(t.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color']); nt.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
    for o in parts:
        for p in o.data.polygons: p.material_index = 0
        o.data.materials.clear(); o.data.materials.append(m)
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = name
    o.data.use_auto_smooth = True; o.data.calc_loop_triangles(); print('MODEL', name, '삼각형', len(o.data.loop_triangles))
    return o
