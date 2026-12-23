"""Blender -b --factory-startup -P Art/tools/blender_fx_boss_volume.py
Local coordinates below are Unity metres. U runs along the flow, V marks the crest.
"""
from math import sin, cos, pi, tau, sqrt, radians
from pathlib import Path
import runpy
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2] / 'Art/compare/action_20261221/stage/fx3'
OUT = ROOT / 'Meshes'
OUT.mkdir(exist_ok=True, parents=True)
# Reuse the actual Moby exporter, never its production output directory.
export = runpy.run_path(str(Path(__file__).with_name('blender_fx_moby_glass.py')))['export']
export.__globals__['OUT'] = OUT
bpy.ops.wm.read_factory_settings(use_empty=True)
gallery = []
verts, faces, uv = [], [], []


def add(x, y, z, u, v):
    verts.append((-x, -z, y))
    uv.append((u, v))
    return len(verts) - 1


def finish(name, scale=(1, 1, 1), clock=False, smooth=False):
    # Orient every closed section consistently (including mirrored port wake).
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in verts]
    for f in faces:
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.verts.index_update()
    fs = [tuple(v.index for v in f.verts) for f in bm.faces]
    assert all(e.is_manifold for e in bm.edges), name
    bm.free()
    export('fx_bv_' + name, verts, fs, uv, smooth)
    obj = bpy.context.object
    gallery.append((name, obj, scale, clock))
    verts.clear()
    faces.clear()
    uv.clear()


def loft(n, profile, sample):
    base = len(verts)
    m = len(profile)
    for i in range(n + 1):
        u = i / n
        for j, params in enumerate(profile):
            x, y, z, v = sample(u, *params)
            k = add(x, y, z, u, v)
            if i:
                h = k + 1 if j < m - 1 else k - j
                faces.append((k-m, h-m, h, k))
    faces.extend((tuple(range(base, base+m)), tuple(range(base+n*m, base+n*m+m))))


def circle(n):
    return [(cos(tau*i/n), sin(tau*i/n)) for i in range(n)]


def radial(a, r, y, v):
    return r*sin(a), y, r*cos(a), v


def beam():
    for name, sides in [('core', 12), ('shell', 20)]:
        def tube(u, x, y):
            s = .5 * min(1, (.001+u)*30, (1.001-u)*16)**.54
            if name == 'shell':
                s *= .97 + .03*sin(31*u+2*x)
            return s*x, s*y, u, .5+.5*y
        loft(56, circle(sides), tube)
        finish(name, (1, 1, 5))
    def helix(u, x, y):
        a = -tau * (2.18*u + .04*sin(8*u))
        s = sin(pi*u)**.5 + .005
        r = .24 + .046*sin(21*u) + .132*x*s
        return r*cos(a)-.076*y*s*sin(a), r*sin(a)+.076*y*s*cos(a), u, .5+.48*x
    loft(104, circle(8), helix)
    finish('helix', (1.5, 1.5, 9))
    for i, length in enumerate((.9, .57, 1, .65, .78, .49, .96, .68, .56)):
        def fang(u, x, y):
            a = tau*i/9 + .23*u
            s = .005+sin(pi*u)**.65
            r = .13 + .34*u**1.55 + .07*s*x
            return r*cos(a)-.105*y*s*sin(a), r*sin(a)+.105*y*s*cos(a), length*u, .17+.81*u
        loft(6, circle(5), fang)
    finish('jaw')


# Barrel cross-section (2026-12-21 사용자: "파도 같지가 않아"): 가파른 앞면 위로 입술이 말려 넘어가고
# 입술 아래에 빈 굴이 생긴다. 가시 톱니는 뺐다 — 거품은 셰이더가 입술 위에 이어진 띠로 그린다.
CURL = [(-1.0, .0), (-.62, .08), (-.34, .24), (-.16, .46), (-.04, .68), (.08, .86), (.24, .98),
        (.4, .98), (.53, .88), (.58, .74), (.52, .64), (.4, .66), (.3, .62), (.22, .5), (.19, .34),
        (.22, .18), (.3, .05), (.18, .0), (-.4, .0)]
# x + = 바깥(가파른 앞면 · 말린 입술 쪽), x - = 완만한 등. 소용돌이만 안쪽으로 말린다(curl = -1).


