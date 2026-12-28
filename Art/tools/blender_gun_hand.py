# 권총 손잡이를 감싸 쥔 고양이 손 (2026-12-28). 원래 모델은 손가락 뼈가 한 점에 뭉쳐 있어(자동 리깅 실패) 쥐는 동작이 안 나온다 → 쥔 모양 그대로 새로 만들어 총 자리에 붙임
#   blender -b --factory-startup -P Art/tools/blender_gun_hand.py -- Art/models/gun_hand.json.gz
# 좌표 = 총 공간(유니티): x = 오른쪽, y = 위(총 윗면), z = 총구 쪽, 원점 = 손잡이 가운데. 오른손 하나만 만들고 왼손은 x 뒤집어 씀. 손목 = (0, -0.007, -0.178)
import sys, os, json, gzip
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from blender_char_lib import *
reset()
T = lambda pts, rad, n=10, sub=2, **k: tube(pts, rad, 'glove', None, n=n, sub=sub, **k)
# 손목(소매 안으로 들어감) → 손바닥: 손잡이 오른쪽과 뒤를 덮음
T([(0, .0, -.285), (0, .0, -.22), (.008, -.012, -.165), (.03, -.03, -.115), (.047, -.045, -.06), (.055, -.05, -.02)], [.05, .054, .066, .080, .072, .05], n=16, up=(1, 0, 0), flat=.82)
# 가운데 · 약 · 새끼손가락: 오른쪽 → 앞 → 왼쪽으로 감아 끝이 손잡이 왼면에 닿음
for i, y in enumerate((-.034, -.076, -.114)):
    q = (0, .002, -.004)[i]; r = (.0235, .0225, .0205)[i]; b = -.012 * i
    T([(.066, y + .006, -.075 + b), (.078, y + .002, -.01), (.068, y, .052 + q), (.022, y - .001, .073 + q), (-.030, y - .001, .070 + q), (-.066, y, .040), (-.070, y + .001, -.004), (-.062, y + .002, -.034)], [r, r * 1.08, r * 1.1, r * 1.08, r * 1.05, r * 1.05, r, r * .8])
# 집게손가락: 방아쇠울 안으로
T([(.066, .012, -.062), (.078, .014, .0), (.074, .010, .056), (.052, .002, .092), (.018, -.006, .100), (-.012, -.008, .094)], [.023, .025, .0245, .023, .021, .017])
# 엄지: 손등 위 → 왼면을 앞으로 누름
T([(.030, .022, -.125), (-.018, .040, -.122), (-.056, .036, -.080), (-.068, .020, -.028), (-.066, .008, .018)], [.034, .034, .030, .027, .021])
SIZE, AT = .78, Vector((0, -.03, -.03))          # 2026-12-28 사용자: 손이 너무 크다 → 손잡이 가운데로 줄여 바짝 감김 (손목 자리 = KataPoser.HandWrist)
for o in parts: tf(o, Matrix.Translation(AT) @ Matrix.Scale(SIZE, 4) @ Matrix.Translation(-AT))
V, N, F = [], [], []
for o in parts:
    me = o.data; me.calc_normals_split(); me.calc_loop_triangles(); b = len(V) // 3; vn = [Vector() for _ in me.vertices]
    for l in me.loops: vn[l.vertex_index] += l.normal
    for v in me.vertices: V += [round(x, 5) for x in v.co]; n = vn[v.index].normalized(); N += [round(x, 3) for x in n]
    for t in me.loop_triangles: F += [b + i for i in t.vertices]
out = os.path.abspath(sys.argv[sys.argv.index('--') + 1]); os.makedirs(os.path.dirname(out), exist_ok=True)
with gzip.GzipFile(out, 'wb', mtime=0) as f: f.write(json.dumps(dict(v=V, n=N, t=F)).encode())
print('HAND', len(V) // 3, '정점', len(F) // 3, '삼각형')
