# 3장 보스 거울 고래 리깅 (2026-12-21 사용자: "리깅 모션 만들어서 이펙트에 어울리게")
#  Hyper3D 한 덩어리 메시에 뼈 11개: Body ─ Head ─ Jaw / Body ─ Tail1 ─ Tail2 ─ Tail3 ─ Fluke / Body ─ FinL ─ FinL2, FinR ─ FinR2
#  입술선을 갈라 턱이 실제로 벌어지고, 안쪽은 짙은 보라 입천장 · 입바닥으로 막음 (바탕 텍스처의 점 하나를 씀 → 재질 그대로)
# 실행: "C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P Art/tools/blender_kit_ch3_whale_rig.py -- <원본.fbx> <결과.fbx> [미리보기 폴더]
#  원본 = 리깅 전 백업 Art/models/ch3_whale/Kit_Ch3_WhaleH_static.fbx. 동작은 Scripts/Game/Ch3Bosses.cs WhaleAnim
import sys
import bpy
import bmesh
from mathutils import Matrix, Vector

SRC, OUT, *REST = sys.argv[sys.argv.index('--') + 1:]
# 입 속 = 바탕 텍스처의 고른 짙은 보라 (87,46,121). 2026-12-21: 거의 검정(12.5,210.5)이었더니 위에서 보면 검은 구멍처럼 보임
DARK_UV = (912 / 2048, 1 - 560 / 2048)
# 입술 아래 테두리 (y = 앞뒤, 머리가 −Y → z)
LIP = [(-1.0, -.036), (-.945, -.041), (-.80, -.064), (-.743, -.087), (-.65, -.128), (-.575, -.183)]
HINGE = Vector((0, -.565, -.175))


