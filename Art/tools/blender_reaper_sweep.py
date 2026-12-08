"""Blender 5.x -b --factory-startup -P Art/tools/blender_reaper_sweep.py
One Generic skinned summon and a time-stamped ribbon sampled from its animation.
"""
from pathlib import Path
import bpy, bmesh, math
from mathutils import Matrix, Vector

here = Path(__file__).resolve().parent
lib = {"__file__": str(here / "blender_fx.py")}
exec(Path(lib["__file__"]).read_text(encoding="utf8").split("\nSHAPES = [")[0], lib)
V, tube, spike, axes = (lib[k] for k in ("V", "tube", "spike", "U2B"))
scene = bpy.context.scene
scene.render.fps = 60
scene.frame_start, scene.frame_end = 0, 66
data = bpy.data.armatures.new("Veil")
rig = bpy.data.objects.new("VeilRig", data)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')

def joint(name, parent, a, b):
    bone = data.edit_bones.new(name)
    bone.head, bone.tail = axes @ a, axes @ b
    if parent:
        bone.parent = data.edit_bones[parent]

hip, neck, center = V(0,1.52,0), V(0,2.65,0), V(0,2.04,.86)
joint("Spine", None, hip, neck)
joint("Hood", "Spine", neck, V(0,3.65,0))
joint("Mantle", "Spine", hip, V(0,.83,-.16))
joint("Hem", "Mantle", V(0,.83,-.16), V(0,.12,-.4))
joint("Relic", "Spine", center, center+V(1,0,0))
arms = {}
for s,k in [(-1,"L"),(1,"R")]:
    a,b,c = V(s*.59,2.48,0), V(s*.95,1.98,.32), center+V(s*.5,0,0)
    arms[k] = (a,b,c)
    joint("Shoulder"+k,"Spine",a,b)
    joint("Elbow"+k,"Shoulder"+k,b,c)
    joint("Wrist"+k,"Elbow"+k,c,c+V(0,.18,0))
bpy.ops.object.mode_set(mode='OBJECT')

mesh = bpy.data.meshes.new("ReaperSkin")
obj = bpy.data.objects.new(mesh.name, mesh)
scene.collection.objects.link(obj)
obj.parent = rig
obj.modifiers.new("Skin", 'ARMATURE').object = rig
bm = bmesh.new()
weights = bm.verts.layers.deform.verify()
slots = ["Robe","Hood","Void","Lining","Bone","Staff","Steel","Eyes","Edge","Trim"]
for name in slots:
    mesh.materials.append(bpy.data.materials.new(name))
groups = {b.name:obj.vertex_groups.new(name=b.name).index for b in data.bones}
def part(mat, bone, fn, *args):
    v0, f0 = len(bm.verts), len(bm.faces)
    fn(bm,*args)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    for v in bm.verts[v0:]:
        influences = bone(v.co) if callable(bone) else {bone:1}
        for key,value in influences.items():
            v[weights][groups[key]] = value
    for face in bm.faces[f0:]:
        face.material_index = slots.index(mat)

def cord(mat,bone,points,r,n=7):
    part(mat,bone,tube,points,r,n)
def plate(bm, pts, offset):
    front = [bm.verts.new(p) for p in pts]
    back = [bm.verts.new(p-offset) for p in pts]
    bm.faces.new(front)
    bm.faces.new(back[::-1])
    for i in range(len(front)):
        bm.faces.new((front[i-1],front[i],back[i],back[i-1]))

def fabric(p):
    t = max(0,min(1,(1.82-p.y)/.65))
    h = max(0,min(1,(1.12-p.y)/.7))
    return {"Spine":1-t,"Mantle":t-h,"Hem":h}
