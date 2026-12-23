"""Blender -b --factory-startup -P Art/tools/blender_fx_wave_astra.py
Local coordinates below are Unity metres. U runs along the flow, V marks the crest.

wave_concept.png | built-in imagegen prompt
Stylized concept art for Cat_Tang, a cel shaded action game's 3D water VFX modeling reference.
One clean sheet showing exactly three separate, isolated, long breaking waves, stacked vertically
with generous space between them, all from the SAME high orthographic 60 degrees looking down
toward a pale pastel pink and sky-blue tiled arena floor. Each travels toward bottom of page,
with some diagonal angle to reveal the side of the curl. Top: plunging breaker, hollow dark teal
barrel under a thick overhanging rolled lip. Middle: spilling breaker, low crest tumbling in
several staggered chunky cascades down a concave face. Bottom: double crest, a smaller second
wave rising just behind the big wave, separated by a trough. Every wave is a substantial wedge of
water with a broad gently rising back, deep scooped front face, uneven heights, one or two
collapsed sections, tapered fragmenting ends. Sharp cel shading, translucent sky glass cyan
water, deep teal planes and edge definition, faint rose reflections. Narrow broken white foam
tips ONLY with little scattered airborne beads and clumps. Geometry readable as a low poly game
model. No text, no UI, no characters, no scenery, no horizon, no broad white areas, no rings,
blades, hooks, ribbons or symmetric emblems.
"""
from math import sin, cos, pi, tau, radians, exp
from pathlib import Path
import runpy
from random import Random
from time import perf_counter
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


# Read the actual FBX transforms, not the axis-aligned box of a rotated object.
def limits(points):
    return [(min(axis), max(axis)) for axis in zip(*points)]


def read_fbx(path):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(path))
    obj, = bpy.context.selected_objects
    mesh = obj.data
    assert obj.matrix_world.translation.length < 1e-6
    bounds = limits(obj.matrix_world @ p.co for p in mesh.vertices)
    tex = limits(d.uv for d in mesh.uv_layers.active.data)
    tris = len(mesh.loop_triangles)
    print(path.stem, 'Unity XYZ', [(-b, -a) for a,b in bounds[:1]] +
          [bounds[2], (-bounds[1][1], -bounds[1][0])], 'UV', tex, 'tris', tris)
    # Bake import rotation for displaying all the meshes in the same frame.
    mesh.transform(obj.matrix_world)
    obj.matrix_world.identity()
    obj.rotation_euler = (0, 0, 0)
    return obj, bounds, tex, tris


def fit(bounds):
    # Fit the combined silhouette (spray included), preserving the original pivot.
    src = limits(verts)
    for i, p in enumerate(verts):
        verts[i] = tuple(a + (b-a)*(x-lo)/(hi-lo)
                         for x, (lo,hi), (a,b) in zip(p,src,bounds))


# Cross sections go from the trailing foot over the lip, back under it and
# through the trough to the leading foot. Last values are shader V, not Y:
# keep the shoulder blue, turn only the rolling edge to foam.
PLUNGE = [
    (0,0,0), (.09,.10,.24), (.16,.37,.43), (.25,.69,.55),
    (.40,.91,.63), (.52,1,.71), (.63,.96,.74), (.705,.83,.81),
    (.71,.66,.98), (.65,.61,.81), (.59,.75,.49), (.48,.72,.32),
    (.43,.54,.22), (.47,.27,.19), (.71,.105,.38), (1,0,0)]
SPILL = [
    (0,0,0), (.14,.14,.26), (.25,.43,.42), (.35,.79,.54),
    (.43,.97,.65), (.51,1,.72), (.56,.89,.76), (.60,.75,.84),
    (.64,.64,.98), (.58,.60,.70), (.52,.58,.36), (.51,.39,.21),
    (.74,.11,.37), (1,0,0)]
TWIN = [
    (0,0,0), (.07,.18,.33), (.13,.51,.64), (.20,.62,.80),
    (.26,.51,.98), (.22,.38,.49), (.21,.23,.25), (.34,.16,.19),
    (.43,.41,.38), (.50,.79,.52), (.60,1,.66), (.69,.96,.71),
    (.76,.79,.78), (.78,.61,.98), (.72,.55,.73), (.65,.66,.40),
    (.59,.49,.27), (.62,.24,.20), (.80,.09,.36), (1,0,0)]


def bell(x, center, width):
    return exp(-((x-center)/width)**2)


