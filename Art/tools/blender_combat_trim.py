"""Blender 5.3 -b --factory-startup -P Art/tools/blender_combat_trim.py
Equipment in the original skinned mesh's bind space. One draw per piece via a
shared swatch strip. Coordinates below use X across, Y forward and Z up.
"""
import sys, math, struct, zlib
from pathlib import Path
import bpy, bmesh
from mathutils import Matrix
sys.path.insert(0, str(Path(__file__).resolve().parent))
import blender_kit_ch5_debris as kit

out = kit.ROOT/'Game/Assets/Resources/CombatTrim'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
swatches = dict(ink='271930', bronze='874327', brass='E68F32', light='FFDB78',
                ivory='FFF2BD', red='E32B30', wine='902036', hot='FF6925',
                violet='493579', blue='397B9C', teal='69DFEA', ice='D9FCFF',
                rose='FF6491', gold='F7BB4D', amethyst='9477D7', navy='262144')
for key in swatches:
    kit.MATS[key]=bpy.data.materials.new(key)

def palette():
    def chunk(tag, payload):
        return struct.pack('>I',len(payload))+tag+payload+struct.pack('>I',zlib.crc32(tag+payload))
    row=b'\0'+b''.join(bytes.fromhex(v)*8 for v in swatches.values())
    (out/'Enamel.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',128,8,8,2,0,0,0))+
                                   chunk(b'IDAT',zlib.compress(row*8))+chunk(b'IEND',b''))
palette()

def export(name, mirror=False):
    vertices=[]; faces=[]; roles=[]
    for ob in kit.PARTS:
        offset=len(vertices)
        for vert in ob.data.vertices:
            x,y,z=vert.co
            # FBX -Z forward / Y up. The Ch3 rig has a Z-up, centred source mesh.
            vertices.append((y,.5-z,x) if mirror else (x,-y,z))
        for face in ob.data.polygons:
            faces.append(tuple(offset+i for i in face.vertices))
            roles.append(list(swatches).index(ob.data.materials[face.material_index].name))
    for ob in kit.PARTS: bpy.data.objects.remove(ob,do_unlink=True)
    kit.PARTS.clear()
    data=bpy.data.meshes.new(name+'_Mesh')
    data.from_pydata(vertices,[],faces)
    uv=data.uv_layers.new()
    for p,k in zip(data.polygons,roles):
        for i in p.loop_indices: uv.data[i].uv=((k+.5)/len(swatches),.5)
    bm=bmesh.new(); bm.from_mesh(data)
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    assert min(f.calc_area() for f in bm.faces)>1e-10
    bm.to_mesh(data); bm.free(); data.update()
    ob=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(ob)
    bpy.context.view_layer.objects.active=ob
    ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,object_types={'MESH'},
        mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
    print(name,len(data.polygons),'triangles')
    bpy.data.objects.remove(ob,do_unlink=True)

pi=math.pi
def plate(points,depth,t,face,edge='ink'):
    kit.place(kit.poly('enamel',points,-t/2,t/2,face,side=edge),(0,depth,0),(pi/2,0,0))
    # Camera-facing enamel on a dark metal backing.
    if edge!=face:
        kit.place(kit.poly('inlay',points,-.002,.002,face),(0,depth+t/2,0),(pi/2,0,0))

def jewel(x,y,z,w,h,role='teal'):
    for s,dy,col in [(1,0,'gold'),(.74,.008,role)]:
        plate([(x-w*s,z),(x,z+h*s),(x+w*s,z),(x,z-h*s)],y+dy,.012,col,'navy')
    plate([(x-w*.55,z),(x,z+h*.61),(x,z)],y+.019,.004,'ice','ice')

def ornament(x,y,z,r,tilt):
    i=len(kit.PARTS)
    kit.cyl('rim',(0,0,0),r,.035,'bronze',16)
    kit.cyl('bezel',(0,0,.018),r*.94,.02,'light',16)
    kit.cyl('recess',(0,0,.03),r*.74,.012,'wine',16)
    kit.ring('dial',r*.68,r*.075,.037,.006,'brass',16)
    kit.cyl('pivot',(0,0,.047),r*.18,.017,'ivory',8)
    for a in (0,pi*.72):
        kit.box('hand',(r*.32*math.sin(a),r*.32*math.cos(a),.047),(r*.12,r*.59,.01),'ivory',(0,0,-a),False)
    kit.transform_since(i,(x,y,z),(tilt,0,0))

def outlaw():
    # Open brass winding key, slung diagonally across the back.
    kit.beam('arbor',(-.07,-.115,.52),(.31,-.208,.823),.056,.053,'bronze',False)
    kit.beam('spine',(-.05,-.135,.53),(.31,-.216,.823),.028,.051,'gold',False)
    for x,z in [(.25,.87),(.358,.756)]:
        kit.ring('winding key',.088,.041,-.025,.05,'bronze',12,(x,-.208,z),(-.73,0,0))
        kit.ring('polished lip',.084,.031,-.032,.064,'light',12,(x,-.208,z),(-.73,0,0))
    ornament(.304,-.208,.813,.049,-.73)
    export('Outlaw')

