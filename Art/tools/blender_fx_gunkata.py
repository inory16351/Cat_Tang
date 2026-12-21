"""건카타 V2. Blender 5.3 -b --factory-startup -P Art/tools/blender_fx_gunkata.py
Blender +Y = 진행, +Z = 위. 내보내는 메시에는 미리보기용 재질과 외곽선이 없다.
"""
from pathlib import Path
from math import cos, sin, pi, radians, tau, hypot
import random

import bpy
import bmesh
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Game/Assets/Art/FX/Meshes"
PREVIEW = ROOT / "Art/tools/specs/blender_fx_gunkata_preview.png"


# Kept identical to blender_fx_boss_polish.py (that file runs main on import).
def export(name, vertices, faces, uvs=None, materials=None, face_mats=None, smooth=False):
    mesh = bpy.data.meshes.new(name)
    # Blender (x, y, z) -> Unity (-x, z, -y): 180도 돌려 Unity +Z가 총구 앞이 되게
    mesh.from_pydata([(-v[0], -v[1], v[2]) for v in vertices], [], faces)
    mesh.update()
    if uvs is not None:
        layer = mesh.uv_layers.new(name="UVMap")
        for face in mesh.polygons:
            for loop in face.loop_indices:
                layer.data[loop].uv = uvs[mesh.loops[loop].vertex_index]
    for m in materials or ["Body"]:
        mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
        mesh.materials.append(mat)
    if face_mats:
        for face, mi in zip(mesh.polygons, face_mats):
            face.material_index = mi
    for face in mesh.polygons:
        face.use_smooth = smooth
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="OBJECT")
    # 법선 바깥으로
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(mesh)
    if any(not e.is_boundary for e in bm.edges) and all(e.is_manifold for e in bm.edges):
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
    bm.free()
    bpy.ops.export_scene.fbx(
        filepath=str(OUT / (name + ".fbx")),
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE",
        bake_anim=False,
    )
    print("EXPORTED", name, len(vertices), "verts", len(faces), "faces", flush=True)



class Shape:
    """An island is a sequence of rings with a single vertex at either end."""
    def __init__(self):
        self.vertices, self.faces, self.uvs = [], [], []

    def vertex(self, p, uv):
        self.vertices.append(Vector(p))
        self.uvs.append(uv)
        return len(self.vertices) - 1

    def join(self, rings):
        for a, b in zip(rings, rings[1:]):
            n = max(len(a), len(b))
            for i in range(n):
                j = (i+1) % n
                if len(a) == 1:
                    f = a[0], b[j], b[i]
                elif len(b) == 1:
                    f = a[i], a[j], b[0]
                else:
                    f = a[i], a[j], b[j], b[i]
                self.faces.append(f)

    def save(self, key, smooth=False):
        name = 'fx_kata_' + key
        export(name, self.vertices, self.faces, self.uvs, smooth=smooth)
        obj = bpy.context.object
        obj.hide_render = True
        m = obj.data
        m.calc_loop_triangles()
        assert all(t.area > 1e-10 for t in m.loop_triangles), key
        if key == "scorch":
            assert all(p.normal.z > .999 for p in m.polygons)
        print("TRIS", name, len(m.loop_triangles), flush=True)
        return m