def make_wave(family, tag, target):
    bow = family != 'breaker'
    hand = -1 if family == 'port' else 1
    phase = {'e': .35, 'f': 2.8, 'g': 4.3}[tag] + (1.2*hand if bow else 0)
    rng = Random(family + tag)
    profile, n, edge = {'e': (PLUNGE, 35, 8), 'f': (SPILL, 40, 8),
                        'g': (TWIN, 28, 13)}[tag]
    pits = (.28+.058*cos(phase), .68+.07*sin(phase))
    if tag == 'f':
        pits = (.44+.052*cos(phase), .75+.043*sin(phase))

    def section(u, j):
        x, y, v = profile[j]
        a = tau*u
        peak = sin(2*a+phase)
        chop = sin(5*a-phase+.8*y) + .49*sin(11*a+phase+3*x)
        fall = bell(u,pits[0],.052) + .92*bell(u,pits[1],.064)
        height = (.91+.135*peak+.05*chop) * (1-.23*fall)
        if tag == 'g' and j <= 7:
            # Secondary crest breaks in the gaps of the main one.
            height = .81-.21*peak+.11*sin(4*a+phase)+.11*fall
            x *= 1+.075*sin(3*a+phase)
            if j == 4:
                v -= .18*max(0, sin(3*a+phase))
        elif abs(j-edge) <= 3:
            lip = (0, .24, .72, 1, .92, .4, .08)[j-edge+3]
            if tag == 'f':
                # Staggered tongues run down and out, a few almost to the floor.
                run = .43*fall+.15*(.5+.5*sin(5*a+phase))+.055*sin(11*a)
                y -= .85*run*lip
                x += .42*run*lip
                if j == 7:
                    v += .115*run
            else:
                roll = .31*fall+.045*chop+.055*sin(3*a+phase)
                y -= roll*lip
                x += (.056*peak+.022*chop+.055*fall)*lip
            v -= max(0, .07*sin(8*a+phase)+.045*cos(13*a))*lip
        # The toe runs ahead in broken pools where the crest collapses.
        if j == len(profile)-1:
            x += .084*fall+.048*chop
        elif j == 0:
            x += .047*sin(6*a+phase)+.036*cos(11*a)
        return x, y*height, v

    def project(u, x, y, v):
        # Unity local frame. Fold the wake out from the whale, keep the head
        # close to the hull and carry most of its height toward the stern.
        a = tau*u
        env = (.0003+sin(pi*u))**.48
        y *= (.30+.70*env)*(.88+.25*u if not bow else 1)
        width = env*(.97+.05*sin(3*a+phase)+.023*cos(7*a))
        drift = .031*sin(2*a+phase)+.018*sin(5*a-phase)
        if bow:
            center = .29+.624*u**.72
            r = center + .80*width*(x-.54+drift)
            return hand*r, y*env*(.42+.91*u), -u+.055*y*env, v
        r = .925-.045*u + .55*width*(x-.655+drift)
        r += .067*(1-env)*(.8+.2*cos(phase))
        theta = radians(106)*(u-.5)+.071*y*env
        return r*sin(theta), y*env, r*cos(theta), v

    loft(n, [(j,) for j in range(len(profile))],
         lambda u,j: project(u,*section(u,j)))

    # Disconnected five-sided foam lobes and swept, airborne beads. Project
    # from the lip itself so each particle follows its local flow and U.
    def fleck(u, j, size, air, cascade):
        x,y,_ = section(u,j)
        if cascade:
            # Fragments of the falling lip bridge the dark face to the wash.
            frac = rng.uniform(.35,.95)
            x += (.98-x)*frac
            y = y*(1-frac)+.11*frac
        elif air:
            x += rng.uniform(.085,.18)
            y += rng.uniform(-.09,.24)
        else:
            x += .017
            y += .025
        du = size*(.19 if bow else .245)*rng.uniform(.75,1.35)
        slant = rng.uniform(-.6,.6)*du
        length = size*rng.uniform(1.4,2.8)
        length = min(length, .78*y)
        def point(t, across, up, v):
            s = u + t*du + up*slant
            return add(*project(s,x+size*(across-.39*up),y+length*up,v)[:3],s,v)
        top = point(0,0,.74,.98)
        tip = point(0,.24,-1.15,.76 if air else .80)
        ring = [point(cos(k*tau/5),sin(k*tau/5),rng.uniform(-.16,.16),
                      rng.uniform(.89,.98)) for k in range(5)]
        for p,q in zip(ring,ring[1:]+ring[:1]):
            faces.extend(((p,q,top),(q,p,tip)))

    for i in range(32):
        j = 4 if tag == 'g' and i%4 == 0 else edge
        if i < 16:
            u = pits[i%2]+rng.uniform(-.073,.073)
        else:
            u = .1+.8*(i-16+rng.random())/16
        air = i%3 == 0 or i in (4,8,17)
        size = rng.uniform(.022,.047) if air else rng.uniform(.04,.079)
        fleck(u, j, size*(.67 if j == 4 else 1), air, i < 12 and j != 4)
    fit(target)
    finish(family+'_'+tag, smooth=True)


