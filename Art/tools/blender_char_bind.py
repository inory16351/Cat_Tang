# 새 모델을 원래 모델의 뼈대에 묶어 유니티용 묶음(.json.gz)으로 냄 (2026-12-28)
#   blender -b -P blender_char_bind.py -- <원래.fbx> <새.blend> <출력.json.gz>
# - 뼈대 · 애니메이션 · 프리팹은 그대로 두고 메시만 바꾸기 위한 것. 부품에 적힌 뼈 이름 = 100% 묶음, 손 · 발에 딸린 부품 = 원래 메시의 그 팔 · 다리 가중치 평균(한 덩어리로), '~arm' '~leg' = 원래 가중치를 부드럽게, 나머지(천 · 몸) = 원래 메시에서 가까운 몸통 가중치
import bpy, sys, json, math, gzip
from mathutils import Vector
from mathutils.kdtree import KDTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[0], use_anim=False)
arm = [o for o in bpy.context.scene.objects if o.type == 'ARMATURE'][0]; old = [o for o in bpy.context.scene.objects if o.type == 'MESH'][0]
with bpy.data.libraries.load(a[1]) as (f, t): t.objects = f.objects
new = [o for o in t.objects if o and o.type == 'MESH'][0]
pre = 'mixamorig:'; J = {b.name.split(':')[-1]: arm.matrix_world @ b.head_local for b in arm.data.bones}; names = {b.name.split(':')[-1]: b.name for b in arm.data.bones}
fwd = (J['LeftToeBase'] - J['LeftFoot'] + J['RightToeBase'] - J['RightFoot']); fwd.z = 0; fx = abs(fwd.x) > abs(fwd.y)      # 원래 모델이 보는 방향 (+X 또는 -Y)
OV = [old.matrix_world @ v.co for v in old.data.vertices]; z0, z1 = min(v.z for v in OV), max(v.z for v in OV)
MK = [o for o in t.objects if o and o.name.startswith('MK_')]
raw = bool(new.get('raw'))   # raw = 원래 모델 비율 좌표 그대로 (키 2 = 원래 메시 키) → 무기 때문에 키가 달라져도 팔다리가 뼈에 맞음
NZ = [0, 2] if raw else [v.co.z for v in new.data.vertices]; k = (z1 - z0) / (max(NZ) - min(NZ)); c = J['Hips']; m0 = min(NZ)
def M(p, d=False):   # m = 새 모델 좌표 → 묶음 좌표 (원점, x · y · z 축)
    o = Vector((0, 0, 0)) if d else Vector((c.x, c.y, z0)); q = Vector((-p.y, p.x, p.z)) if fx else Vector(p)
    return q if d else o + (q - Vector((0, 0, m0))) * k
BODY = ('Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg')
gn = {g.index: g.name.split(':')[-1] for g in old.vertex_groups}; src = []
for v, p in zip(old.data.vertices, OV):
    w = {gn[g.group]: g.weight for g in v.groups if gn[g.group] in BODY and g.weight > .01}
    if sum(w.values()) > .6: src.append((p, w))
def tree(S):
    k = KDTree(len(S)); [k.insert(p, i) for i, (p, w) in enumerate(S)]; k.balance(); return k
kd = tree(src); LIMB = {}
for side in ('Left', 'Right'):
    for key, B in (('arm', ('Arm', 'ForeArm')), ('leg', ('UpLeg', 'Leg', 'Foot', 'ToeBase'))):
        S = []
        for v, p in zip(old.data.vertices, OV):
            w = {}
            for g in v.groups:
                n = gn[g.group]; h = key == 'arm' and n.startswith(side + 'Hand')
                if h or (n.startswith(side) and n[len(side):] in B): m = side + 'Hand' if h else n; w[m] = w.get(m, 0) + g.weight
            if sum(w.values()) > .7: S.append((p, w))
        LIMB[side, key] = (tree(S), S)
def near(p, side, key, n=10):
    k, S = LIMB[side, key]; w = {}
    for q, i, d in k.find_n(p, n):
        for b, x in S[i][1].items(): w[b] = w.get(b, 0) + x / (d + .02)
    s = sum(w.values()); return {b: x / s for b, x in w.items()}
me = new.data; me.calc_normals_split(); me.calc_loop_triangles(); ng = {g.index: g.name for g in new.vertex_groups}; W = []; parts = {}; RIGID = {}
def limb_of(g):
    n = g.split(':')[-1]; side = 'Left' if n.startswith('Left') else 'Right'; n = n[len(side):]
    return (side, 'arm') if n in ('ForeArm', 'Hand') else (side, 'leg') if n in ('Leg', 'Foot') else None
for v in me.vertices:
    L = limb_of(ng[v.groups[0].group])
    if L: parts.setdefault(L, []).append(M(v.co))