def wave(name, angle=0, hand=1, curl=1):
    def crest(u, x, y):
        x *= curl
        env = (.003+sin(pi*u))**.5
        # 물마루 높이가 고르지 않게 두세 번 출렁인다.
        h = env * (.88+.09*sin(9*u+1.3)+.05*sin(23*u))
        if not angle:
            h *= (.3+1.05*u)
            r = .29 + .624*u**.72 + .34*x*env
            return hand*r, y*h, -u+.09*y*env, y
        r = (.97-.30*u if name == 'vortex' else .925-.045*u) + x*.22*env
        a = radians(angle)*(u-.5) + .1*y*env
        return radial(a, r, y*h, y)
    loft(72, CURL, crest)
    finish(name, (6, 2, 6) if angle else (2, 1.8, 6), smooth=True)


# 용오름 (2026-12-21 사용자: "소용돌이도 파도 보다는 물이 소용돌이 쳐서 모이는 용오름 느낌"):
# 높이 1 · 허리 반경 ~.94의 얇은 이중 벽 기둥. 바깥 벽은 바깥을, 안쪽 벽은 축을 봐서 뒷면 컬링으로도 앞 · 뒤 벽이 다 보인다.
# uv = (둘레 0~1, 높이 0~1) → 셰이더 kind 8이 둘레 · 높이로 감아 오르는 물줄기를 그린다.
# 파도 여러 벌 (2026-12-22 사용자: "파도도 좀 여러버전으로 만들어서 더 사실적인 파도 느낌"):
#  _b = 높고 속이 빈 말림(입술이 앞으로 멀리 떨어짐), _c = 부서지며 흘러내리는 물마루(말림 없이 둥근 머리 + 앞면 거품),
#  _d = 앞뒤 두 줄 물마루. 길이를 따라 높이 · 입술이 고르지 않게 출렁이고 겉면에 잔물결.
PLUNGE = [(-1.0, .0), (-.66, .06), (-.4, .2), (-.2, .42), (-.06, .66), (.06, .86), (.2, 1.0), (.38, 1.04),
          (.56, .98), (.7, .82), (.74, .62), (.66, .5), (.5, .52), (.36, .5), (.26, .38), (.2, .22),
          (.22, .08), (.28, .0), (-.4, .0)]
SPILL = [(-1.0, .0), (-.6, .1), (-.32, .3), (-.12, .56), (.04, .78), (.18, .9), (.3, .94), (.42, .88),
         (.52, .72), (.6, .52), (.68, .3), (.74, .12), (.78, .0), (-.4, .0)]
DOUBLE = [(-1.0, .0), (-.78, .16), (-.62, .4), (-.5, .52), (-.38, .46), (-.26, .4), (-.1, .56), (.06, .8),
          (.2, .96), (.36, 1.0), (.5, .9), (.58, .74), (.54, .6), (.42, .6), (.32, .5), (.28, .3), (.32, .1),
          (.36, .0), (-.4, .0)]


def wave2(name, prof, seed, angle=0, hand=1, curl=1):
    def crest(u, x, y):
        x *= curl
        env = (.003+sin(pi*u))**.5
        # 길이를 따라 고르지 않은 높이 · 입술 길이 + 겉면 잔물결
        h = env * (.84+.1*sin(7*u+seed)+.06*sin(19*u+2*seed)+.03*sin(41*u+seed*3))
        lip = 1 + .18*sin(5*u+seed*1.7)*y
        rip = .018*sin(63*u+9*y+seed)*env
        x = x*lip + rip
        if not angle:
            h *= (.3+1.05*u)
            r = .29 + .624*u**.72 + .34*x*env
            return hand*r, y*h + rip, -u+.09*y*env, y
        r = .925-.045*u + x*.22*env
        a = radians(angle)*(u-.5) + .1*y*env
        return radial(a, r, y*h + rip, y)
    loft(96, prof, crest)
    finish(name, (6, 2, 6) if angle else (2, 1.8, 6), smooth=True)


def spout_r(h):
    return 1 + .34*(1-h)**3 + .2*h**4 - .12*sin(pi*h)


def spout():
    m = 18
    prof = [(j/m, 1) for j in range(m+1)] + [(1-j/m, -1) for j in range(m+1)]
    def wall(u, h, side):
        r = spout_r(h) + .025*side
        return radial(tau*u, r, h, h)
    loft(96, prof, wall)
    finish('spout', smooth=True)
    # 바닥에서 기둥으로 감겨 오르는 물줄기 (1.4바퀴, 넓은 밑동 → 기둥 벽)
    def arm(u, x, y):
        a = tau*1.4*u
        th = .07*((.02+sin(pi*u))**.5)
        r = spout_r(u)*(1.55 - .5*u**.6) + x*th
        px, py, pz, _ = radial(a, r, .96*u + y*th, 0)
        return px, py, pz, .5+.48*x
    loft(110, circle(6), arm)
    finish('spout_arm', smooth=True)