def bomber():
    # The glass head is hidden by its lid in a high camera. Inlay the same
    # hourglass on a brass cap, leaving the fuse free.
    kit.cyl('collar',(0,0,.853),.15,.037,'bronze',16)
    kit.ring('cast rim',.158,.025,.854,.04,'brass',16)
    kit.ring('lip',.153,.014,.896,.009,'light',16)
    kit.cyl('ceramic',(0,0,.889),.135,.02,'wine',16)
    for s in (-1,1):
        kit.poly('sand',[(-.09,.083*s),(.09,.083*s),(0,0)],.900,.909,'ivory')
        kit.box('rail',(0,.092*s,.91),(.191,.013,.012),'gold',bevel=False)
        kit.cyl('pin',(.124*s,0,.903),.013,.012,'light',8)
    for i in range(8):
        a=pi*i/4
        kit.box('cage',(.149*math.cos(a),.149*math.sin(a),.84),(.026,.025,.081),'gold',(0,0,a),False)
    kit.transform_since(0,(.033,.055,-.025))
    export('Bomber')

def brute():
    for s in (-1,1):
        i=len(kit.PARTS)
        for r,z,role in [(.18,0,'bronze'),(.173,.027,'gold'),(.15,.048,'ink'),(.138,.062,'wine')]:
            kit.cyl('pauldron',(0,0,z),r,.04,role,12)
        kit.ring('inset',.117,.018,.083,.012,'brass',12)
        for j in range(6):
            a=j*pi/3
            kit.cyl('rivet',(.153*math.cos(a),.153*math.sin(a),.056),.014,.02,'light',6)
        kit.poly('pendulum',[(-.014,.09),(.014,.09),(.014,-.05),(-.014,-.05)],.087,.1,'light')
        kit.cyl('bob',(0,-.045,.104),.049,.019,'gold',8)
        kit.cyl('glint',(0,-.045,.115),.028,.012,'ivory',8)
        kit.transform_since(i,(s*.277,0,.69),(-.25,s*.48,0))
    export('Brute')

def facet(x,y,z,dx,dz,w,role='teal'):
    # Chiselled three-colour glass vanes, with a gilded ferrule.
    m=math.hypot(dx,dz)
    u,v=dz*w/m,-dx*w/m
    def p(t,b,d):return (x+dx*t+b*u,y+d,z+dz*t+b*v)
    verts=[p(0,0,0),p(.36,1,0),p(.36,-1,0),p(1,0,0),p(.42,0,w*.63),p(.42,0,-w*.63)]
    kit.mesh('cut crystal',verts,[(0,1,4),(1,3,4),(3,2,4),(2,0,4),(1,0,5),(3,1,5),(2,3,5),(0,2,5)],
             ['blue','ice',role,'violet','violet',role,'ice','blue'])
    kit.beam('socket',p(-.12,0,0),p(.18,0,0),w*1.25,w*1.2,'gold',False)

def mirror_set():
    # Raised crest is visible above the shield even during the wind-up.
    # 2026-12-15 검수: 전투 시점에서 안 보여 1.6배로 키우고 바깥쪽 파편을 한 쌍 더 둠
    for s in (-1,1):
        facet(.336+s*.105,.175,.53,s*.13,.3,.075)
        facet(.336+s*.19,.17,.49,s*.2,.17,.058,'ice')
    facet(.336,.184,.548,0,.39,.1,'rose')
    jewel(.336,.214,.57,.105,.122,'rose')
    export('Knight',True)
    for s in (-1,1):
        kit.beam('strap',(0,-.113,.49),(s*.225,-.154,.666),.045,.035,'gold',False)
        facet(s*.19,-.152,.626,s*.255,.32,.065)
        jewel(s*.22,-.15,.66,.047,.055,'rose')
    export('Blade',True)
    for s in (-1,0,1):
        facet(.255,-.126,.6,.11+s*.167,.385-.07*abs(s),.052)
    kit.beam('clasp',(0,-.112,.485),(.255,-.13,.62),.048,.04,'gold',False)
    jewel(.255,-.123,.62,.065,.081,'rose')
    export('Shooter',True)
    # 2026-12-15 검수: 몸보다 큰 원이 공격 예고처럼 보여 등 뒤 지름 0.54로 축소
    R,cy,cz=.27,-.2,.7
    for i in range(8):
        a=i*pi/4
        kit.arc('broken halo',R,.034,.04,a+.09,a+pi/4-.09,'gold',loc=(0,cy,cz),rot=(-.79,0,0),n=5)
        x,y=R*.97*math.cos(a),R*.97*math.sin(a)
        kit.cyl('inset',(x,cy+y*.704,cz-y*.71),.028,.05,'teal',6,(-.79,0,0))
    for s in (-1,1):kit.beam('arch foot',(s*.1,-.09,.48),(s*.185,-.075,.56),.04,.04,'gold',False)
    export('Mage',True)
    for i in (-1,0,1):
        a=i*.39
        x,z=.17,.83
        facet(x,-.037,z,.104+.33*math.sin(a),.34*math.cos(a),.055,'rose' if i==0 else 'teal')
    jewel(.17,.049,.851,.063,.082,'rose')
    export('Trickster',True)

outlaw()
bomber()
brute()
mirror_set()
