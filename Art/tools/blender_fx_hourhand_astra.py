"""Blender -b --factory-startup -P Art/tools/blender_fx_hourhand_astra.py

Unity metres, pivot to point = shaft Z scale + .90 at unit width.
The two fixed ends are each a single shell, including the collars and pin.

ImageGen prompt for hourhand_concept.png:
Top-down orthographic view of one ornate gold Breguet clock hour hand, cel-shaded
game concept on solid dark plum. Horizontal, fully framed. Left to right: short
teardrop counterweight, stepped pivot ring with a small pin, long slim constant-width
ridged stem, large hollow circular pomme ring, short symmetric pointed arrow finial.
Faceted brass bevels, molten orange shadows and fine cream highlights. No dial,
sword, text or glow.
"""
from math import cos, sin, pi, tau
from pathlib import Path
import runpy

import bpy
import bmesh


ROOT = Path(__file__).resolve().parents[1] / 'compare/action_20261221/stage/fx3'
OUT = ROOT / 'Meshes'
OUT.mkdir(parents=True, exist_ok=True)
export = runpy.run_path(str(Path(__file__).with_name('blender_fx_moby_glass.py')))['export']
export.__globals__['OUT'] = OUT
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces, crest = [], [], []


def add(x, y, z, v):
    verts.append((-x, -z, y))  # Same Unity -> Blender basis as blender_fx_boss_volume.
    crest.append(v)
    return len(verts) - 1


def finish(part):
    name = 'fx_hh_' + part
    bm = bmesh.new()
    points = [bm.verts.new(p) for p in verts]
    for f in faces:
        bm.faces.new([points[i] for i in f])
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.verts.index_update()
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
    assert all(v.is_manifold for v in bm.verts)
    assert len(bm.verts) - len(bm.edges) + len(bm.faces) == (0 if part == 'tip' else 2)
    assert bm.calc_volume(signed=True) > 0 and min(f.calc_area() for f in bm.faces) > 1e-9
    assert len(bm.faces) < 600
    triangles = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    xyz = [(-x, y, -z) for x, z, y in verts]
    bounds = [(min(a), max(a)) for a in zip(*xyz)]
    start, end = bounds[2]
    uv = [((p[2] - start) / (end - start), v) for p, v in zip(xyz, crest)]
    assert min(crest) == 0 and max(crest) == 1
    print(name, len(triangles), 'tris, Unity XYZ', bounds)
    export(name, verts, triangles, uv, smooth=False)
    verts.clear()
    faces.clear()
    crest.clear()
    return bpy.context.object


def bridge(a, b, skip=()):
    assert len(a) == len(b)
    for i in range(len(a)):
        if i not in skip:
            j = (i + 1) % len(a)
            faces.append((a[i], a[j], b[j], b[i]))


def bezel(center, n, profile, hole=False):
    # Revolve the stepped face. Leave ports in the outside wall for welded stems.
    rows = [[add(r*sin(tau*i/n), y, center+r*cos(tau*i/n), v)
             for i in range(n)] for r, y, v in profile]
    span = 2 if hole else 1
    ports = {}
    skip = set()
    for side in ((-1, 1) if hole else (-1,)):
        mid = 0 if side == 1 else n//2
        skip.update(range(mid-span, mid+span))
        arc = [(mid+side*i) % n for i in range(-span, span+1)]
        ports[side] = [rows[1][i] for i in arc] + [rows[0][i] for i in reversed(arc)]
    bridge(rows[0], rows[1], {i % n for i in skip})
    for a, b in zip(rows[1:], rows[2:]):
        bridge(a, b)
    if hole:
        bridge(rows[-1], rows[0])
    else:
        faces.extend((rows[0], rows[-1]))
    return ports


def section(z, w=.060, h=.020):
    # Two narrow chamfers flank the pitched top. Keep this identical at the joint.
    profile = [(-1,.16,.53), (-.78,.56,.77), (0,1,1), (.78,.56,.77), (1,.16,.53),
               (1,-.55,.19), (.78,-.91,0), (0,-1,0), (-.78,-.91,0), (-1,-.55,.19)]
    return [add(x*w, y*h, z, v) for x,y,v in profile]


def stem(port, stations, point=None):
    for station in stations:
        row = section(*station)
        if len(port) == 6:  # The smaller hub socket has only three samples per side.
            a,b,c,d,e,f = port
            port = [a,a,b,c,c,d,d,e,f,f]
            for i in range(10):
                j = (i+1) % 10
                faces.append(tuple(dict.fromkeys((port[i], port[j], row[j], row[i]))))
        else:
            bridge(port, row)
        port = row
    if point is None:
        faces.append(port)
    else:
        apex = add(0, 0, point, .78)
        faces.extend((v, port[i-1], apex) for i,v in enumerate(port))


