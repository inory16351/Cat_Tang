# Blender 5.x, -b --factory-startup -P hourglass.py -- <project root>
import bpy, math, sys
from pathlib import Path
from math import pi,cos,sin
root=Path(sys.argv[-1])
dest=root/'Game/Assets/Art/Props/LifeHourglass'
dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
palette=['171525','442631','803d38','ac743b','dda337','fed776','343352','366477','8dbfb2','a4323c','ffd062','685038','f6edce','95632d','693d2c','35232d']
tex=bpy.data.images.new('LifePalette',width=64,height=64)
tex.pixels=[v for y in range(64) for x in range(64) for v in [*(int(palette[x//4][i:i+2],16)/255 for i in (0,2,4)),1]]
tex.filepath_raw=str(dest/'LifePalette.png');tex.file_format='PNG';tex.save()
def start():
 global V,F,C
 V=[];F=[];C=[]
def lathe(rings,n=24,x=0,y=0,phase=0):
 base=len(V)
 for i,(z,r,c) in enumerate(rings):
  for a in range(n):
   t=phase+(a+.5)*2*pi/n
   V.append((x+cos(t)*r,y+sin(t)*r,z))
   if i:
    k=base+i*n+a;j=base+i*n+(a+1)%n
    F.append((k-n,j-n,j,k));C.append(c)
def finish(name,z=0):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata(V,[],F);mesh.update()
 uv=mesh.uv_layers.new()
 for p,c in zip(mesh.polygons,C):
  for idx in p.loop_indices: uv.data[idx].uv=((c+.5)/16,.5)
 mat=bpy.data.materials.new(name);mat.use_nodes=True
 nodes=mat.node_tree.nodes
 tx=nodes.new('ShaderNodeTexImage');tx.image=tex
 bs=nodes.get('Principled BSDF');mat.node_tree.links.new(tx.outputs[0],bs.inputs['Base Color'])
 bs.inputs['Roughness'].default_value=.88
 if name=='Glass':bs.inputs['Alpha'].default_value=.21
 mesh.materials.append(mat)
 obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);obj.location.z=z
 print(name,len(F)*2)
start()
# stepped lacquered octagonal plinth with embossed brass feet
lathe([(0,.005,0),(0,1.22,0),(.06,1.32,1),(.13,1.32,0),(.18,1.29,4),(.21,1.22,3),(.29,1.22,2),(.31,1.25,0),(.36,1.25,4),(.40,1.16,5),(.4,.86,1),(.45,.82,4),(.47,.005,3)])
# open top, inlaid ring
lathe([(4.54,1,0),(4.54,1.24,1),(4.58,1.29,4),(4.61,1.29,0),(4.65,1.26,2),(4.72,1.26,2),(4.76,1.3,4),(4.8,1.26,5),(4.8,1.16,3),(4.79,1.13,0),(4.79,1.06,7),(4.81,.99,5),(4.78,.94,3),(4.54,1,1)])
for i in range(12):
 t=2*pi*i/12
 lathe([(4.79,.06,0),(4.83,.064,0),(4.85,.047,4),(4.86,.005,5)],6,1.115*cos(t),1.115*sin(t))
 lathe([(.16,.073,0),(.22,.074,3),(.26,.013,4)],6,1.22*cos(t),1.22*sin(t))
for i in range(3):
 t=pi/2+2*pi*i/3;x=1.105*cos(t);y=1.105*sin(t)
 lathe([(.39,.202,0),(.48,.212,3),(.53,.18,5),(.59,.16,0),(.75,.145,2),(.79,.174,4),(.86,.12,5),(1,.09,3),(2.18,.095,1),(2.25,.145,4),(2.31,.147,0),(2.5,.192,7),(2.69,.147,6),(2.74,.15,0),(2.8,.102,4),(4.11,.09,1),(4.23,.14,3),(4.28,.167,5),(4.36,.157,0),(4.54,.21,2),(4.59,.205,4)],8,x,y)
 lathe([(4.8,.13,0),(4.84,.156,3),(4.88,.1,5),(4.94,.112,9),(5,.005,2)],8,x,y)
for sign in (1,-1):
 rings=[(2.5+sign*z,r,c) for z,r,c in [(0,.1,0),(.055,.18,4),(.106,.2,1),(.128,.238,4),(.15,.214,5)]]
 lathe(rings if sign>0 else rings[::-1],16)
lathe([(4.50,.27,3),(4.61,.29,0),(4.66,.28,4),(4.68,.195,5),(4.71,.155,2),(4.73,.005,9)],16)
# Gear-toothed brass bezel, ivory minute track, riveted ribs. Keep the centre open.
def wedge(t,a,b,half,z,h,side,top,outer=1):
 base=len(V)
 for dz in [0,h]:
  for r,angle in [(a,-half),(b,-half*outer),(b,half*outer),(a,half)]:
   V.append((r*cos(t+angle),r*sin(t+angle),z+dz))
 for j,quad in enumerate([(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7),(3,2,1,0)]):
  F.append(tuple(base+v for v in quad));C.append(top if j==4 else side)
for i in range(24):
 t=i*pi/12
 wedge(t,.87,1.072,.129,4.77,.055,0,12)
 wedge(t,.887,.99 if i%2==0 else .95,.019 if i%2==0 else .012,4.825,.016,0,0)
 wedge(t,1.211,1.348,.078,4.627,.159,0,4,.67)
 wedge(t,1.214,1.343,.071,.145,.149,0,4,.7)
 if i%2==0:
  wedge(t,.91,1.01,.067,.399,.031,0,6)
 if i%6==0:
  wedge(t,.85,1.052,.029,4.845,.016,0,9)
for i in range(3):
 t=pi/2+2*pi*i/3
 for side in [-1,1]:
  # Articulated braces taper into the rim with stepped dark insets.
  for z,sign in [(.39,1),(4.56,-1)]:
   for k in range(4):
    u=k/4
    angle=t+side*(.135+u*.30)
    h=.035+.25*(1-u)**2
    wedge(angle,1.025,1.147,.042,min(z,z+sign*h),h,3,1,.98)
 x=1.105*cos(t);y=1.105*sin(t)
 for z in [1.01,2.12,2.84,4.02]:
  lathe([(z,.105,0),(z+.02,.134,0),(z+.065,.134,4),(z+.08,.109,5)],8,x,y)
 # Two dark flutes on the outside of each pillar
 for ang in [-.72,.72]:
  lathe([(.99,.021,0),(2.16,.021,6)],5,x+.086*cos(t+ang),y+.086*sin(t+ang))
  lathe([(2.83,.021,0),(4.06,.021,6)],5,x+.086*cos(t+ang),y+.086*sin(t+ang))
lathe([(4.57,.302,1),(4.631,.307,4),(4.65,.266,5)],16)
finish('Frame')
start()
profile=[(0,.105),(.15,.15),(.35,.30),(.64,.623),(.89,.814),(1.12,.915),(1.44,.923),(1.66,.843),(1.85,.68),(2.0,.40),(2.06,.01)]
lathe([(2.5+z,r,8) for z,r in [(-z,r) for z,r in profile[:0:-1]]+profile],24)
finish('Glass')
start()
lathe([(0,.055,10),(.13,.115,10),(.32,.24,10),(.61,.536,10),(.86,.731,10),(1.09,.847,10),(1.4,.864,10),(1.64,.781,10),(1.74,.693,10),(1.74,.001,10)],24)
finish('SandTop',2.50)
start()
lathe([(0,.26,10),(.135,.58,10),(.33,.765,10),(.56,.85,10),(.85,.85,10),(1.1,.761,10),(1.39,.553,10),(1.59,.321,10),(1.8,.004,10)],24)
finish('SandBottom',.51)
start()
lathe([(-1.99,.022,10),(0,.022,10)],8);finish('Stream',2.5)
tex.pack()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name('LifeHourglass.blend')))
bpy.ops.export_scene.fbx(filepath=str(dest/'LifeHourglass.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