def gown(bm):
    prev = None
    for j,(y,x,z,back) in enumerate([(.12,1.12,.67,-.48),(.62,.9,.53,-.27),(1.12,.66,.42,-.13),
                                      (1.65,.47,.33,0),(2.15,.56,.36,0),(2.5,.77,.4,0),(2.72,.36,.27,0)]):
        row = []
        for i in range(36):
            a = i*math.tau/36
            r = 1+.105*math.cos(9*a+j*.4)
            row.append(bm.verts.new(V(x*r*math.cos(a),y+(.24*math.sin(13*a) if not j else 0),back+z*r*math.sin(a))))
        if prev:
            for i in range(36):
                bm.faces.new((prev[i-1],prev[i],row[i],row[i-1]))
        else:
            bm.faces.new(row[::-1])
        prev = row
    bm.faces.new(prev)
part("Robe",fabric,gown)
for s in (-1,1):
    for i in range(3):
        x = s*(.18+.16*i)
        part("Lining" if i==1 else "Hood",fabric,plate,
             [V(.4*x,1.98,.38),V(1.3*x,1.16,.39-.05*i),V(2*x+.15*s,.12+.18*i,.27-.18*i),V(.7*x,.92,.38)],V(0,0,.055))
        part("Lining" if i==0 else "Robe",fabric,spike,V(.32*s,1.56,-.1),V(s*(1.18+.28*i),.15+i*.32,-1.17),.27,4)
    part("Hood","Spine",plate,[V(s*.08,2.56,.44),V(s*.43,2.87,.12),V(s*1.04,2.61,.03),
                               V(s*.82,2.32,.21),V(s*.51,2.43,.44),V(s*.12,2.12,.5)],V(0,0,.34))
    cord("Trim","Spine",[V(s*.11,2.56,.46),V(s*.44,2.79,.3),V(s*1.01,2.61,.07)],.042)
    cord("Lining","Spine",[V(s*.11,2.4,.465),V(s*.28,2.16,.385),V(s*.46,1.73,.24)],.046)

# Recessed mask and a peaked cowl with a folded rim.
outline = [(-.49,2.65),(-.69,3.12),(-.49,3.61),(-.64,3.94),(.13,3.8),(.53,3.49),(.68,2.96),(.41,2.57),(0,2.48)]
rim = [V(x,y,.46-.16*abs(x)) for x,y in outline]
part("Hood","Hood",plate,rim,V(0,0,.79))
mask = [V(x, y, .498) for x,y in [(-.35,2.78),(-.43,3.13),(-.17,3.55),(.14,3.44),(.42,3.05),(.28,2.7),(0,2.59)]]
part("Void","Hood",plate,mask,V(0,0,.25))
cord("Trim","Hood",mask[:5],.053,5)
for s in [-1,1]:
    x = .172*s
    part("Eyes","Hood",plate,[V(x-.062,3.15,.532), V(x+.03*s,3.32,.54),V(x+.062,3.15,.532), V(x,3.045,.54)],V(0,0,.028))
    part("Robe","Hood",spike,V(.47*s,3.14,.32),V(.34*s,2.35,.55),.165,4)

for k,(a,b,c) in arms.items():
    s = 1 if k=="R" else -1
    upper,fore,wrist = "Shoulder"+k,"Elbow"+k,"Wrist"+k
    cord("Robe",upper,[a,b],lambda u:.265+.06*u)
    cord("Hood",fore,[b,b.lerp(c,.64)],lambda u:.32-.12*u,9)
    part("Robe",fore,spike,b+V(0,.1,0),b+V(.18*s,-.72,-.16),.25,4)
    cord("Trim",fore,[b.lerp(c,.57),b.lerp(c,.68)],.215,9)
    for t in [-1,1]:
        cord("Bone",fore,[b.lerp(c,.63)+V(0,t*.054,0),c+V(0,t*.04,0)],.042)
    cord("Bone",wrist,[c+V(-.1,.025,-.065),c+V(.1,.025,-.065)],.105)
    for i in range(4):
        p = c+V((i-1.5)*.067,0,0)
        cord("Bone",wrist,[p+V(0,.07,-.078),p+V(0,.136,.025),p+V(0,.064,.134),p+V(0,-.055,.114)],.032,5)
    cord("Bone",wrist,[c+V(.125*s,0,-.065),c+V(.15*s,-.094,.029),c+V(.06*s,-.098,.112)],.045)