def build():
    sources = Path(__file__).resolve().parents[2]/'Game/Assets/Art/FX/Meshes'
    models = {}
    for family in ('breaker','port','starboard'):
        stem = 'fx_bv_'+family
        original, bounds, tex, _ = read_fbx(sources/(stem+'.fbx'))
        models[family] = [original]
        for tag in 'efg':
            make_wave(family, tag, bounds)
            bpy.data.objects.remove(gallery.pop()[1], do_unlink=True)
            obj, box, uv_box, count = read_fbx(OUT/(stem+'_'+tag+'.fbx'))
            error = max(abs(x-y) for p,q in zip(box+uv_box,bounds+tex)
                        for x,y in zip(p,q))
            assert count < 1500 and error < 1e-5, (count, error)
            models[family].append(obj)
    return models


def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.node_tree.nodes.clear()
    emit = mat.node_tree.nodes.new('ShaderNodeEmission')
    emit.inputs[0].default_value = (*color,1)
    output = mat.node_tree.nodes.new('ShaderNodeOutputMaterial')
    mat.node_tree.links.new(emit.outputs[0],output.inputs[0])
    return mat


def water():
    # Preview only. Approximate BossVolume kind 0 at t = 0, including its UV
    # foam threshold, Fresnel term, back-face culling and translucent foot.
    mat = material('Water', (0,0,0))
    nodes = mat.node_tree.nodes
    link = mat.node_tree.links.new
    def plug(sock, value):
        if isinstance(value, bpy.types.NodeSocket):
            link(value,sock)
        else:
            sock.default_value = value
    def op(mode, *values, clamp=False):
        n = nodes.new('ShaderNodeMath')
        n.operation = mode
        n.use_clamp = clamp
        for sock,value in zip(n.inputs,values):
            plug(sock,value)
        return n.outputs[0]
    def mix(a,b,weight,mode='MIX'):
        n = nodes.new('ShaderNodeMixRGB')
        n.blend_type = mode
        for sock,value in zip(n.inputs,(weight,a,b)):
            plug(sock,value)
        return n.outputs[0]
    def mul(a,b):
        return op('MULTIPLY',a,b)
    def plus(a,b):
        return op('ADD',a,b)
    def ramp(x,a,b):
        q = op('MULTIPLY_ADD',x,1/(b-a),-a/(b-a),clamp=True)
        return mul(mul(q,q),plus(3,mul(-2,q)))
    geo = nodes.new('ShaderNodeNewGeometry')
    def dot(vec):
        n = nodes.new('ShaderNodeVectorMath')
        n.operation = 'DOT_PRODUCT'
        link(geo.outputs['Normal'],n.inputs[0])
        plug(n.inputs[1],vec)
        return n.outputs['Value']
    uv_node = nodes.new('ShaderNodeSeparateXYZ')
    link(nodes.new('ShaderNodeTexCoord').outputs['UV'],uv_node.inputs[0])
    u,v = uv_node.outputs[0],uv_node.outputs[1]
    light = Vector((-.54,.36,.76))
    view = Vector((0,-.5,cos(pi/6)))
    shade = op('MULTIPLY_ADD',dot(light),.442,.558,clamp=True)
    rim = op('POWER',plus(1,mul(-1,op('ABSOLUTE',dot(view)))),2)
    spec = op('POWER',op('MAXIMUM',0,dot((light+view).normalized())),18)
    n = plus(op('SINE',plus(mul(u,41),mul(v,9))),op('SINE',plus(mul(u,97),mul(v,-5))))
    foam = ramp(plus(v,mul(.06,n)),.885,.965)
    c = mix((.015,.124,.20,1),(.02,.4,.6,1),plus(.08,mul(.92,mul(v,shade))))
    c = mix(c,(.22,.74,.93,1),mul(.48,mul(ramp(v,.55,.95),shade)))
    c = mix(c,(.45,.86,1,1),plus(mul(.26,rim),mul(.42,spec)),'ADD')
    c = mix(c,(.972,1.069,1.112,1),mul(.9,foam))
    alpha = plus(mul(ramp(v,0,.14),plus(plus(.5,mul(.3,v)),mul(.22,rim))),mul(.55,foam))
    # Premultiplied emission plus tinted transmission avoids stochastic
    # transparent/opaque path selection at low sample counts.
    opacity = op('MULTIPLY',alpha,plus(1,mul(-1,geo.outputs['Backfacing'])),clamp=True)
    blend = nodes.new('ShaderNodeAddShader')
    trans = nodes.new('ShaderNodeBsdfTransparent')
    link(plus(1,mul(-1,opacity)),trans.inputs[0])
    link(trans.outputs[0],blend.inputs[0])
    link(c,nodes.get('Emission').inputs[0])
    link(opacity,nodes.get('Emission').inputs[1])
    link(nodes.get('Emission').outputs[0],blend.inputs[1])
    link(blend.outputs[0],nodes.get('Material Output').inputs[0])
    return mat


