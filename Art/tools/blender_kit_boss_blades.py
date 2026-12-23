# 보스 소품 2종 다시 만들기 (2026-12-21, 시안 Art/tools/specs/fx_boss_models_20261221_concept.png)
#  4장 중간 보스 '진자 운동' 거대 진자: 전에는 모델 없이 선만 보였음 → 검은 쇠막대 + 톱니 추 + 넓은 초승달 도끼날
#  3장 마술사 '칼 꽂기 상자' 칼: 폭 0.18m라 화면에서 안 보였음 → 폭 0.8m 큰 칼
# 실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_kit_boss_blades.py
# 결과: Ch4/Kit_SwingBlade.fbx (폭 10m, 원점 = 날 아래 끝 가운데, 넓은 면 = 앞뒤) · Ch3/Kit_MagicSword.fbx (길이 2.6m, 원점 = 손잡이 끝, +Y로 뻗음)
#  → Unity 메뉴 CatTang/보스 칼날 만들기
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
import blender_kit_ch4_props as K  # noqa: E402
import blender_kit_ch3_bossprops as S  # noqa: E402

TAU = math.tau
PREVIEW = Path(__file__).resolve().parent / 'specs/fx_boss_models_20261221_preview.png'


def crescent(n=20):
    """단면 5점(날 끝 · 앞뒤 능선 · 앞뒤 등)을 호를 따라 이은 닫힌 초승달. 끝은 한 점"""
    outer_c, outer_r = 4.35, 5.0      # 바깥 호 중심 높이 · 반지름
    span = math.radians(88)
    verts, roles, faces = [], [], []
    left = (-5.0 * math.sin(span) - .05, 0, 4.35 - 5.0 * math.cos(span) + .75)
    verts.append(left)
    rows = []
    for i in range(1, n):
        a = -span + 2 * span * i / n
        q = math.sin(math.pi * i / n)
        depth = 2.35 * q ** .8          # 날 폭: 가운데 2.35m, 끝 0
        dx, dz = math.sin(a), -math.cos(a)
        lift = .75 * abs(a / span) ** 6  # 끝이 위로 들림
        p = lambda r: (dx * r, outer_c + dz * r + lift)
        o, m, b = p(outer_r), p(outer_r - depth * .42), p(outer_r - depth)
        t = .30 * q ** .5
        base = len(verts)
        verts += [(o[0], 0, o[1]), (m[0], t, m[1]), (b[0], t * .8, b[1]), (b[0], -t * .8, b[1]), (m[0], -t, m[1])]
        rows.append(base)
    right = (-left[0], 0, left[2])
    verts.append(right)
    end = len(verts) - 1
    # 자리별 역할: 0 앞 날 · 1 앞 몸 · 2 등 · 3 뒤 몸 · 4 뒤 날
    part = ['steel', 'silver', 'steel_dark', 'silver', 'steel']
    for j in range(5):
        k = (j + 1) % 5
        faces.append((0, rows[0] + j, rows[0] + k)); roles.append('gem_red')
        faces.append((end, rows[-1] + k, rows[-1] + j)); roles.append('gem_red')
        for i in range(len(rows) - 1):
            a, b = rows[i], rows[i + 1]
            faces.append((a + j, b + j, b + k, a + k))
            roles.append('gem_red' if i in (0, len(rows) - 2) and j != 2 else part[j])
    obj = K.mesh('Crescent axe blade', verts, faces, 'silver')
    order = ['silver', 'steel', 'steel_dark', 'gem_red']
    for r in order[1:]:
        obj.data.materials.append(K.MATS[r])
    for poly, r in zip(obj.data.polygons, roles):
        poly.material_index = order.index(r)


def swing_blade():
    crescent()
    hub = 3.35
    up = (math.pi / 2, 0, 0)
    K.gear('Porcelain toothed hub', 1.42, 1.78, 1.02, 1.15, 12, 'porcelain', loc=(0, 0, hub), rot=up)
    K.cylinder('Black hub face', (0, 0, hub), 1.1, 1.0, 'night_sky', n=28, rot=up)
    for s in (-1, 1):
        K.ring('Silver hub ring', 1.1, .13, -.05, .1, 'silver', n=28, loc=(0, s * .53, hub), rot=up)
        # 앞뒤로 솟은 길쭉한 붉은 다이아
        v = [(-.46, s * .5, hub), (0, s * .5, hub - .82), (.46, s * .5, hub), (0, s * .5, hub + .82), (0, s * .82, hub), (0, s * .3, hub)]
        f = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]
        K.mesh('Red diamond', v, f, 'gem_red')
    top = 12.2
    K.cylinder('Iron shaft', (0, 0, (hub + 1.4 + top) / 2), .40, top - hub - 1.4, 'iron_dark', n=8)
    for x in (-1, 1):
        for y in (-1, 1):
            K.box('Silver rail', (x * .33, y * .33, (hub + 2.2 + top - .5) / 2), (.15, .15, top - hub - 2.7), 'silver', bevel=False)
    for z, r in ((hub + 1.95, .66), (hub + 2.2, .78), (top - .35, .78), (top - .1, .66)):
        K.cylinder('Shaft collar', (0, 0, z), r, .24, 'silver' if r > .7 else 'iron_dark', n=8)
    K.box('Eye post', (0, 0, top + .2), (.3, .3, .5), 'iron_dark', bevel=False)
    K.ring('Hanging eye', .62, .24, -.16, .32, 'silver', n=20, loc=(0, 0, top + .95), rot=up)


