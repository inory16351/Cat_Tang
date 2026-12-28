# 뼈에 묶지 않고 따로 붙이는 조각(방패 · 손)을 유니티용 묶음으로: blender -b -P blender_char_piece.py -- <새.blend> <출력.json.gz> [부품 이름]
import bpy, sys, json, gzip
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]
with bpy.data.libraries.load(a[0]) as (f, t): t.objects = f.objects
ob = [o for o in t.objects if o and o.type == 'MESH'][0]; me = ob.data; me.calc_normals_split(); me.calc_loop_triangles(); SM = {}; uv = me.uv_layers.active.data
K = lambda p: tuple(round(x, 4) for x in p)
for t in me.loop_triangles:
    P = [me.vertices[i].co for i in t.vertices]
    for i in range(3):
        u, v = P[(i + 1) % 3] - P[i], P[(i + 2) % 3] - P[i]
        if u.length > 1e-7 and v.length > 1e-7: SM[K(P[i])] = SM.get(K(P[i]), Vector()) + t.normal * u.angle(v)
V, N, S, U, T, seen = [], [], [], [], [], {}
G = ob.vertex_groups if len(a) > 2 else None; want = G[a[2]].index if G else -1
for t in me.loop_triangles:
    if G and me.vertices[t.vertices[0]].groups[0].group != want: continue
    for l in t.loops:
        i = me.loops[l].vertex_index; n = me.loops[l].normal; k = (i, *K(n), *K(uv[l].uv))
        if k not in seen:
            seen[k] = len(seen); V += [round(x, 5) for x in me.vertices[i].co]; N += [round(x, 3) for x in n]; q = SM.get(K(me.vertices[i].co), Vector(n)); S += [round(x, 3) for x in (q.normalized() if q.length > 1e-6 else n)]; U += [round(x, 5) for x in uv[l].uv]
        T.append(seen[k])
with gzip.GzipFile(a[1], 'wb', mtime=0) as f: f.write(json.dumps(dict(v=V, n=N, s=S, uv=U, t=T), separators=(',', ':')).encode())
print('PIECE', a[1].split('/')[-1], len(V) // 3, '정점', len(T) // 3, '삼각형')