# (forward, lateral, elevation, length radius, lateral radius, vertical radius).
# Compose the big rolling masses first. Smaller lobes bridge the deep notches.
PLUMES = [
    [
        (.166,0,0,.166,.056,.059), (.306,.015,.018,.13,.102,.109),
        (.40,-.081,-.019,.145,.115,.14), (.43,.092,.026,.16,.135,.133),
        (.606,-.231,.019,.2,.182,.18), (.835,-.173,.115,.125,.145,.129),
        (.829,.001,-.042,.171,.164,.207), (.715,.21,-.062,.172,.167,.181),
        (.5,.184,-.091,.104,.136,.146), (.59,-.05,-.196,.2,.206,.178),
        (.573,-.101,.202,.121,.135,.142), (.653,.152,.165,.137,.127,.142),
        (.48,-.16,.119,.104,.088,.105), (.376,.019,.112,.096,.108,.092),
        (.837,-.125,-.103,.114,.106,.131), (.457,.063,.176,.118,.092,.1),
        (.76,.095,.112,.108,.114,.118), (.35,-.072,.075,.073,.086,.105),
    ], [
        (.108,0,0,.108,.071,.072), (.218,-.045,.026,.13,.119,.099),
        (.34,-.082,.049,.163,.139,.154), (.451,-.169,.047,.154,.163,.17),
        (.602,-.251,.045,.145,.163,.157), (.826,-.206,-.036,.151,.15,.168),
        (.652,.02,-.136,.228,.221,.219), (.522,.151,-.115,.175,.138,.15),
        (.587,.232,-.03,.168,.166,.19), (.864,.194,.032,.136,.143,.14),
        (.775,-.109,.156,.152,.134,.152), (.526,-.128,.214,.132,.118,.136),
        (.425,.038,.142,.136,.126,.124), (.361,.069,-.081,.113,.114,.127),
        (.88,.045,-.123,.097,.109,.106), (.611,.14,.174,.123,.129,.126),
        (.554,.008,.235,.109,.097,.111), (.743,.184,.109,.088,.078,.09),
    ], [
        (.094,0,0,.094,.058,.044), (.163,-.038,.026,.107,.092,.09),
        (.276,-.095,.078,.125,.078,.069), (.391,-.18,.064,.126,.132,.137),
        (.526,-.212,.051,.165,.141,.153), (.608,-.193,.095,.168,.196,.161),
        (.766,-.105,.094,.128,.139,.149), (.836,.009,.027,.164,.148,.176),
        (.846,.137,-.015,.133,.127,.144), (.746,.201,-.077,.127,.117,.102),
        (.603,.222,-.078,.163,.157,.15), (.48,.203,-.083,.098,.106,.085),
        (.386,.17,-.052,.105,.053,.054), (.629,-.144,.19,.157,.144,.106),
        (.71,.109,-.188,.139,.104,.126), (.548,-.24,-.083,.102,.111,.116),
        (.739,-.198,.181,.09,.10,.096), (.87,-.118,-.023,.103,.107,.129),
    ]
]


def billow(s, spec, rng, neck=False, sides=12):
    y, x, z, ry, rx, rz = spec
    phase, tilt = rng.uniform(0,tau), rng.uniform(-.45,.45)
    rings = []
    for i in range(8):
        t = i*pi/7
        d = -cos(t)
        ring = []
        for j in range(1 if i in (0,7) else sides):
            a = tau*j/sides + phase + .233*(i % 2)
            # Wide shoulders, scalloped cross sections, occasional folded rim.
            r = sin(t)**.94 * (1 + .069*sin(3*a+2*d) + .032*cos(5*a-d+phase)
                               + .045*sin(4*t+phase+a) + rng.uniform(-.024,.024))
            if neck:
                r *= (.85+.62*d)
            u, v = rx*r*cos(a), rz*r*sin(a)
            bend = (1-d*d)*.14
            p = (x+u*cos(tilt)-v*sin(tilt)+rx*bend*sin(phase),
                 y+ry*(d+.062*r*cos(2*a+phase)),
                 z+u*sin(tilt)+v*cos(tilt)+rz*bend*cos(phase))
            ring.append(s.vertex(p, (0,0)))
        rings.append(ring)
    s.join(rings)