def preview(models):
    start = perf_counter()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 8
    scene.cycles.max_bounces = 0
    scene.cycles.transparent_max_bounces = 12
    scene.cycles.min_transparent_bounces = 12
    scene.cycles.use_denoising = False
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_x, scene.render.resolution_y = 2048, 1280
    scene.render.resolution_percentage = 100
    bpy.ops.object.camera_add(location=(0,-15,30*cos(pi/6)), rotation=(pi/6,0,0))
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 32
    blue = material('Ink',(.018,.073,.135))
    pale = material('Paper',(.945,.96,.99))
    glass = material('Glass',(.018,.33,.46))
    ocean = water()
    def screen(x,y,z=0):
        return (x,(y-.5*z)/cos(pi/6),z)
    def label(x,y,title,size=.29,mat=blue):
        bpy.ops.object.text_add(location=screen(x,y,2.5),rotation=(pi/6,0,0))
        font = bpy.context.object.data
        font.body = title
        font.size = size
        font.align_x = font.align_y = 'CENTER'
        font.space_character = 1.1
        font.materials.append(mat)
    def panel(x,y,w,h,mat,z=-.2):
        bpy.ops.mesh.primitive_plane_add(size=1,location=screen(x,y,z))
        plane = bpy.context.object
        plane.scale = (w,h/cos(pi/6),1)
        plane.data.materials.append(mat)
    floor = material('Arena',(.8,.7,.8))
    nodes = floor.node_tree.nodes
    checker = nodes.new('ShaderNodeTexChecker')
    checker.inputs[1].default_value = (.80,.61,.71,1)
    checker.inputs[2].default_value = (.63,.73,.89,1)
    checker.inputs[3].default_value = 24
    floor.node_tree.links.new(checker.outputs[0],nodes.get('Emission').inputs[0])
    panel(0,0,32.1,20.1,floor,-.6)
    panel(0,9.28,32.1,1.45,blue,-.1)
    panel(13.33,-.73,5.4,18.6,pale,-.4)
    for x,title in zip((-11.55,-2.65,6.25,13.3),
                       ('BREAKER   /   60°','PORT   /   60°','STARBOARD   /   60°','BREAKER   /   SECTION')):
        label(x,9.28,title,.36,pale)
    for x in (-7.1,1.8,10.65):
        panel(x,0,.045,20,pale)
    for row,desc in enumerate(('ORIGINAL','E    PLUNGING','F    SPILLING','G    DOUBLE CREST')):
        cy = 6.24-row*4.62
        panel(0,cy-2.29,32,.065,pale)
        for col,(family,objects) in enumerate(models.items()):
            cx = -11.55+8.9*col
            o = objects[row]
            o.data.materials.clear()
            o.data.materials.append(ocean)
            o.rotation_euler.z = radians((0,-79,79)[col])
            scale = (6,6,2) if not col else (2,8.2,2.05)
            o.scale = Vector(scale)*.89
            rot = o.rotation_euler.to_matrix()
            pts = [rot@(p.co*o.scale) for p in o.data.vertices]
            box = limits((p.x,cos(pi/6)*p.y+.5*p.z) for p in pts)
            o.location = screen(cx-sum(box[0])/2,cy-sum(box[1])/2)
            if col:
                continue
            # Plot the central loft ring from the reimported FBX in its
            # radial-height plane, using the same world scale as the render.
            m = (19,16,14,20)[row]
            idx = (36,18,20,14)[row]*m
            ring = [p.co for p in o.data.vertices[idx:idx+m]]
            points = [(6*p.xy.length,2*p.z) for p in ring]
            center = sum(limits(points)[0])/2
            coords = [screen(13.3+1.33*(x-center),cy-1.35+1.33*h) for x,h in points]
            mesh = bpy.data.meshes.new('Section')
            mesh.from_pydata(coords,[],[tuple(range(m))])
            obj = bpy.data.objects.new('Section',mesh)
            bpy.context.collection.objects.link(obj)
            mesh.materials.append(glass)
            label(13.3,cy+1.66,desc,.345)
            label(13.3,cy-1.78,str(len(o.data.loop_triangles))+' TRI',.24)
    scene.render.filepath = str(ROOT/'wave_preview.png')
    bpy.ops.render.render(write_still=True)
    print('Preview: %.2fs' % (perf_counter()-start))


if __name__ == '__main__':
    preview(build())


