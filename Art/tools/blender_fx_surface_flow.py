"""Approved ground_flame_wave_v2 concept -> curved flame ribbons and continuous wave meshes.
Blender 5.3 background. Unity coordinates: +Y up; UV.x crosses a ribbon / circles a wave,
UV.y runs from root to tip / inside to outside. No capped walls or disconnected wave sectors.
"""
import math, os, sys, random
import bpy, bmesh
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
saved = sys.argv
sys.argv = [saved[0], '--', '__none__']
ns = {'__file__': os.path.join(HERE, 'blender_fx.py')}
exec(open(ns['__file__'], encoding='utf-8').read(), ns)
sys.argv = saved
build, V = ns['build'], ns['V']
TAU = math.tau

def grid(bm, points, uv_values, wrap=False):
    uv = bm.loops.layers.uv.verify()
    rows = [[bm.verts.new(p) for p in row] for row in points]
    for i in range(len(rows)-1):
        for j in range(len(rows[i])-1):
            ids = [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            f = bm.faces.new([rows[a][b] for a,b in ids])
            for loop, (a,b) in zip(f.loops, ids):
                loop[uv].uv = uv_values[a][b]

def ribbon(bm, angle, height, width, root_radius, bend, phase):
    points, coords = [], []
    for j in range(41):
        t = j/40
        a = angle + bend * t**1.3 + math.sin(t*math.pi*1.4+phase)*0.12*t
        radius = root_radius + 0.20*math.sin(t*math.pi) + 0.08*t
        center = V(math.sin(a)*radius, height*t**0.92, math.cos(a)*radius)
        tangent = V(math.cos(a), 0.12*math.sin(t*math.pi), -math.sin(a)).normalized()
        # A smooth tapered tip, narrow neck and broad but transparent root.
        half = width * (0.28 + 0.72*math.sin(math.pi*t)**0.65) * (1-t)**0.65 + 0.0003
        row, uv = [], []
        for k in range(5):
            u=k/4
            p=center+tangent*((u*2-1)*half)
            p += V(math.sin(a),0,math.cos(a))*math.sin(u*math.pi)*width*0.3
            row.append(p); uv.append((u,t))
        points.append(row); coords.append(uv)
    grid(bm, points, coords)

def crown(bm):
    rnd=random.Random(1208)
    for k in range(13):
        ribbon(bm,TAU*k/13+rnd.uniform(-0.10,0.10),rnd.uniform(0.5,1.18),
               rnd.uniform(0.055,0.105),rnd.uniform(0.76,1.0),rnd.uniform(0.35,0.85),rnd.random()*TAU)

def wisp(bm):
    # Standalone tongue centered at origin; one long S curve, no solid end caps.
    points, coords=[],[]
    for j in range(41):
        t=j/40; center=V(0.20*math.sin(t*math.pi*1.4),t*1.05,0.07*math.sin(t*TAU))
        half=(0.11*math.sin(t*math.pi)**0.7+0.018)*(1-t)**0.7+0.0002
        points.append([center+V((k/4*2-1)*half,0,math.sin(k/4*math.pi)*0.035) for k in range(5)])
        coords.append([(k/4,t) for k in range(5)])
    grid(bm,points,coords)

def wave(radius=1, xy=False, base=False):
    def shape(bm):
        points,coords=[],[]
        for i in range(193):
            u=i/192; a=u*TAU
            row,uv=[],[]
            for j in range(9):
                v=j/8
                r=radius*(0.72+0.28*v)
                y=(0.012+0.025*math.sin(v*math.pi))*(0.35 if base else 1)
                p=V(math.sin(a)*r,y,math.cos(a)*r)
                if xy: p=V(p.x,p.z,p.y)
                row.append(p); uv.append((u,v))
            points.append(row);coords.append(uv)
        grid(bm,points,coords)
    return shape

for name, fn in [('fx_flow_crown',crown),('fx_flow_wisp',wisp),
                 ('fx_flow_wave_xz',wave()),('fx_flow_wave_xy',wave(xy=True)),
                 ('fx_flow_ring_xy',wave(0.5,xy=True)),('fx_flow_base',wave(base=True))]:
    build(name,fn,smooth=True)
print('Flow surface meshes exported')