def cloud(k):
    s = Shape()
    rng = random.Random(817+k)
    if k == 3:
        for spec in [(0,-.16,.12,.64,.65,.69),(.17,.4,.05,.48,.55,.53),
                     (-.28,.18,-.29,.55,.53,.43),(-.35,-.47,-.1,.37,.46,.37),
                     (.44,-.34,-.22,.41,.4,.45),(.08,.29,.46,.4,.34,.41)]:
            billow(s, spec, rng, sides=11)
        radius = max(p.length for p in s.vertices)
        for p in s.vertices:
            p /= radius
    else:
        for i, spec in enumerate(PLUMES[k]):
            billow(s, spec, rng, neck=i==0)
        # Preserve the exact muzzle and leading pole and normalize girth only.
        scale = .4 / max(hypot(p.x,p.z) for p in s.vertices)
        for p in s.vertices:
            p.x *= scale
            p.z *= scale
        assert min(p.y for p in s.vertices)==0 and max(p.y for p in s.vertices)==1
    s.uvs = [(.5+.5*p.x, .5+.5*p.y if k==3 else p.y) for p in s.vertices]
    return s.save("puff" if k == 3 else f"blast_{k}", smooth=True)


# Tips in XYZ. Different elevations keep the burst readable looking down the bore.
SPIKES = [
    [(-.275,.22,.067),(-.402,.477,.144),(-.26,.577,-.05),
     (.188,.594,.072),(.306,.443,-.209),(.24,.168,-.038),
     (.032,.31,.393),(-.018,.294,-.398)],
    [(-.205,.06,-.074),(-.405,.27,.291),(-.126,.561,.237),
     (.291,.51,.061),(.401,.155,-.193),(.091,.142,.245),
     (.03,.441,-.36),(-.29,.327,-.249),(.19,.22,.27)]
]


def star(k):
    s = Shape()
    for i, tip in enumerate([(0,1,0)] + SPIKES[k]):
        tip = Vector(tip)
        base = Vector((0,.124 if i else .14,0))
        normal = (tip-base).normalized()
        a = normal.orthogonal().normalized()
        b = normal.cross(a)
        n = 5 if i%3 == 0 else 4
        r = .121 if not i else .029+.085*tip.length
        ring = []
        for j in range(n):
            theta = tau*j/n + 2.13*i + .35*k
            p = base + r*(a*cos(theta)+b*sin(theta))
            ring.append(s.vertex(p, (.5+p.x,p.y)))
        # Back pole at the muzzle, supporting the polygonal facets at the root.
        root = Vector((0,0,0)) if not i else base-normal*.07
        s.join([[s.vertex(root,(.5+root.x,root.y))],ring,[s.vertex(tip,(.5+tip.x,tip.y))]])
    return s.save(f"star_{k}")


def shot(slug):
    s = Shape()
    profile = ([(0,0),(0,.193),(.029,.22),(.107,.22),(.122,.181),
                (.166,.181),(.182,.22),(.631,.22),(.757,.207),
                (.871,.169),(.95,.111),(.987,.057),(1,0)] if slug
               else [(0,0),(.78,.5),(1,0)])
    rings = []
    n = 12 if slug else 6
    for y, r in profile:
        ring = []
        for j in range(n if r else 1):
            a = tau*j/n
            ring.append(s.vertex((r*cos(a),y,r*sin(a)),(.5+r*cos(a),y)))
        rings.append(ring)
    s.join(rings)
    return s.save("slug" if slug else "lance",smooth=slug)


def swirl(k):
    s = Shape()
    def strand(start, end, offset, width, height):
        rings = []
        steps = round((30 if k else 27)*(end-start))
        for i in range(steps+1):
            t = i/steps
            u = start + (end-start)*t
            theta = radians((164 if k else 143)*(.5-u))
            curl = max(0,(u-.73)/.27)**2
            w = sin(pi*t)**.77 * (.52+.91*t)
            radius = .803 + .052*sin(6*u+2*k) - (.366+.056*k)*curl + offset*w
            ring = []
            for j in range(1 if i in (0,steps) else 8):
                a = tau*j/8
                r = radius + width*w*cos(a)
                z = .006 + .057*w + (.13+.015*k)*curl + height*w*sin(a)
                z += .018*w*cos(a)*sin(7*u+k)
                ring.append(s.vertex((r*cos(theta),r*sin(theta),z),(u,.5+.5*cos(a))))
            rings.append(ring)
        s.join(rings)
    strand(0,1,0,.183 if k else .153,.055)
    strand(.33 if k else .19,.815,-.276,.085,.046)
    strand(.422 if k else .32,.91,.181,.079,.041)
    radius = max(hypot(p.x,p.y) for p in s.vertices)
    for p in s.vertices:
        p.x /= radius
        p.y /= radius
    return s.save(f"swirl_{k}",smooth=True)