def magic_sword():
    """x = 폭, y = 길이, z = 두께"""
    L, w, t = 2.6, .215, .075
    y0, y1 = .74, 2.18
    sec = [(-w, 0), (-w * .58, t), (w * .58, t), (w, 0), (w * .58, -t), (-w * .58, -t)]
    verts = [(x, y, z) for y in (y0, y1) for x, z in sec] + [(0, L, 0)]
    faces, roles = [tuple(reversed(range(6)))], ['ivory']
    for j in range(6):
        k = (j + 1) % 6
        flat = j in (1, 4)
        faces.append((j, k, 6 + k, 6 + j)); roles.append('ivory' if flat else 'marble')
        faces.append((6 + j, 6 + k, 12)); roles.append('ivory' if j in (0, 1, 3) else 'marble')
    S.add(verts, faces, roles)
    # 가운데 홈
    g = .042
    cap = [(g * math.cos(a), g * math.sin(a)) for a in [math.pi * i / 6 for i in range(7)]]
    outline = [(x, 2.05 + y) for x, y in cap] + [(-x, .98 - y) for x, y in cap]
    S.prism(outline, -t - .006, t + .006, 'marble_dark', 'Z')
    # 초승달 손막이: 뿔이 손잡이 쪽으로 말려 올라감
    for s in (-1, 1):
        out, inn = [], []
        for i in range(9):
            q = i / 8
            a = math.radians(-90 + 118 * q)
            cx, cy = .17, .72
            out.append((s * (cx + .235 * math.cos(a) * (1 if q else 1)), cy + .165 * math.sin(a) * -1 - .02))
            thick = .115 * (1 - q) ** .75
            inn.append((s * (cx + (.235 - thick) * math.cos(a)), cy - (.165 - thick) * math.sin(a) - .02))
        S.prism([(s * .0, .885)] + out + list(reversed(inn[:-1])) + [(s * .0, .66)], -.085, .085, 'rose_gold', 'Z')
    for s in (-1, 1):
        S.prism([(-.115, .77), (0, .645), (.115, .77), (0, .895)], s * .088 - .02, s * .088 + .02, 'gold', 'Z')
        S.jewel((0, .77, s * .105), (.15, .17, .09), 'gem_rose', n=4)
    S.cylinder((0, .40, 0), .072, .56, 'cloth_rose', 10, (math.pi / 2, 0, 0))
    for i in range(6):
        S.ring((0, .19 + i * .083, 0), .083, .02, .03, 'coral', 10, (math.pi / 2 + .32 * (-1) ** i, 0, 0))
    S.cylinder((0, .135, 0), .095, .05, 'rose_gold', 8, (math.pi / 2, 0, 0))
    S.jewel((0, .075, 0), (.21, .15, .21), 'rose_gold', n=8, secondary='gold')


def preview(blade, sword):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.resolution_x, scene.render.resolution_y = 1500, 800
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = str(PREVIEW)
    scene.view_settings.view_transform = 'Standard'
    sh = scene.display.shading
    sh.light, sh.color_type, sh.show_cavity, sh.show_object_outline = 'STUDIO', 'MATERIAL', True, True
    sh.background_type = 'WORLD'
    scene.world = scene.world or bpy.data.worlds.new('w')
    scene.world.color = (.8, .8, .8)
    noir = dict(K.PALETTE, silver=(.9, .9, .91), steel=(.6, .6, .62), steel_dark=(.25, .25, .27), iron_dark=(.03, .03, .035), porcelain=(.95, .94, .93), night_sky=(.02, .02, .03))
    for r, m in K.MATS.items(): m.diffuse_color = (*noir[r], 1)
    for r, m in S.MATERIALS.items(): m.diffuse_color = (*S.PALETTE[r], 1)
    def put(o, x, y, scale, rot):
        c = o.copy(); scene.collection.objects.link(c)
        c.location, c.scale, c.rotation_euler = (x, 0, y), (scale,) * 3, rot
    put(blade, -5.2, -5.3, .8, (0, 0, 0)); put(blade, 1.2, -4, .55, (.6, 0, .6))
    put(sword, 6, 4.8, 3.6, (-math.pi / 2, 0, 0)); put(sword, 9.6, 3.5, 2.8, (-math.pi / 2 + .4, .5, .3))
    blade.hide_render = sword.hide_render = True
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    scene.collection.objects.link(cam); scene.camera = cam
    cam.location = (2, 60, 0); cam.rotation_euler = (math.pi / 2, 0, math.pi)
    cam.location, cam.rotation_euler = (1.5, -60, 0), (math.pi / 2, 0, 0)
    cam.data.type, cam.data.ortho_scale = 'ORTHO', 22
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    K.materials()
    K.PARTS = []
    swing_blade()
    low = min(v.co.z for o in K.PARTS for v in o.data.vertices)
    ext = [[v.co[i] for o in K.PARTS for v in o.data.vertices] for i in range(3)]
    print('LOW', low, [max(e) - min(e) for e in ext], flush=True)
    blade = K.finish('SwingBlade', tuple(max(e) - min(e) for e in ext), 6000)
    # 3장: 같은 이름 재질이 겹치지 않게 앞 재질 이름을 비켜 둠
    for r, m in K.MATS.items(): m.name = 'ch4_' + r
    S.materials()
    S.VERTICES.clear(); S.FACES.clear(); S.FACE_ROLES.clear()
    magic_sword()
    e = [[v[i] for v in S.VERTICES] for i in range(3)]
    print('SWORD', [(min(x), max(x)) for x in e], flush=True)
    sword = S.finish('MagicSword', (max(e[0]) - min(e[0]), 2.6, max(e[2]) - min(e[2])), 'HILT', 4000)
    preview(blade, sword)
    print('DONE', flush=True)


main()