def hub():
    ports = bezel(0, 20, [
        (.190,-.032,0), (.190,.023,.52), (.174,.041,1),
        (.151,.041,.89), (.141,.032,.58), (.125,.052,1),
        (.093,.052,.87), (.077,.030,.48), (.057,.030,.45),
        (.054,.057,.87), (.033,.071,1)])
    stem(ports[-1], [(-.201,.066,.034), (-.218,.066,.034), (-.229,.045,.021),
                     (-.252,.052,.025), (-.294,.078,.038), (-.333,.074,.033),
                     (-.370,.053,.024)], -.415)
    return finish('hub')


def shaft():
    base = section(0)
    faces.append(base)
    stem(base, [(1,)])
    return finish('shaft')


def tip():
    ports = bezel(.345, 28, [
        (.210,-.023,0), (.210,.015,.51), (.198,.031,.92), (.180,.035,1),
        (.160,.017,.60), (.160,-.016,.14), (.168,-.023,0)], hole=True)
    stem(ports[-1], [(.113,.078,.031), (.084,.078,.031), (.070,), (0,)])
    stem(ports[1], [(.575,.073,.031), (.595,.073,.031), (.607,.044,.020),
                    (.640,.050,.023), (.714,.101,.041)], .900)
    return finish('tip')


def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bs = mat.node_tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*color, 1)
    return mat, bs


def preview(parts):
    # Preview materials, stage and dimensions are added only after FBX export.
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 2
    scene.cycles.max_bounces = 1
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1600, 552
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'Khronos PBR Neutral'
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.32,.24,.26)
    bpy.ops.object.camera_add(location=(0,-10,10*3**.5), rotation=(pi/6,0,0))
    cam = scene.camera = bpy.context.object
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = 7.12
    bpy.ops.object.light_add(type='SUN', rotation=(-1.03,-.38,0))
    key = bpy.context.object.data
    key.energy, key.angle = 5.4, .18
    bpy.ops.object.light_add(type='AREA', location=(-1,2.8,4.6))
    box = bpy.context.object
    box.rotation_euler = (-box.location).to_track_quat('-Z','Y').to_euler()
    box.data.shape = 'RECTANGLE'
    box.data.size, box.data.size_y, box.data.energy = 5, 1.25, 240
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0,0,-.075))
    floor, bs = material('Plum', (.032,.013,.042))
    bs.inputs['Roughness'].default_value = 1
    bs.inputs['Specular IOR Level'].default_value = 0
    bpy.context.object.data.materials.append(floor)

    gold, bs = material('Gilt brass', (1,.60,.10))
    bs.inputs['Metallic'].default_value = .48
    bs.inputs['Roughness'].default_value = .28
    nodes = gold.node_tree.nodes
    link = gold.node_tree.links.new
    split = nodes.new('ShaderNodeSeparateXYZ')
    link(nodes.new('ShaderNodeTexCoord').outputs['UV'], split.inputs[0])
    ramp = nodes.new('ShaderNodeValToRGB')
    link(split.outputs['Y'], ramp.inputs[0])
    stops = ramp.color_ramp.elements
    stops[0].color = (.14,.023,.009,1)
    stops[1].color = (1,.84,.39,1)
    stops.new(.55).color = (.68,.19,.018,1)
    stops.new(.86).color = (1,.54,.056,1)
    link(ramp.outputs[0], bs.inputs['Base Color'])
    for part in parts:
        part.data.materials.append(gold)

    ink, _ = material('Scale', (.78,.58,.36))
    line, _ = material('Ticks', (.28,.17,.16))

    def rule(x, y, width, height):
        bpy.ops.mesh.primitive_plane_add(size=1, location=(x,y,-.071))
        obj = bpy.context.object
        obj.scale = (width, height, 1)
        obj.data.materials.append(line)

    for reach, y in [(2,.85), (6,-.48)]:
        x = (.415-reach)/2
        length = reach-.9
        for part, offset, scale in zip(parts, (0,0,length), (1,length,1)):
            obj = part if reach == 2 else part.copy()
            if obj != part:
                scene.collection.objects.link(obj)
            obj.rotation_euler.z = pi/2
            obj.scale = (1,scale,1)
            obj.location = (x+offset,y,0)
        mid, baseline = x+reach/2, y-.43
        for sign in (-1,1):
            rule(mid+sign*reach/2, baseline, .006, .081)
            rule(mid+sign*(reach/4+.10), baseline, reach/2-.20, .005)
        bpy.ops.object.text_add(location=(mid,baseline,-.070))
        font = bpy.context.object.data
        font.align_x = font.align_y = 'CENTER'
        font.size = .137
        font.body = f'{reach} m'
        font.materials.append(ink)
    scene.render.filepath = str(ROOT/'hourhand_preview.png')
    bpy.ops.render.render(write_still=True)


preview((hub(), shaft(), tip()))