def scorch():
    from mathutils.geometry import tessellate_polygon
    s = Shape()
    rng = random.Random(743)
    # Angle, inner and outer radius, half width. Clusters of slashes with quiet gaps.
    strokes = [(5,.48,.67,.012), (21,.21,.87,.041), (29,.25,1,.054),
               (37,.46,.9,.017), (52,.27,.95,.024), (81,.23,.61,.022),
               (99,.18,.75,.037), (117,.28,.83,.027), (146,.55,.74,.014),
               (171,.24,.81,.034), (186,.37,.93,.018), (201,.18,.98,.058),
               (207,.26,.84,.035), (220,.58,.94,.019), (235,.24,.98,.046),
               (259,.2,.56,.018), (281,.45,.86,.018), (313,.19,.99,.05),
               (326,.41,.84,.024)]
    for deg,start,end,width in strokes:
        a = radians(deg)
        skew = rng.uniform(-.025,.025)
        def point(t,b):
            x, y = start+t*(end-start), width*b + skew*t
            return Vector((x*cos(a)-y*sin(a),x*sin(a)+y*cos(a),0))
        # A few broken bristles on either side of a long, unbroken tip.
        pts = [point(0,0)]
        for sign in (-1,1):
            if width < .021:
                edge = [point(.43,sign)]
            else:
                j = rng.uniform(.25,.43)
                edge = [point(j,sign*.68),point(j-.13,sign*.91),
                        point(j+.17,sign*.75),point(j+.06,sign*1.18),
                        point(j+.34,sign*.43)]
            if sign<0:
                pts.extend(edge)
                pts.append(point(1,0))
            else:
                pts.extend(reversed(edge))
        indices = [s.vertex(p,(.5+.5*p.x,.5+.5*p.y)) for p in pts]
        for i,j,k in tessellate_polygon([pts]):
            f = indices[i],indices[j],indices[k]
            s.faces.append(f if (pts[j]-pts[i]).cross(pts[k]-pts[i]).z>0 else f[::-1])
    radius = max(p.length for p in s.vertices)
    for p in s.vertices:
        p /= radius
    s.uvs = [(.5+.5*p.x,.5+.5*p.y) for p in s.vertices]
    return s.save("scorch")


# Preview only. Work in pixels in the orthographic camera's basis.
ELEV = radians(57)
RIGHT = Vector((1,0,0))
UP = Vector((0,sin(ELEV),cos(ELEV)))
EYE = RIGHT.cross(UP)
SCREEN = Matrix((RIGHT,UP,EYE)).transposed()
INK = "1d0c12"
FIRE = ["3a1410","8b2615","d64118","fa701e","ffaa25","ffcf41","fff193","fff9d7"]
EMBER = ["32171a","60241e","8b2a20","bc3c23","e1501a","ff8120","ffb337","ffde6a"]
SMOKE = ["24161b","362027","482b2c","633535","804139","9c5040"]
DUST = ["27191f","39242a","4e3235","694342","905a4d"]
GOLD = ["301318","743002","b65904","ffac16","fff692","fffde6"]
FLASH = ["f6570e","ff8e08","ffbe12","ffec69","fff9dc"]


def rgb(h):
    def linear(c):
        c = int(c,16)/255
        return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
    return tuple(linear(h[i:i+2]) for i in (0,2,4))+(1,)


