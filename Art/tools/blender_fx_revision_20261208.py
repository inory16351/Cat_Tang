"""Approved reaper_summon_v1 / equinox_models_v1 -> separate articulated Unity meshes."""
import bpy, bmesh, math, os, json, random
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__))
ns = {"__file__": os.path.join(HERE, "blender_fx.py")}
source = open(ns["__file__"], encoding="utf-8").read()
exec(source[:source.index("\nSHAPES = [")], ns)
V, tube, spike, build = (ns[k] for k in ("V", "tube", "spike", "build"))
TAU = math.tau

def solid(bm, pts, depth=0.12, z=0):
    a = [bm.verts.new(V(x,y,z+depth/2)) for x,y in pts]
    b = [bm.verts.new(V(x,y,z-depth/2)) for x,y in pts]
    bm.faces.new(a); bm.faces.new(b[::-1])
    for i in range(len(a)):
        j=(i+1)%len(a); bm.faces.new((a[i],b[i],b[j],a[j]))

def loft(bm, rings, n=18, ragged=False):
    rows=[]
    for j,(y,rx,rz) in enumerate(rings):
        row=[]
        for i in range(n):
            a=i*TAU/n
            yy=y+(0.15*math.sin(i*4.3) if ragged and j==0 else 0)
            row.append(bm.verts.new(V(math.cos(a)*rx,yy,math.sin(a)*rz)))
        rows.append(row)
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    for a,b in zip(rows,rows[1:]):
        for i in range(n):
            k=(i+1)%n; bm.faces.new((a[i],a[k],b[k],b[i]))

def lower(bm):
    loft(bm,[(0.18,0.92,0.48),(0.65,0.73,0.40),(1.2,0.49,0.31),(1.85,0.47,0.29)],ragged=True)
    for k in range(7):
        a=k*TAU/7
        p=V(math.cos(a)*0.55,0.75,math.sin(a)*0.32)
        tip=V(math.cos(a)*1.05,0.08,math.sin(a)*0.58-0.2)
        spike(bm,p,tip,0.18,sides=3)

def upper(bm):
    loft(bm,[(1.55,0.47,0.29),(2.22,0.61,0.34),(2.53,0.78,0.34),(2.73,0.34,0.26)],14)
    for s in (-1,1):
        tube(bm,[V(s*.56,2.49,0),V(s*.8,2.17,.24),V(s*.10,2.17+s*.14,.52)],lambda u:.26*(1-u)+.11,7)
        solid(bm,[(s*.25,2.65),(s*.88,2.46),(s*1.03,2.56),(s*.5,2.86)],.2,-.02)

def hood(bm):
    solid(bm,[(-.56,2.63),(-.68,3.12),(-.43,3.6),(-.1,3.75),(.43,3.48),(.62,2.88),(.43,2.59)],.55,0)

def face(bm):
    solid(bm,[(-.36,2.76),(-.43,3.13),(-.23,3.46),(0,3.54),(.3,3.30),(.38,2.85),(0,2.69)],.025,.298)

def eyes(bm):
    for s in (-1,1):
        x=s*.16
        solid(bm,[(x-.055,3.13),(x-.035,3.29),(x+.04,3.22),(x+.025,3.10)],.025,.327)

def lining(bm):
    for s in (-1,1):
        solid(bm,[(s*.1,.45),(s*.62,.28),(s*.42,1.28),(s*.16,1.7)],.035,.315)

def hands(bm):
    for s in (-1,1):
        y=2.17+s*.14
        tube(bm,[V(s*.12,y,.50),V(s*.045,y+.04,.59)],.11,7)
        for i in range(4):
            yy=y-.08+i*.05
            tube(bm,[V(s*.09,yy,.59),V(-s*.035,yy+.015,.65),V(-s*.055,yy-.01,.56)],.024,5)

def shaft(bm):
    tube(bm,[V(.03,.78,.54),V(.03,4.15,.54)],.058,8)
    for i in range(8):
        y=2.5+i*.10
        tube(bm,[V(.03+.068*math.cos(a),y+.025*math.sin(a),.54+.068*math.sin(a)) for a in [k*TAU/12 for k in range(13)]],.018,4)

def blade(bm):
    solid(bm,[(-.23,4.10),(.15,4.42),(.66,4.44),(1.18,4.15),(1.66,3.69),(1.96,3.12),(1.47,3.66),(.88,4.0),(.28,4.08),(-.16,3.96)],.10,.54)