def crown():
    for i, height in enumerate((.82, .42, .93, .64, .49, 1, .58, .77, .37, .69)):
        a = i*tau/10+.106*sin(i*29)
        def jet(u, x, y):
            s = .006+(1-u)**.68*(.64+.36*sin(4*u+.35))
            r = .22 + (.63+.12*cos(i*31))*u**1.6 + .123*y*s
            theta = a + .23*u + .345*x*s
            return radial(theta, r, height*(1.62*u-.64*u*u)+.055*y*s, u)
        loft(12, circle(7), jet)
        def fork(u, x, y):
            s = .002+sin(pi*u)**.71
            return radial(a+.115+.31*u+.054*s*x, .37+.36*u+.049*s*y,
                          height*(.63+.29*u)+.052*y*s, .62+.38*u)
        loft(6, circle(5), fork)
    finish('crown')
    loft(7, circle(7), lambda u,x,y: (x*(.003+.345*sin(pi*u)**.7*(1-u*.67)),
                                       u-.5, y*(.003+.33*sin(pi*u)**.7*(1-u*.67))+.17*u*u, u))
    finish('drop')
    # Branches have a lenticular cross-section and pinch out at both ends.
    for i, length in enumerate((.91, .48, .78, 1, .59, .72, .4)):
        a = i*2.4+.43*sin(i*7)
        for branch in (0, 1):
            def vein(u, x, y):
                s = .001+sin(pi*u)**.65
                r = (.09+u*.91 if not branch else .49+u*.37)*length
                bend = .043*sin(r*23+i)+.029*sin(51*r)
                return radial(a+bend+.23*u*branch+.066*x*s*(1-.48*branch),
                              r, .04+.035*y*s, .5+.5*y)
            loft(16, circle(4), vein)
    finish('veins')


def clockwork():
    # Cut teeth from a short broken segment, no intact circular silhouette.
    for j in range(6):
        def cog(u,x,y):
            a = (j+u)*.197-.59
            r = .8+.085*x+.108*max(0,x)*min(1, 5*u, 5-5*u)
            return radial(a, r, y*.053, .46+.42*x)
        loft(5, [(-1,-1), (1,-1), (1,1), (-1,1)], cog)
    finish('cog', clock=True)
    # Two snapped hands share this notched, bevelled extrusion.
    outline = [(-.063,0),(-.01,.058),(.07,.022),(.044,.62),(.112,.66),
               (0,1),(-.081,.71),(-.041,.67)]
    for side in (-1, 1):
        for x,z in outline:
            add(x,.03*side,z,z,.61)
    n = len(outline)
    faces.extend((tuple(range(n)), tuple(range(n,2*n))))
    for i in range(n):
        j = (i+1)%n
        faces.append((i,j,j+n,i+n))
    finish('hand', clock=True)


def panes():
    # Irregular Voronoi cells in an azimuthal disc, projected onto a hemisphere.
    sites = [Vector((sqrt((i+.46)/16)*cos(i*2.4), sqrt((i+.46)/16)*sin(i*2.4)))
             for i in range(16)]
    for idx, center in enumerate(sites):
        poly = [Vector(p) for p in circle(72)]
        for b in sites:
            if b == center:
                continue
            mid, normal = (center+b)/2, b-center
            clipped = []
            for p,q in zip(poly, poly[1:]+poly[:1]):
                a, d = (p-mid).dot(normal), (q-mid).dot(normal)
                if a < 0:
                    clipped.append(p)
                if a*d < 0:
                    clipped.append(p.lerp(q, a/(a-d)))
            poly = clipped
        rim = []
        for p,q in zip(poly,poly[1:]+poly[:1]):
            count = max(1, round((p-q).length*12))
            for j in range(count):
                v = p.lerp(q,j/count)
                if j:
                    v += Vector((.013*sin(v.y*48), .017*cos(v.x*39)))
                rim.append(v)
        n = len(rim)
        def vertex(p, r, border=False):
            t = p.length*pi/2
            k = sin(t)*r/max(p.length, 1e-6)
            return add(k*p.x,r*cos(t),k*p.y,.5+.48*p.x,1 if border else .42+.38*p.y)
        for radius in (1,.972):
            hub = vertex(center,radius)
            for step in range(1,6):
                start = len(verts)
                for p in rim:
                    vertex(center.lerp(p,step/5),radius,step==5)
                for i in range(n):
                    a,b = start+i,start+(i+1)%n
                    faces.append((hub,a,b) if step==1 else (a-n,b-n,b,a))
        for i in range(n):
            a,b = 1+n*4+i, 1+n*4+(i+1)%n
            faces.append((a,b,b+5*n+1,a+5*n+1))
        finish('pane_%02d'%idx, clock=True)