def material(name, colors, hull=False):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    tree = mat.node_tree
    tree.nodes.clear()
    new, link = tree.nodes.new, tree.links.new
    out = new("ShaderNodeOutputMaterial")
    emission = new("ShaderNodeEmission")
    emission.inputs[0].default_value = rgb(colors[0])
    if len(colors)>1:
        attr = new("ShaderNodeAttribute")
        attr.attribute_name = "tone"
        ramp = new("ShaderNodeValToRGB")
        ramp.color_ramp.interpolation = 'CONSTANT'
        els = ramp.color_ramp.elements
        els.remove(els[1])
        for i,h in enumerate(colors):
            e = els.new(i/len(colors)) if i else els[0]
            e.color = rgb(h)
        link(attr.outputs["Fac"],ramp.inputs[0])
        link(ramp.outputs[0],emission.inputs[0])
    if hull:
        mix = new("ShaderNodeMixShader")
        link(new("ShaderNodeNewGeometry").outputs["Backfacing"],mix.inputs[0])
        link(emission.outputs[0],mix.inputs[1])
        link(new("ShaderNodeBsdfTransparent").outputs[0],mix.inputs[2])
        link(mix.outputs[0],out.inputs[0])
    else:
        link(emission.outputs[0],out.inputs[0])
    return mat


