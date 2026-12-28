# 적 무기의 색칠 재질 여러 장 → 질감을 구운 그림 한 장: blender -b -P blender_weapon_bake.py -- <이름,이름...> (WeaponSkinBuilder.Export가 낸 Art/models/weapon/<이름>.json)
# 캐릭터와 같은 bake_detail을 쓰므로 긁힘 · 모서리 닳음 · 틈 그늘이 몸과 같은 결로 나온다. '@'로 시작하는 재질(빛나는 것)은 굽지 않고 유니티에서 그대로 붙임
import sys, os, json, math, colorsys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_char_lib as L, bpy
from mathutils import Matrix
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); W = ROOT + '/Art/models/weapon/'
L.DETAIL = int(os.environ.get('CHAR_DETAIL', '1024'))
METAL = ['metal', 'metal2', 'gold', 'gold2', 'brown', 'brown2']; HARD = ['wood', 'glove', 'boot', 'cream', 'white', 'skin', 'pink', 'green']


def build(n):
    L.reset(); d = json.load(open(W + n + '.json')); v = d['v']; V = [(v[i], v[i + 1], v[i + 2]) for i in range(0, len(v), 3)]; mt, hd = METAL[:], HARD[:]; slot, pal = {}, {}
    for k, nm in enumerate(d['name']):
        if nm[0] == '@': continue
        c = d['col'][k * 3:k * 3 + 3]; h, s, b = colorsys.rgb_to_hsv(*c)
        q = hd if (b < .14 or (s > .7 and (h < .04 or h > .94))) and hd else mt or hd; slot[k] = q.pop(0)      # 거의 검은 것 · 붉은 것 = 가죽 · 에나멜, 나머지 = 금속
        pal[slot[k]] = '%02x%02x%02x' % tuple(round(max(0, min(1, x)) * 255) for x in c)
    F = [(d['t'][i * 3], d['t'][i * 3 + 1], d['t'][i * 3 + 2]) for i in range(len(d['m'])) if d['m'][i] in slot]; K = [slot[m] for m in d['m'] if m in slot]
    sz = max(max(p[a] for p in V) - min(p[a] for p in V) for a in range(3)); s = 1.7 / sz
    # 유니티(왼손 · Y 위) → 블렌더: y ↔ z (거울상이 되어 면 방향은 저절로 맞음)
    o = L.add([(p[0] * s, p[2] * s, p[1] * s) for p in V], [f[::-1] for f in F], K, 'w'); used = {i for f in F for i in f}
    import bmesh; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context='VERTS'); bm.to_mesh(o.data); bm.free()
    path = f"{ROOT}/Game/Assets/Art/Characters/{n[:3]}/{n}_Palette.png"; o = L.finish(n, path, pal)
    o.data.transform(Matrix(((1 / s, 0, 0, 0), (0, 0, 1 / s, 0), (0, 1 / s, 0, 0), (0, 0, 0, 1)))); o.data.flip_normals()      # 다시 유니티 좌표로 (면은 유니티 차례)
    tmp = f'/tmp/_w_{n}.blend'; bpy.ops.wm.save_as_mainfile(filepath=tmp, copy=True); a = sys.argv; sys.argv = ['x', '--', tmp, W + n + '.out.json.gz']
    exec(compile(open(os.path.dirname(os.path.abspath(__file__)) + '/blender_char_piece.py').read(), 'piece', 'exec'), {'__name__': 'p'}); sys.argv = a; os.remove(tmp)


for n in sys.argv[sys.argv.index('--') + 1].split(','): build(n)