beam()
wave('vortex', 46, curl=-1)
wave('port', hand=-1)
wave('starboard')
wave('breaker', 106)
crown()
spout()
for tag, prof, seed in (('b', PLUNGE, 1.3), ('c', SPILL, 2.9), ('d', DOUBLE, 4.4)):
    wave2('breaker_'+tag, prof, seed, 106)
    wave2('port_'+tag, prof, seed+.7, hand=-1)
    wave2('starboard_'+tag, prof, seed+1.9)
clockwork()
panes()

def paint(clock):
    mat = bpy.data.materials.new('amethyst' if clock else 'lagoon')
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    link = mat.node_tree.links.new
    bs = nodes.get('Principled BSDF')
    bs.inputs['Metallic'].default_value = .24
    bs.inputs['Roughness'].default_value = .23
    tex = nodes.new('ShaderNodeTexCoord')
    split = nodes.new('ShaderNodeSeparateXYZ')
    link(tex.outputs['UV'],split.inputs[0])
    ramp = nodes.new('ShaderNodeValToRGB')
    link(split.outputs['Y'],ramp.inputs[0])
    colors = ([(0,(.055,.01,.14)),(.6,(.42,.14,.53)),(.94,(.81,.16,.57)),(1,(1,.66,.97))]
              if clock else [(0,(.009,.055,.12)),(.45,(.01,.32,.5)),(.87,(.21,.81,1)),(1,(.84,1,1))])
    r = ramp.color_ramp
    r.elements.remove(r.elements[1])
    for t,c in colors:
        (r.elements.new(t) if t else r.elements[0]).color = (*c,1)
    link(ramp.outputs[0],bs.inputs['Base Color'])
    return mat


def preview():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 2
    scene.cycles.max_bounces = 1
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1450, 1450
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.51,.58,.74)
    bpy.ops.object.camera_add(location=(0,-15,25.980762), rotation=(pi/6,0,0))
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 27.3
    bpy.ops.object.light_add(type='SUN',rotation=(.46,-.59,-.1))
    bpy.context.object.data.energy = 3.8
    bpy.context.object.data.angle = .15
    bpy.ops.mesh.primitive_plane_add(size=80)
    floor = bpy.data.materials.new('Ground')
    floor.use_nodes = True
    floor.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value = (.27,.24,.32,1)
    bpy.context.object.data.materials.append(floor)
    mats = paint(False),paint(True)
    for i,(name,o,sz,clock) in enumerate(gallery):
        o.data.materials.append(mats[clock])
        x,y = (i%5-2)*5.35, (2.5-i//5)*4.4
        pts = [Vector((v.co.x*sz[0],v.co.y*sz[2],v.co.z*sz[1])) for v in o.data.vertices]
        if name == 'drop':
            o.rotation_euler.y = radians(54)
            pts = [o.rotation_euler.to_matrix()@p for p in pts]
        if name in ('helix','core','shell','starboard','port','hand'):
            o.rotation_euler.z = radians(58)
            pts = [o.rotation_euler.to_matrix()@p for p in pts]
        xx = [p.x for p in pts]
        yy = [.866025*p.y+.5*p.z for p in pts]
        k = min(4.05/(max(xx)-min(xx)),2.66/(max(yy)-min(yy)))
        z = .04-min(p.z for p in pts)*k
        o.scale = (k*sz[0], k*sz[2], k*sz[1])
        o.location = (x-k*(max(xx)+min(xx))/2,(y+.24-k*(max(yy)+min(yy))/2-.5*z)/.866025,z)
        bpy.ops.object.text_add(location=(x,(y-1.55)/.866025,.025))
        font = bpy.context.object.data
        font.body = name.upper()
        font.align_x = 'CENTER'
        font.size = .32
        font.space_character = 1.18
    scene.render.filepath = str(ROOT/'preview.png')
    bpy.ops.render.render(write_still=True)


preview()
