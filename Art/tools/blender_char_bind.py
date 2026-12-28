# 새 모델을 원래 모델의 뼈대에 묶어 유니티용 묶음(.json)으로 냄 (2026-12-28)
#   blender -b -P blender_char_bind.py -- <원래.fbx> <새.blend> <출력.json>
# - 뼈대 · 애니메이션 · 프리팹은 그대로 두고 메시만 바꾸기 위한 것. 부품에 적힌 뼈 이름 = 100% 묶음, '~arm' '~leg' = 관절 따라 부드럽게, 나머지(천 · 몸) = 원래 메시에서 가까운 몸통 가중치
import bpy, sys, json, math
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
NZ = [v.co.z for v in new.data.vertices]; k = (z1 - z0) / (max(NZ) - min(NZ)); c = J['Hips']; m0 = min(NZ)
def M(p, d=False):
    o = Vector((0, 0, 0)) if d else Vector((c.x, c.y, z0)); q = Vector((-p.y, p.x, p.z)) if fx else Vector(p)
    return q if d else o + (q - Vector((0, 0, m0))) * k
BODY = ('Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg')
gn = {g.index: g.name.split(':')[-1] for g in old.vertex_groups}; src = []
for v, p in zip(old.data.vertices, OV):
    w = {gn[g.group]: g.weight for g in v.groups if gn[g.group] in BODY and g.weight > .01}
    if sum(w.values()) > .6: src.append((p, w))
kd = KDTree(len(src)); [kd.insert(p, i) for i, (p, w) in enumerate(src)]; kd.balance()
def chain(p, js):
    """관절 사슬에 비친 위치로 부드럽게 섞기"""
    best = None
    for i in range(len(js) - 1):
        A, B = J[js[i]], J[js[i + 1]]; d = B - A; t = max(0, min(1, (p - A).dot(d) / d.length_squared)); e = (A + d * t - p).length
        if best is None or e < best[0]: best = (e, i, t)
    _, i, t = best; w = {}; s = .22
    if t > 1 - s and i + 1 < len(js) - 1: f = (t - 1 + s) / s * .5; w = {js[i]: 1 - f, js[i + 1]: f}
    elif t < s and i > 0: f = (s - t) / s * .5; w = {js[i]: 1 - f, js[i - 1]: f}
    else: w = {js[i]: 1}
    return w
me = new.data; me.calc_normals_split(); me.calc_loop_triangles(); ng = {g.index: g.name for g in new.vertex_groups}; W = []
for v in me.vertices:
    p = M(v.co); g = ng[v.groups[0].group] if v.groups else '_auto'; side = 'Left' if v.co.x > 0 else 'Right'
    if g == '~arm': w = chain(p, [side + x for x in ('Arm', 'ForeArm', 'Hand')])
    elif g == '~leg': w = chain(p, [side + x for x in ('UpLeg', 'Leg', 'Foot')])
    elif g == '_auto':
        w = {}
        for q, i, d in kd.find_n(p, 12):
            f = 1 / (d + .02) ** 2
            for b, x in src[i][1].items(): w[b] = w.get(b, 0) + x * f
    else: w = {g.split(':')[-1]: 1}
    w = {b: x for b, x in w.items() if b in names}
    top = sorted(w.items(), key=lambda x: -x[1])[:4] or [('Hips', 1)]; s = sum(x for _, x in top); W.append([(names[b], x / s) for b, x in top])
bones = sorted({b for w in W for b, _ in w}); bi = {b: i for i, b in enumerate(bones)}
V, N, U, BI, BW, T, seen = [], [], [], [], [], [], {}
uv = me.uv_layers.active.data
for t in me.loop_triangles:
    for l in t.loops:
        vi = me.loops[l].vertex_index; n = me.loops[l].normal; key = (vi, round(n.x, 2), round(n.y, 2), round(n.z, 2), round(uv[l].uv[0], 4), round(uv[l].uv[1], 4))
        if key not in seen:
            seen[key] = len(seen); V += [round(x, 6) for x in M(me.vertices[vi].co)]; N += [round(x, 4) for x in M(n, True)]; U += [round(x, 5) for x in uv[l].uv]
            w = W[vi] + [(bones[0], 0)] * (4 - len(W[vi])); BI += [bi[b] for b, _ in w]; BW += [round(x, 4) for _, x in w]
        T.append(seen[key])
R = [round(x, 6) for p in OV[::max(1, len(OV) // 1500)] for x in p]
json.dump(dict(v=V, n=N, uv=U, bi=BI, bw=BW, t=T, bones=bones, r=R, lo=[min(p[i] for p in OV) for i in range(3)], hi=[max(p[i] for p in OV) for i in range(3)]), open(a[2], 'w')); print('BIND', a[2].split('/')[-1], len(V) // 3, '정점', len(T) // 3, '삼각형')