def prop(x,y=0,z=0):
    return center+V(x,y,z)
cord("Staff","Relic",[prop(-1.48),prop(2.92)],.082,9)
for x in [-1.4,-.76,-.26,.26,.76,1.68,1.89,2.37,2.65]:
    cord("Trim","Relic",[prop(x-.04),prop(x+.04)],.115,8)
part("Steel","Relic",spike,prop(-1.38),prop(-1.86),.15)
for i in range(2):
    part("Lining","Relic",plate,[prop(1.8+i*.17,.04),prop(2,.12,-.53),prop(1.6-i*.36,.18,-1.24),prop(1.72,.08,-.42)],V(0,.05,0))
blade = [(2.45,-.34),(2.94,-.29),(3.21,.03),(3.32,.56),(3.21,1.12),(2.91,1.68),(2.34,2.12),
         (2.69,1.49),(2.84,.96),(2.8,.53),(2.58,.23),(2.31,.18)]
part("Steel","Relic",plate,[prop(x,.08-.12*z,z) for x,z in blade],V(0,.13,0))
cord("Edge","Relic",[prop(x,.105-.12*z,z) for x,z in blade[6:]],lambda u:.022+.038*u,6)
cord("Trim","Relic",[prop(x,.09-.12*z,z) for x,z in blade[:6]],.046,5)
part("Hood","Relic",spike,prop(2.69,0,0),prop(2.62,.04,-.62),.32,5)
part("Edge","Relic",spike,prop(2.72,.18,0),prop(2.65,.18,.32),.112,4)
bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
bm.transform(axes)
bmesh.ops.reverse_faces(bm,faces=bm.faces)
bmesh.ops.triangulate(bm,faces=bm.faces[:])
bm.to_mesh(mesh)
bm.free()

def smooth(t,a,b):
    u = max(0,min(1,(t-a)/(b-a)))
    return u*u*(3-2*u)
def rot(d,axis='Y'):
    return Matrix.Rotation(math.radians(d),4,axis)
T = Matrix.Translation
def around(p,r):
    return T(p) @ r @ T(-p)
def segment(a,b,c,d):
    src,dst = b-a,d-c
    turn = src.rotation_difference(dst).to_matrix().to_4x4()
    stretch = Matrix.Scale(dst.length/src.length,4,src.normalized())
    return T(c) @ turn @ stretch @ T(-a)

# The two wrists share the prop transform. Solve the elbows from both endpoints.
# 2026-12-08 (13): 준비 = 낫을 오른 어깨 뒤 높이 들어올림(날 끝이 등 뒤 위) → 베기 = 뒤 · 위에서 앞을 돌아 왼쪽 아래까지 약 285° 비스듬히 베어 넘김
REST  = dict(yaw=20, turn=10,  roll=10,  pitch=7,  grip=V(0,2.2,.91))
WIND  = dict(yaw=62, turn=92,  roll=60,  pitch=-6, grip=V(.4,2.8,.24))
SWING = dict(yaw=-118,turn=-195,roll=-18, pitch=16, grip=V(.02,1.98,.86))
SETTLE= dict(yaw=-70, turn=-150,roll=2,   pitch=8,  grip=V(0,2.1,.9))
def key(name, w, u, s):
    return REST[name]+(WIND[name]-REST[name])*w+(SWING[name]-WIND[name])*u+(SETTLE[name]-SWING[name])*s