def instance(mesh, mat):
    mesh.materials.clear()
    mesh.materials.append(mat)
    obj = bpy.data.objects.new("Preview",mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def pos(x,y,depth=0):
    return RIGHT*(x-960) + UP*(540-y) + EYE*depth


def draw(mesh, x, y, size, angle=0, kind="smoke", ink=3, side=False,
         thickness=1, depth=0, roll=0):
    m = mesh.copy()
    rot = Matrix.Rotation
    basis = SCREEN if side else Matrix.Identity(3)
    transform = basis @ rot(radians(angle-90),3,'Z') @ rot(radians(roll),3,'Y')
    transform @= Matrix.Diagonal((size*thickness,size,size*thickness))
    local = [v.co.copy() for v in m.vertices]
    m.transform(transform.to_4x4())
    m.update()
    lo = [min(v.co.dot(d) for v in m.vertices) for d in (RIGHT,UP)]
    hi = [max(v.co.dot(d) for v in m.vertices) for d in (RIGHT,UP)]
    center = pos(x,y,depth) - RIGHT*((lo[0]+hi[0])/2) - UP*((lo[1]+hi[1])/2)
    colors = dict(hot=FIRE,ember=EMBER,smoke=SMOKE,wind=DUST,scorch=DUST,
                  brass=GOLD,flash=FLASH,trail=FLASH)[kind]
    light = (-.38*RIGHT + .71*UP + .59*EYE).normalized()
    tones = []
    for v,p in zip(m.vertices,local):
        n = v.normal
        lit = n.dot(light)
        if kind in ("hot","ember"):
            dist = (Vector((p.x,p.y-.36,p.z)) - .21*(transform.inverted() @ EYE).normalized()).length
            value = (1.016 if kind=="hot" else .802) - dist*1.37 + .30*lit
            value += .094*sin(p.y*42+13*p.z)*sin(31*p.x-19*p.z)
        elif kind == "brass":
            value = .14 + .74*max(0,lit) + .1*n.dot(EYE)
            if .12<p.y<.18:
                value = .03
        elif kind in ("flash","trail"):
            value = .34-.38*p.y
        elif kind=="scorch":
            value = .12+.42*p.length+.19*sin(v.index*3)
        else:
            value = .29+.457*lit+.082*sin(11*p.y+9*p.x)+.083*cos(17*p.z+8*p.y)
        tones.append(value)
    attr = m.attributes.new("tone",'FLOAT','POINT')
    attr.data.foreach_set("value",tones)
    instance(m,material("toon_"+kind,colors)).location = center
    # White-hot core and yellow transition sit inside a tangerine rim.
    if kind in ("flash","trail"):
        for step,(factor,color) in enumerate([(.76,"ffbd12"),(.49,"fff9dc")]):
            core = m.copy()
            for v,p in zip(core.vertices,local):
                if kind == "trail":
                    q = Vector((p.x*factor,p.y,p.z*factor))
                else:
                    q = Vector((p.x*(.92-.1*step), .14+(p.y-.14)*(.9-.11*step),
                                p.z*(.92-.1*step)))
                    if .01<p.y<.225 and p.length<.226:
                        q = Vector((0,.14,0)) + (p-Vector((0,.14,0)))*factor
                v.co = transform @ q
            instance(core,material("core_"+color,[color])).location = center + EYE*(step+1)*size*.65
    if ink:
        shell = m.copy()
        bm = bmesh.new()
        bm.from_mesh(shell)
        bm.normal_update()
        offsets = [v.normal.copy()*ink for v in bm.verts]
        for v,offset in zip(bm.verts,offsets):
            if kind in ("flash","trail"):
                p = local[v.index]
                axis = Vector((0,.14,0)) if kind=="flash" else Vector((0,.78,0))
                mid = transform @ axis
                v.co += (v.co-mid).normalized()*ink*(2.4 if (p-axis).length<.17 else 1.4)
            else:
                v.co += offset
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
        bm.to_mesh(shell)
        bm.free()
        instance(shell,material("Ink",[INK],True)).location = center


def silhouette():
    """Preview-only cutout based on the supplied sheet. Coordinates in its last cell."""
    def path(points, color, depth, width=0):
        coords = [pos(1680+(x-1450)*1.06,788+(y-685)*1.06,depth) for x,y in points]
        mat = material("card_"+color,[color])
        if width:
            curve = bpy.data.curves.new("Contour",'CURVE')
            curve.dimensions = '3D'
            curve.bevel_depth = width
            curve.bevel_resolution = 2
            spline = curve.splines.new('POLY')
            spline.points.add(len(coords)-1)
            for p,co in zip(spline.points,coords):
                p.co = (*co,1)
            spline.use_cyclic_u = True
            instance(curve,mat)
        else:
            m = bpy.data.meshes.new("Silhouette")
            m.from_pydata(coords,[],[tuple(range(len(coords)))])
            instance(m,mat)
    amber, shade, brown = 'ffc341','512809','68370e'
    shape = [(1253,542),(1263,531),(1270,535),(1275,547),(1324,586),(1322,596),
             (1332,602),(1335,614),(1367,632),(1376,630),(1350,613),(1344,601),
             (1354,596),(1381,594),(1389,552),(1396,552),(1416,564),(1432,560),
             (1447,564),(1474,551),(1479,556),(1480,593),(1513,595),(1518,602),
             (1512,615),(1501,622),(1474,632),(1488,642),(1461,659),(1549,651),
             (1561,643),(1569,641),(1579,642),(1641,634),(1649,638),(1649,648),
             (1599,653),(1595,663),(1573,665),(1566,677),(1550,675),(1544,681),
             (1470,689),(1461,720),(1496,733),(1518,748),(1509,774),(1515,784),
             (1528,789),(1532,801),(1486,804),(1480,786),(1470,782),(1474,768),
             (1450,760),(1415,762),(1397,788),(1380,780),(1356,794),(1353,806),
             (1340,812),(1333,830),(1317,835),(1289,834),(1294,820),(1311,808),
             (1311,792),(1320,790),(1340,760),(1316,751),(1336,742),(1300,751),
             (1277,765),(1250,788),(1256,764),(1271,738),(1293,720),(1325,706),
             (1369,705),(1388,685),(1338,650),(1329,649),(1322,634),(1308,628),
             (1303,607),(1291,594),(1293,583)]
    path(shape,amber,-12,4)
    path(shape,shade,0)
    path([(1350,607),(1383,614),(1448,616),(1516,600),(1501,617),(1459,631),
          (1424,634),(1389,629)],brown,2)
    path([(1367,623),(1414,634),(1475,629),(1443,637),(1400,635)],amber,4)
    path([(1393,635),(1413,643),(1403,642)],amber,4)
    path([(1456,639),(1474,634),(1462,641)],amber,4)
    path([(1315,750),(1374,727),(1395,694),(1392,718),(1402,724),(1381,724),
          (1364,735)],amber,3)
    path([(1393,557),(1411,569),(1397,566),(1387,589)],brown,3)
    for x,y,dx,dy in [(1317,591,-.743,-.669),(1578,649,.996,-.09)]:
        def gun(pts,col,z):
            path([(x+a*dx-b*dy,y+a*dy+b*dx) for a,b in pts],col,z)
        gun([(-7,-7),(9,-9),(16,-6),(62,-6),(65,-8),(70,-5),(70,5),
             (16,6),(12,10),(-7,9)],INK,5)
        gun([(0,-5),(11,-5),(14,4),(0,4)],'cf790c',6)
        gun([(17,-3),(65,-4),(65,1),(17,2)],amber,6)
        gun([(23,-3),(59,-3),(59,-1),(23,0)],'fff4a2',7)


def preview(blasts,puff,stars,lance,slug,winds,marks):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 0
    scene.cycles.transparent_max_bounces = 48
    scene.render.resolution_x,scene.render.resolution_y = 1920,1080
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new("Grey")
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = rgb("746f70")
    cam = bpy.data.cameras.new("57 degrees")
    cam.type, cam.ortho_scale, cam.clip_end = 'ORTHO',1920,10000
    scene.camera = bpy.data.objects.new("Camera",cam)
    bpy.context.collection.objects.link(scene.camera)
    scene.camera.location = EYE*4000
    scene.camera.rotation_euler = SCREEN.to_euler()

    for i,(blast,kind) in enumerate(zip(blasts,["hot","ember","smoke"])):
        x = 240+480*i
        draw(blast,x,219,427,6,kind,4)
        draw(blast,x,464,158,0,kind,2,side=True,roll=90)
    draw(puff,1369,468,51,20,ink=2)
    # Detached cinders, smoke flecks and speed lines instance the same primitives.
    for x,y,a,length in [(144,133,56,40),(171,348,-43,38),(118,300,-31,22),
                         (569,103,55,51),(584,343,-39,36),(895,53,18,44),
                         (1804,95,35,96),(1836,289,-12,68),(1795,332,-24,48)]:
        draw(lance,x,y,length,a,"trail",1.9,thickness=.21 if length<60 else .13)
    for x,y,length,a in [(1038,119,41,33),(1059,354,30,-19),
                         (1370,72,33,30),(1301,401,18,16),(1001,321,14,-30)]:
        draw(puff,x,y,length,a,"smoke",2,thickness=.54)
    for x,y,length in [(206,776,84),(233,853,73),(333,695,137),(328,761,97)]:
        draw(lance,x,y,length,221,"trail",.7,thickness=.047)
    draw(stars[0],1680,214,411,10,"flash",3.5)
    draw(stars[1],1680,469,155,-12,"flash",1.65)
    draw(lance,269,768,480,221,"trail",2,thickness=.06)
    draw(slug,68,914,84,221,"brass",3,depth=820)
    draw(winds[0],758,729,249,146,"wind",3,thickness=.81)
    draw(winds[1],671,853,233,-29,"wind",3,depth=220,thickness=.78)
    draw(winds[0],718,792,163,204,"wind",2.4,depth=420,thickness=.67)
    for x,y,sx,sy,a in [(746,602,19,38,4),(535,722,13,25,33),
                        (907,851,13,28,13),(551,938,12,25,35),(796,977,8,19,8)]:
        draw(puff,x,y,sy,a,"wind",1.6,thickness=sx/sy,depth=570)
    draw(marks,1200,791,247,90,"scorch",0)
    silhouette()
    PREVIEW.parent.mkdir(parents=True,exist_ok=True)
    scene.render.filepath = str(PREVIEW)
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT.mkdir(parents=True,exist_ok=True)
    blasts = [cloud(k) for k in range(3)]
    puff = cloud(3)
    stars = [star(k) for k in range(2)]
    lance, slug = shot(False), shot(True)
    winds = [swirl(k) for k in range(2)]
    marks = scorch()
    preview(blasts,puff,stars,lance,slug,winds,marks)


if __name__ == "__main__":
    main()