for L, ps in parts.items():
    if L[1] == 'arm': RIGID[L] = {L[0] + 'ForeArm': 1.0}; continue   # 자동 리깅의 손목 뼈는 방향이 엉뚱해 무기가 꺾임 → 손 · 무기 · 소매는 팔뚝에 고정
    # 손(검 · 방패 · 소매 포함) · 발은 한 덩어리로 움직이게
    acc = {}; q = J[L[0] + ('Hand' if L[1] == 'arm' else 'Foot')]; ps = sorted(ps, key=lambda p: (p - q).length)[:max(20, len(ps) // 3)]
    for p in ps[::max(1, len(ps) // 60)]:
        for b, x in near(p, *L).items(): acc[b] = acc.get(b, 0) + x
    RIGID[L] = acc
for v in me.vertices:
    p = M(v.co); g = ng[v.groups[0].group] if v.groups else '_auto'; side = 'Left' if v.co.x > 0 else 'Right'
    if g.endswith('!'): w = {g[:-1].split(':')[-1]: 1}          # 따로 붙은 무기(Weapon_*)를 쥔 주먹: 무기와 같은 손 뼈
    elif '+' in g: w = {b.split(':')[-1]: .5 for b in g.split('+')}      # 두 뼈에 반반 (견갑 = 어깨 + 위팔)
    elif g in ('~arm', '~leg'): w = near(p, side, g[1:], 14)
    elif limb_of(g): w = RIGID[limb_of(g)]
    elif g == '_auto':
        w = {}
        for q, i, d in kd.find_n(p, 12):
            f = 1 / (d + .02) ** 2
            for b, x in src[i][1].items(): w[b] = w.get(b, 0) + x * f
    else: w = {g.split(':')[-1]: 1}
    if g == 'Trunk': W.append([('Trunk', 1)]); continue        # 짐꾼 트렁크: PorterRig가 만든 뼈
    w = {b: x for b, x in w.items() if b in names}
    top = sorted(w.items(), key=lambda x: -x[1])[:4] or [('Hips', 1)]; s = sum(x for _, x in top); W.append([(names[b], x / s) for b, x in top])
bones = sorted({b for w in W for b, _ in w}); bi = {b: i for i, b in enumerate(bones)}
SM = {}                                                   # 외곽선용 매끈한 노멀 = 같은 자리 면 노멀 평균
for t in me.loop_triangles:
    P = [me.vertices[i].co for i in t.vertices]
    for i in range(3):
        kk = tuple(round(x, 4) for x in P[i]); a_ = P[(i + 1) % 3] - P[i]; b_ = P[(i + 2) % 3] - P[i]
        if a_.length > 1e-7 and b_.length > 1e-7: SM[kk] = SM.get(kk, Vector()) + t.normal * a_.angle(b_)
V, N, U, BI, BW, T, SN, seen = [], [], [], [], [], [], [], {}
uv = me.uv_layers.active.data
for t in me.loop_triangles:
    for l in t.loops:
        vi = me.loops[l].vertex_index; n = me.loops[l].normal; key = (vi, round(n.x, 2), round(n.y, 2), round(n.z, 2), round(uv[l].uv[0], 4), round(uv[l].uv[1], 4))
        if key not in seen:
            seen[key] = len(seen); V += [round(x, 5) for x in M(me.vertices[vi].co)]; N += [round(x, 3) for x in M(n, True)]; q = SM.get(tuple(round(x, 4) for x in me.vertices[vi].co), Vector(n)); SN += [round(x, 3) for x in M(q.normalized() if q.length > 1e-6 else Vector(n), True)]; U += [round(x, 5) for x in uv[l].uv]
            w = W[vi] + [(bones[0], 0)] * (4 - len(W[vi])); BI += [bi[b] for b, _ in w]; BW += [round(x, 4) for _, x in w]
        T.append(seen[key])
mb = [o['bone'].split(':')[-1].replace('Hand', 'ForeArm') for o in MK]
out = dict(mn=[o.name[3:].split('.')[0] for o in MK], mb=mb, mp=[round(x, 5) for o in MK for x in M(Vector(o['at']))], v=V, n=N, s=SN, uv=U, bi=BI, bw=BW, t=T, bones=bones, m=[round(x, 6) for q in (M(Vector((0, 0, 0))), *(M(Vector(e), True) * k for e in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))) for x in q], jn=list(J), jp=[round(x, 6) for b in J for x in J[b]])
with gzip.GzipFile(a[2], 'wb', mtime=0) as f: f.write(json.dumps(out, separators=(',', ':')).encode())
print('BIND', a[2].split('/')[-1], len(V) // 3, '정점', len(T) // 3, '삼각형', {L[0][0] + L[1]: {b: round(x / sum(w.values()), 2) for b, x in w.items()} for L, w in RIGID.items()})