def poses(t):
    wind = smooth(t,0,.11)
    u = smooth(t,.105,.465)
    u = u*u*(1.6-.6*u)               # 무겁게 출발해 가운데서 빨라짐
    settle = smooth(t,.46,.92)
    yaw = key("yaw",wind,u,settle)
    torso = around(hip,rot(yaw) @ rot(key("pitch",wind,u,settle)+10*math.sin(u*math.pi),'X'))
    turn = rot(key("turn",wind,u,settle))
    # 손 자리는 몸 둘레를 따라 돌게: 가운데에서 앞으로 둥글게 부풂
    grip = rot(yaw) @ (key("grip",wind,u,settle)+V(0,.12,.3)*math.sin(u*math.pi))
    propMotion = T(grip) @ turn @ rot(key("roll",wind,u,settle),'Z') @ T(-center)
    m = {"Spine":torso, "Hood":T(torso@neck) @ rot(yaw*.32) @ rot(-24+6*u,'X') @ T(-neck),
         "Relic":propMotion}
    cloak = around(hip,rot(30+20*wind-150*smooth(t,.18,.62)+62*smooth(t,.62,1.08)) @ rot(9,'X'))
    hem = V(0,.83,-.16)
    m["Mantle"] = cloak
    m["Hem"] = T(cloak@hem) @ rot(25-115*smooth(t,.25,.72)+61*smooth(t,.72,1.1)) @ rot(18,'X') @ T(-hem)
    for k,(a,b,c) in arms.items():
        start,end = torso@a,propMotion@c
        axis = (end-start).normalized()
        pole = rot(yaw) @ V(1 if k=="R" else -1,-1,-.23)
        bend = (pole-axis*pole.dot(axis)).normalized()
        length = (end-start).length
        mid = (start+end)*.5+bend*math.sqrt(max(.012,.7**2-(length*.5)**2))
        m["Shoulder"+k] = segment(a,b,start,mid)
        m["Elbow"+k] = segment(b,c,mid,end)
        m["Wrist"+k] = propMotion
        reach[k] = max(reach.get(k,0), length)
    return m
reach = {}

for frame in range(67):
    scene.frame_set(frame)
    transforms = poses(frame/60)
    world = {b.name:axes @ transforms[b.name] @ axes.inverted() @ b.matrix_local for b in data.bones}
    for p in rig.pose.bones:
        local = world[p.name]
        if p.parent:
            local = p.parent.bone.matrix_local @ world[p.parent.name].inverted() @ local
        p.matrix_basis = p.bone.matrix_local.inverted() @ local
        for channel in ("location","rotation_quaternion","scale"):
            p.keyframe_insert(data_path=channel,frame=frame)
rig.animation_data.action.name = "ReaperSweep"
scene.frame_set(0)
obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(Path(lib["OUT"]).parent/"ReaperSweep.fbx"),use_selection=True,
    apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,
    object_types={'ARMATURE','MESH'},bake_anim=True,bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)

def ribbon(bm):
    uv = bm.loops.layers.uv.verify()
    prev = None
    for j in range(73):
        t = .11+.35*j/72
        point = poses(t)["Relic"] @ prop(3.22,-.03,.74)
        radial = V(point.x,0,point.z).normalized()
        row = [bm.verts.new(point+radial*w) for w in (-1.08,.44)]
        if prev:
            face = bm.faces.new((prev[0],prev[1],row[1],row[0]))
            for loop,coord in zip(face.loops,[((j-1)/72,0),((j-1)/72,1),(j/72,1),(j/72,0)]):
                loop[uv].uv = coord
        prev = row
    # A second UV band holds the narrow cut over the cast point as the figure fades.
    prev = None
    for j in range(33):
        u = j/32
        p = V(3.73-7.46*u,1.42+.42*u,.76+.3*math.sin(math.pi*u))
        row = [bm.verts.new(p+V(0,w,0)) for w in (-.61,.25)]
        if prev:
            face = bm.faces.new((prev[0],prev[1],row[1],row[0]))
            for loop,coord in zip(face.loops,[((j-1)/32,2),((j-1)/32,3),(u,3),(u,2)]):
                loop[uv].uv = coord
        prev = row
lib["build"]("fx_rev_sweep_trail",ribbon)
print("Sweep rig:",len(data.bones),"bones,",len(mesh.vertices),"vertices","max shoulder-hand",{k:round(v,3) for k,v in reach.items()},"(arm 1.4)")
for f in (0,7,16,22,28,40,66):
    tip = poses(f/60)["Relic"] @ prop(3.22,-.03,.74)
    print("frame",f,"blade tip",tuple(round(c,2) for c in tip))