def edge(bm):
    tube(bm,[V(x,y,.602) for x,y in [(.14,4.11),(.45,4.10),(.88,4.03),(1.25,3.83),(1.63,3.45),(1.96,3.12)]],lambda u:.028*(1-u)+.006,4)

def sun(bm):
    bmesh.ops.create_icosphere(bm,subdivisions=2,radius=.55)

def sunspots(bm):
    temp=bmesh.new(); bmesh.ops.create_icosphere(temp,subdivisions=2,radius=.555)
    rnd=random.Random(41)
    for f in temp.faces:
        if rnd.random()<.32:
            bm.faces.new([bm.verts.new(v.co.copy()) for v in f.verts])
    temp.free()

def rays(bm):
    for k in range(12):
        a=k*TAU/12
        r=.91+(k%3)*.055
        pts=[(.48*math.cos(a-.16),.48*math.sin(a-.16)),(r*math.cos(a+.025),r*math.sin(a+.025)),(.48*math.cos(a+.16),.48*math.sin(a+.16))]
        solid(bm,pts,.14)

def crescent(bm):
    R=.73;r=.63;d=.40
    x=(R*R-r*r+d*d)/(2*d);y=math.sqrt(R*R-x*x)
    ao=math.atan2(y,x);ai=math.atan2(y,x-d)
    pts=[]
    for k in range(45):
        a=ao+(TAU-2*ao)*k/44;pts.append((-R*math.cos(a),R*math.sin(a)))
    for k in range(39):
        a=(TAU-ai)-(TAU-2*ai)*k/38;pts.append((-(d+r*math.cos(a)),r*math.sin(a)))
    solid(bm,pts,.20)

def craters(bm):
    for x,y,r in [(.48,.05,.13),(.46,.35,.085),(.39,-.33,.1),(.59,-.12,.055),(.18,.55,.05)]:
        solid(bm,[(x+math.cos(k*TAU/10)*r,y+math.sin(k*TAU/10)*r) for k in range(10)],.012,.109)

def crater_rims(bm):
    for x,y,r in [(.48,.05,.13),(.46,.35,.085),(.39,-.33,.1)]:
        tube(bm,[V(x+math.cos(k*TAU/14)*r,y+math.sin(k*TAU/14)*r,.119) for k in range(15)],.012,4)

def solar_flare(bm):
    uv=bm.loops.layers.uv.verify()
    for k in range(7):
        a=k*TAU/7
        rows=[]
        for j in range(19):
            u=j/18
            theta=a+u*.72
            radius=.59+math.sin(math.pi*u)*(.48+(k%3)*.07)
            c=V(math.cos(theta)*radius,math.sin(theta)*radius,.20*math.sin(u*TAU+k))
            side=V(math.cos(theta),math.sin(theta),.15).normalized()
            width=.065*math.sin(math.pi*u)**.7+.002
            rows.append([bm.verts.new(c+side*width),bm.verts.new(c-side*width)])
        for j,(p,q) in enumerate(zip(rows,rows[1:])):
            face=bm.faces.new((p[0],p[1],q[1],q[0]))
            for loop,coord in zip(face.loops,[(j/18,0),(j/18,1),((j+1)/18,1),((j+1)/18,0)]):loop[uv].uv=coord

shapes=[('reaper_lower',lower),('reaper_upper',upper),('reaper_hood',hood),('reaper_face',face),('reaper_eyes',eyes),('reaper_lining',lining),('reaper_hands',hands),('reaper_shaft',shaft),('reaper_blade',blade),('reaper_edge',edge),('sun_core',sun),('sun_spots',sunspots),('sun_rays',rays),('moon_body',crescent),('moon_craters',craters),('moon_rims',crater_rims),('solar_flare',solar_flare)]
for name,fn in shapes: build('fx_rev_'+name,fn)
report={name:{'vertices':len(bpy.data.objects['fx_rev_'+name].data.vertices),'faces':len(bpy.data.objects['fx_rev_'+name].data.polygons)} for name,_ in shapes}
with open(os.path.join(HERE,'specs','fx_revision_models_20261208.json'),'w',encoding='utf-8') as f:json.dump(report,f,indent=2)
print('REVISION MODELS DONE',len(shapes))