def smooth(a, b, x):
    t = min(1, max(0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def lip(y):
    for (y0, z0), (y1, z1) in zip(LIP, LIP[1:]):
        if y <= y1:
            return z0 + (z1 - z0) * max(0, (y - y0) / (y1 - y0))
    return -9


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
obj = next(o for o in bpy.data.objects if o.type == 'MESH')
obj.data.transform(obj.matrix_world)
obj.matrix_world = Matrix()
for o in list(bpy.data.objects):
    if o is not obj:
        bpy.data.objects.remove(o)
obj.parent = None

# --- 입 가르기 ---
bm = bmesh.new()
bm.from_mesh(obj.data)
uv = bm.loops.layers.uv.active
jaw = {f for f in bm.faces if (c := f.calc_center_median()).y < LIP[-1][0] and c.z < lip(c.y)}
cut = [e for e in bm.edges if len(e.link_faces) == 2 and (e.link_faces[0] in jaw) != (e.link_faces[1] in jaw)
       and max(v.co.y for v in e.verts) < LIP[-1][0] + .012]
print('CUT', len(jaw), len(cut))
bmesh.ops.split_edges(bm, edges=cut)
layer = bm.verts.layers.int.new('jaw')
for f in jaw:
    for v in f.verts:
        v[layer] = 1
rims = {0: [], 1: []}
for e in bm.edges:
    if len(e.link_faces) == 1 and all(v.co.y < LIP[-1][0] + .02 for v in e.verts) and abs(e.verts[0].co.z - lip(e.verts[0].co.y)) < .05:
        rims[1 if e.link_faces[0] in jaw else 0].append(e)
print('RIM', len(rims[0]), len(rims[1]))
for side, edges in rims.items():
    mid = bm.verts.new((0, -.70, -.02 if side == 0 else -.17))
    mid[layer] = side
    back = [max((v for e in edges for v in e.verts if v.co.x * s > 0), key=lambda v: v.co.y) for s in (1, -1)]
    for a, b in [tuple(e.verts) for e in edges] + [tuple(back)]:   # 마지막 하나 = 턱 이음새 쪽 구멍
        # 안쪽(입 속)에서 보이는 방향
        n = (b.co - a.co).cross(mid.co - a.co)
        f = bm.faces.new((a, b, mid) if (n.z < 0) == (side == 0) else (b, a, mid))
        for l in f.loops:
            l[uv].uv = DARK_UV
bm.to_mesh(obj.data)
bm.free()

# --- 뼈 ---
BONES = {  # 이름: (머리, 꼬리, 부모)
    'Body': ((0, .02, 0), (0, -.45, 0), None),
    'Head': ((0, -.50, -.02), (0, -.93, -.02), 'Body'),
    'Jaw': (HINGE, (0, -.92, -.08), 'Head'),
    'Tail1': ((0, .06, 0), (0, .32, -.02), 'Body'),
    'Tail2': ((0, .32, -.02), (0, .54, -.02), 'Tail1'),
    'Tail3': ((0, .54, -.02), (0, .69, .02), 'Tail2'),
    'Fluke': ((0, .69, .02), (0, .94, .14), 'Tail3'),
}
for s, x in (('L', 1), ('R', -1)):
    BONES['Fin' + s] = ((.31 * x, -.38, -.15), (.56 * x, -.37, -.26), 'Body')
    BONES['Fin' + s + '2'] = ((.56 * x, -.37, -.26), (.82 * x, -.34, -.38), 'Fin' + s)
arm = bpy.data.objects.new('WhaleRig', bpy.data.armatures.new('WhaleRig'))
bpy.context.scene.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='EDIT')
for n, (h, t, p) in BONES.items():
    b = arm.data.edit_bones.new(n)
    b.head, b.tail = Vector(h), Vector(t)
    if p:
        b.parent = arm.data.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')

# --- 가중치 ---
groups = {n: obj.vertex_groups.new(name=n) for n in BONES}
flags = obj.data.attributes['jaw'].data
JOINT = [('Tail1', .06, .09), ('Tail2', .32, .08), ('Tail3', .54, .07), ('Fluke', .70, .045)]
for v in obj.data.vertices:
    x, y, z = v.co
    w = {'Body': 1.0}
    k = 1 - smooth(-.56, -.44, y)
    w = {'Body': 1 - k, 'Head': k}
    for name, at, r in JOINT:
        k = smooth(at - r, at + r, y)
        w = {n: q * (1 - k) for n, q in w.items()}
        w[name] = k
    if flags[v.index].value:
        k = 1 - smooth(-.80, -.53, y)
        w = {n: q * (1 - k) for n, q in w.items()}
        w['Jaw'] = k
    if -.52 < y < -.22 and z < -.09 and abs(x) > .3:
        s = 'L' if x > 0 else 'R'
        k, m = smooth(.31, .375, abs(x)), smooth(.48, .64, abs(x))
        w = {n: q * (1 - k) for n, q in w.items()}
        w['Fin' + s] = k * (1 - m)
        w['Fin' + s + '2'] = k * m
    for n, q in w.items():
        if q > .004:
            groups[n].add([v.index], q, 'REPLACE')
obj.data.attributes.remove(obj.data.attributes['jaw'])
obj.parent = arm
obj.modifiers.new('Rig', 'ARMATURE').object = arm

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                         object_types={'ARMATURE', 'MESH'}, bake_anim=False, mesh_smooth_type='FACE')
print('OUT', OUT, len(obj.data.vertices))

if REST:
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.display.shading.color_type = 'TEXTURE'
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x, sc.render.resolution_y = 900, 560
    img = bpy.data.images.load('D:/pro/Cat_Tang/Game/Assets/Art/Characters/Ch3/Kit_Ch3_WhaleH_basecolor.png')
    m = obj.data.materials[0]
    m.use_nodes = True
    t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = img
    m.node_tree.nodes.active = t
    import math

    def turn(name, x=0, y=0, zz=0):   # 모델 축 기준 회전(도)
        b = arm.pose.bones[name]
        r = b.bone.matrix_local.to_3x3()
        q = (Matrix.Rotation(math.radians(zz), 3, 'Z') @ Matrix.Rotation(math.radians(y), 3, 'Y') @ Matrix.Rotation(math.radians(x), 3, 'X'))
        b.rotation_mode = 'QUATERNION'
        b.rotation_quaternion = (r.inverted() @ q @ r).to_quaternion()
    turn('Jaw', 32); turn('Head', -10)
    for n in ('Tail1', 'Tail2', 'Tail3', 'Fluke'):
        turn(n, 16, 0, 8)
    turn('FinL', 0, -30); turn('FinR', 0, 30); turn('FinL2', 0, -25); turn('FinR2', 0, 25)
    for i, d in enumerate(((1, 0, 0), (.7, -1, .15), (-.2, -1, -.35), (.5, .6, .8))):
        cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam)
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = 2.3
        d = Vector(d).normalized(); cam.location = d * 6; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        sc.camera = cam; sc.render.filepath = f'{REST[0]}/whale_rig_{i}.png'
        bpy.ops.render.render(write_still=True)
